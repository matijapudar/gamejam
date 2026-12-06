// Gorila i gljive - backend za placanje (Payten MSU, Hosted Payment Page)
//
// Tok (prema Payten prezentaciji):
//   1. Igra -> backend:  POST /api/orders {playerId, packId}
//   2. Backend -> MSU:   ACTION=SESSIONTOKEN  (kredencijali zive SAMO ovde)
//   3. MSU -> backend:   sessionToken
//   4. Igra otvara HPP:  https://test.merchantsafeunipay.com/merchant/payment/{sessionToken}
//   5. MSU -> RETURNURL: POST rezultat (proveravamo sdSha512 + QUERYTRANSACTION)
//   6. Igra pita backend: GET /api/orders/:id -> "paid" -> gemovi su u novcaniku
//
// MSU_MOCK=1 pokrece lazni MSU na ovom istom serveru (test bez kredencijala).

require('dotenv').config();
const express = require('express');
const cors = require('cors');
const crypto = require('crypto');
const fs = require('fs');
const path = require('path');

const PORT = Number(process.env.PORT || 3000);
const BASE_URL = (process.env.PUBLIC_BASE_URL || `http://localhost:${PORT}`).replace(/\/$/, '');
const MOCK = process.env.MSU_MOCK === '1';

const MSU_API_URL = MOCK ? `${BASE_URL}/mock/msu/api/v2`
  : (process.env.MSU_API_URL || 'https://test.merchantsafeunipay.com/msu/api/v2');
const MSU_PAY_URL = MOCK ? `${BASE_URL}/mock/merchant/payment/`
  : (process.env.MSU_PAY_URL || 'https://test.merchantsafeunipay.com/merchant/payment/');

const MERCHANT = process.env.MSU_MERCHANT || '';
const MERCHANTUSER = process.env.MSU_MERCHANTUSER || '';
const MERCHANTPASSWORD = process.env.MSU_MERCHANTPASSWORD || '';
const SECRET_KEY = process.env.MSU_SECRET_KEY || (MOCK ? 'mock-secret' : '');
const TEAM_PREFIX = (process.env.TEAM_PREFIX || 'team00').slice(0, 12);
const CURRENCY = process.env.CURRENCY || 'RSD';
const LANGUAGE = process.env.LANGUAGE || 'en';
const RESPAWN_COST = Number(process.env.RESPAWN_COST || 100);

// Paketi gemova. Cene i kolicine odredjuje SAMO server - klijent salje samo packId.
const PACKS = {
  small:  { id: 'small',  name: 'Saka gemova',   gems: 100,  amount: '199.00' },
  medium: { id: 'medium', name: 'Kesa gemova',   gems: 300,  amount: '499.00' },
  large:  { id: 'large',  name: 'Sanduk gemova', gems: 1000, amount: '1499.00' },
};

// ---------------- mala baza u JSON fajlu (dovoljno za hakaton) ----------------
const DB_FILE = process.env.DB_FILE || path.join(__dirname, 'db.json');
let db = { players: {}, orders: {} };
try { db = JSON.parse(fs.readFileSync(DB_FILE, 'utf8')); } catch (_) { /* prvi start */ }
db.players = db.players || {};
db.orders = db.orders || {};
function save() {
  const tmp = DB_FILE + '.tmp';
  fs.writeFileSync(tmp, JSON.stringify(db, null, 2));
  fs.renameSync(tmp, DB_FILE);
}
function player(id) {
  if (!db.players[id]) db.players[id] = { gems: 0, cardToken: null, spends: [] };
  return db.players[id];
}

const ID_RE = /^[A-Za-z0-9_-]{3,40}$/;
const log = (...a) => console.log(new Date().toISOString().slice(11, 19), ...a);

// ---------------- MSU poziv ----------------
async function msu(params) {
  const body = new URLSearchParams();
  for (const [k, v] of Object.entries(params)) if (v !== undefined && v !== null && v !== '') body.append(k, String(v));
  const res = await fetch(MSU_API_URL, {
    method: 'POST',
    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
    body,
  });
  const text = await res.text();
  try { return JSON.parse(text); }
  catch (_) { throw new Error(`MSU nije vratio JSON (HTTP ${res.status}): ${text.slice(0, 200)}`); }
}
const creds = () => ({ MERCHANT, MERCHANTUSER, MERCHANTPASSWORD });

function sha512Hex(s) { return crypto.createHash('sha512').update(s, 'utf8').digest('hex'); }
function expectedHash(p) {
  return sha512Hex([p.merchantPaymentId, p.customerId, p.sessionToken, p.responseCode, p.random, SECRET_KEY].join('|'));
}
function safeEqualHex(a, b) {
  if (!a || !b) return false;
  const x = Buffer.from(String(a).toLowerCase()); const y = Buffer.from(String(b).toLowerCase());
  return x.length === y.length && crypto.timingSafeEqual(x, y);
}

async function queryApproved(merchantPaymentId) {
  try {
    const r = await msu({ ACTION: 'QUERYTRANSACTION', ...creds(), MERCHANTPAYMENTID: merchantPaymentId });
    const list = Array.isArray(r.transactionList) ? r.transactionList : [];
    const ap = list.find(t => t.transactionStatus === 'AP');
    return { known: r.responseCode === '00', approved: !!ap, tran: ap || list[0] || null, raw: r };
  } catch (e) {
    log('QUERYTRANSACTION greska:', e.message);
    return { known: false, approved: false, tran: null };
  }
}

// Idempotentno: gemovi se dodeljuju TACNO jednom po porudzbini.
function credit(order, info) {
  if (order.credited) return false;
  order.credited = true;
  order.status = 'paid';
  order.paidAt = new Date().toISOString();
  if (info && info.pgTranId) order.pgTranId = info.pgTranId;
  const p = player(order.playerId);
  p.gems += order.gems;
  if (info && info.cardToken) p.cardToken = info.cardToken; // samo token, nikad broj kartice
  save();
  log(`+${order.gems} gemova -> ${order.playerId} (porudzbina ${order.id})`);
  return true;
}

// ---------------- app ----------------
const app = express();
app.use(cors());
app.use(express.json());
app.use(express.urlencoded({ extended: false }));

app.get('/api/health', (req, res) => res.json({ ok: true, mock: MOCK }));

app.get('/api/shop', (req, res) => {
  res.json({ currency: CURRENCY, respawnCost: RESPAWN_COST, packs: Object.values(PACKS) });
});

app.get('/api/players/:id', (req, res) => {
  if (!ID_RE.test(req.params.id)) return res.status(400).json({ error: 'los playerId' });
  const p = player(req.params.id);
  res.json({ playerId: req.params.id, gems: p.gems, hasSavedCard: !!p.cardToken });
});

// Trosenje gemova. Cenu zna server, klijent salje samo razlog i requestId (za ponovljen zahtev).
app.post('/api/players/:id/spend', (req, res) => {
  const id = req.params.id;
  if (!ID_RE.test(id)) return res.status(400).json({ error: 'los playerId' });
  const reason = String((req.body && req.body.reason) || '');
  const requestId = String((req.body && req.body.requestId) || '');
  const cost = reason === 'respawn' ? RESPAWN_COST : null;
  if (cost === null) return res.status(400).json({ error: 'nepoznat razlog' });

  const p = player(id);
  p.spends = p.spends || [];
  if (requestId && p.spends.includes(requestId)) return res.json({ ok: true, gems: p.gems, repeated: true });
  if (p.gems < cost) return res.status(402).json({ ok: false, gems: p.gems, needed: cost });

  p.gems -= cost;
  if (requestId) { p.spends.push(requestId); if (p.spends.length > 50) p.spends.shift(); }
  save();
  log(`-${cost} gemova (${reason}) <- ${id}, ostalo ${p.gems}`);
  res.json({ ok: true, gems: p.gems });
});

// Nova porudzbina -> SESSIONTOKEN -> link ka Payten strani za placanje
app.post('/api/orders', async (req, res) => {
  const { playerId, packId, saveCard } = req.body || {};
  if (!ID_RE.test(String(playerId || ''))) return res.status(400).json({ error: 'los playerId' });
  const pack = PACKS[packId];
  if (!pack) return res.status(400).json({ error: 'nepoznat paket' });
  if (!MOCK && (!MERCHANT || !MERCHANTUSER || !MERCHANTPASSWORD)) {
    return res.status(500).json({ error: 'backend nema MSU kredencijale (.env)' });
  }

  // Nova porudzbina = novi MERCHANTPAYMENTID (sa prefiksom tima)
  const orderId = `${TEAM_PREFIX}-${Date.now().toString(36)}-${crypto.randomBytes(3).toString('hex')}`;
  const params = {
    ACTION: 'SESSIONTOKEN',
    SESSIONTYPE: 'PAYMENTSESSION',
    ...creds(),
    MERCHANTPAYMENTID: orderId,
    AMOUNT: pack.amount,
    CURRENCY,
    CUSTOMER: playerId,
    RETURNURL: `${BASE_URL}/pay/return`,
    LANGUAGE,
  };
  if (saveCard) params.EXTRA = JSON.stringify({ SaveCard: 'YES' });

  try {
    const r = await msu(params);
    if (r.responseCode !== '00' || !r.sessionToken) {
      log('SESSIONTOKEN odbijen:', r.responseCode, r.responseMsg, r.errorCode, r.errorMsg);
      return res.status(502).json({ error: r.errorMsg || r.responseMsg || 'MSU je odbio zahtev', code: r.errorCode || r.responseCode });
    }
    db.orders[orderId] = {
      id: orderId, playerId, packId: pack.id, gems: pack.gems, amount: pack.amount, currency: CURRENCY,
      sessionToken: r.sessionToken, status: 'pending', credited: false,
      createdAt: new Date().toISOString(), lastQuery: 0,
    };
    save();
    log(`porudzbina ${orderId}: ${pack.gems} gemova za ${pack.amount} ${CURRENCY} (${playerId})`);
    res.json({ orderId, paymentUrl: MSU_PAY_URL + r.sessionToken });
  } catch (e) {
    log('SESSIONTOKEN greska:', e.message);
    res.status(502).json({ error: 'ne mogu da dobijem session token', detail: e.message });
  }
});

// Igra ovde pita da li je placeno. Ako je i dalje "pending", povremeno pitamo MSU
// (dupla provera - redirect browsera moze da pukne ako igrac zatvori tab).
app.get('/api/orders/:id', async (req, res) => {
  const order = db.orders[req.params.id];
  if (!order) return res.status(404).json({ error: 'nema porudzbine' });
  // i "failed" proveravamo jos 15 min (igrac moze da pokusa drugu karticu na istoj strani)
  const recent = Date.now() - Date.parse(order.createdAt) < 15 * 60 * 1000;
  if ((order.status === 'pending' || (order.status === 'failed' && recent)) && Date.now() - order.lastQuery > 5000) {
    order.lastQuery = Date.now();
    const q = await queryApproved(order.id);
    if (q.approved) credit(order, { pgTranId: q.tran && q.tran.pgTranId });
  }
  const p = player(order.playerId);
  res.json({ orderId: order.id, status: order.status, gems: order.gems, wallet: p.gems, message: order.message || '' });
});

// RETURNURL: ovde stize rezultat placanja (POST forma iz browsera igraca)
async function handleReturn(req, res) {
  const p = Object.assign({}, req.query, req.body);
  const order = db.orders[p.merchantPaymentId];
  if (!order) {
    log('RETURNURL za nepoznatu porudzbinu:', p.merchantPaymentId);
    return res.status(404).send(page(false, 'Nepoznata porudžbina.'));
  }

  const hashOk = SECRET_KEY ? safeEqualHex(expectedHash(p), p.sdSha512) : false;
  if (SECRET_KEY && !hashOk) log(`UPOZORENJE: los potpis za ${order.id}`);
  const sameSession = !p.sessionToken || p.sessionToken === order.sessionToken;

  // Uvek potvrdi i preko QUERYTRANSACTION (ne verujemo samo redirectu)
  const q = await queryApproved(order.id);
  const approvedByReturn = hashOk && sameSession && p.responseCode === '00';

  if (q.approved || approvedByReturn) {
    credit(order, { pgTranId: p.pgTranId || (q.tran && q.tran.pgTranId), cardToken: hashOk ? p.cardToken : null });
    return res.send(page(true, `+${order.gems} gemova je u tvom novčaniku.`));
  }

  const msg = p.errorMsg || p.pgTranErrorText || p.responseMsg || 'Plaćanje nije prošlo';
  // Status menjamo samo za autentican (potpisan) rezultat - lazan zahtev ne sme da "obori" pravu porudzbinu.
  if (!order.credited && (hashOk || !SECRET_KEY) && sameSession) {
    order.status = 'failed';
    order.message = msg;
    save();
  }
  log(`placanje nije proslo za ${order.id}: ${msg}${hashOk ? '' : ' (nepotpisan rezultat, status nepromenjen)'}`);
  res.send(page(false, msg));
}
app.post('/pay/return', handleReturn);
app.get('/pay/return', handleReturn);

function esc(s) { return String(s).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c])); }
function page(ok, msg) {
  return `<!DOCTYPE html><html lang="sr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>${ok ? 'Plaćeno' : 'Nije plaćeno'}</title>
<style>body{margin:0;min-height:100vh;display:grid;place-items:center;background:#0b1d2e;color:#f1f5e6;font:18px/1.5 system-ui,sans-serif;text-align:center}
.c{padding:32px;max-width:420px}h1{font-size:40px;margin:0 0 8px;color:${ok ? '#ffd34d' : '#ff6b6b'}}p{margin:6px 0}small{color:#a9c0a8}</style></head>
<body><div class="c"><h1>${ok ? 'PLAĆENO!' : 'NIJE PROŠLO'}</h1><p>${esc(msg)}</p>
<p><small>${ok ? 'Vrati se u igru, gemovi će se pojaviti za par sekundi.' : 'Vrati se u igru i pokušaj ponovo.'}</small></p></div></body></html>`;
}

// ---------------- MOCK MSU (samo za test bez kredencijala) ----------------
if (MOCK) {
  const sessions = {};
  const trans = {};

  app.post('/mock/msu/api/v2', (req, res) => {
    const b = req.body || {};
    if (b.ACTION === 'SESSIONTOKEN') {
      if (!b.MERCHANTPAYMENTID || !b.AMOUNT || !b.RETURNURL) return res.json({ responseCode: '98', responseMsg: 'Declined', errorCode: 'ERR10000', errorMsg: 'Nedostaje parametar' });
      const token = crypto.randomBytes(16).toString('hex');
      let extra = {}; try { extra = JSON.parse(b.EXTRA || '{}'); } catch (_) { /* */ }
      sessions[token] = { id: b.MERCHANTPAYMENTID, amount: b.AMOUNT, currency: b.CURRENCY, customer: b.CUSTOMER, returnUrl: b.RETURNURL, saveCard: extra.SaveCard === 'YES' };
      return res.json({ sessionToken: token, responseCode: '00', responseMsg: 'Approved' });
    }
    if (b.ACTION === 'QUERYTRANSACTION') {
      const t = trans[b.MERCHANTPAYMENTID];
      return res.json({ merchantPaymentId: b.MERCHANTPAYMENTID, responseCode: '00', responseMsg: 'Approved', transactionCount: t ? 1 : 0, transactionList: t ? [t] : [] });
    }
    res.json({ responseCode: '98', responseMsg: 'Declined', errorMsg: 'Mock ne podrzava ' + b.ACTION });
  });

  app.get('/mock/merchant/payment/:token', (req, res) => {
    const s = sessions[req.params.token];
    if (!s) return res.status(404).send('Nepoznat token');
    res.send(`<!DOCTYPE html><html><head><meta charset="utf-8"><title>MOCK HPP</title>
<style>body{font:16px system-ui;background:#f4f4f4;display:grid;place-items:center;min-height:100vh;margin:0}
.c{background:#fff;padding:28px;border-radius:12px;box-shadow:0 4px 20px #0002;width:320px}button{width:100%;padding:12px;margin-top:10px;font-size:16px;border:0;border-radius:8px;cursor:pointer}
.ok{background:#1d9e75;color:#fff}.no{background:#e24b4a;color:#fff}small{color:#777}</style></head><body><div class="c">
<h2>MOCK Payten strana</h2><p>Porudžbina <b>${esc(s.id)}</b><br>Iznos: <b>${esc(s.amount)} ${esc(s.currency)}</b></p>
<form method="post" action="/mock/merchant/payment/${req.params.token}/complete">
${s.saveCard ? '<label><input type="checkbox" name="save" value="1" checked> Sačuvaj karticu</label>' : ''}
<button class="ok" name="outcome" value="ok">Plati (test kartica)</button>
<button class="no" name="outcome" value="fail">Odbij karticu</button></form>
<p><small>Ovo je lažna strana za test. Prava je na test.merchantsafeunipay.com.</small></p></div></body></html>`);
  });

  app.post('/mock/merchant/payment/:token/complete', (req, res) => {
    const token = req.params.token;
    const s = sessions[token];
    if (!s) return res.status(404).send('Nepoznat token');
    const ok = req.body.outcome === 'ok';
    const pgTranId = 'PG' + Date.now();
    trans[s.id] = { pgTranId, transactionStatus: ok ? 'AP' : 'FA', amount: s.amount, currency: s.currency, customerId: s.customer };
    const f = {
      merchantPaymentId: s.id, customerId: s.customer, sessionToken: token,
      responseCode: ok ? '00' : '99', responseMsg: ok ? 'Approved' : 'Declined',
      pgTranId, random: crypto.randomBytes(8).toString('hex'),
    };
    if (ok && req.body.save === '1') f.cardToken = crypto.randomBytes(8).toString('hex');
    if (!ok) f.errorMsg = 'Kartica je odbijena (test)';
    f.sdSha512 = sha512Hex([f.merchantPaymentId, f.customerId, f.sessionToken, f.responseCode, f.random, SECRET_KEY].join('|'));
    const inputs = Object.entries(f).map(([k, v]) => `<input type="hidden" name="${k}" value="${esc(v)}">`).join('');
    res.send(`<!DOCTYPE html><html><body onload="document.forms[0].submit()"><form method="post" action="${esc(s.returnUrl)}">${inputs}<noscript><button>Nastavi</button></noscript></form></body></html>`);
  });
}

app.listen(PORT, () => {
  log(`Backend radi na ${BASE_URL}  (MSU: ${MOCK ? 'MOCK' : MSU_API_URL})`);
  if (!MOCK && !SECRET_KEY) log('UPOZORENJE: MSU_SECRET_KEY nije podesen - potpis se ne proverava, oslanjam se na QUERYTRANSACTION.');
});
