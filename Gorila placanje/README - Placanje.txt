GORILA I GLJIVE - KUPOVINA GEMOVA I RESPAWN (Payten MSU)

Ideja: kad pogines, pojavi se arkadni CONTINUE? ekran sa odbrojavanjem.
Platis 100 gemova i nastavljas tamo gde si pao, sa punim zdravljem
(gorila zadrzava stetu). Nemas gemove? "Kupi gemove" -> Payten strana ->
vratis se u igru -> gemovi stignu -> NASTAVI.

Po Payten quest liniji ovo pokriva:
  LVL 1  Session token sa backenda
  LVL 2  HPP kupovina + RETURNURL -> item (gemovi) u inventaru   <- obavezni minimum
  + priprema za LVL 3: opcija "Sacuvaj karticu" (EXTRA SaveCard), backend cuva cardToken


==============================================================
1. STA JE U PAKETU
==============================================================

backend/                      Node.js server (stavite ga u repo kao folder backend/)
  server.js                   sav kod servera
  package.json
  .env.example                primer podesavanja -> iskopiraj u .env
  .gitignore                  .env i db.json NIKAD ne idu na GitHub

unity/Assets/_Project/Scripts  CEO folder skripti (zameni stari)
  NOVO:   Payments/PaymentService.cs   jedina skripta koja prica sa backendom
          Payments/PlayerIdentity.cs   trajni ID igraca (PlayerPrefs)
          Payments/ShopBinder.cs       prodavnica gemova (UI)
          Payments/ContinueBinder.cs   CONTINUE? ekran (UI)
  IZMENE: Core/GameEvents.cs     GameState.Continue + eventi za gemove i respawn
          Core/GameConfig.cs     backendUrl, continueSeconds, respawnInvulnTime...
          Game/GameManager.cs    posle smrti -> CONTINUE?, ContinueWithGems(), GiveUp()
          Player/PlayerStats.cs  Revive()
          Player/PlayerController.cs  PrepareRespawn()
          UI/HUDBinder.cs        polje gemsText (broj gemova u HUD-u)
  Javi Dev B-u da povuce Core (dodat je GameState.Continue i event PlayerRespawned).


==============================================================
2. POKRETANJE BACKENDA (5 minuta)
==============================================================

Treba Node.js 18 ili noviji (nodejs.org ili: winget install OpenJS.NodeJS.LTS).

  cd backend
  npm install
  copy .env.example .env        (na Mac/Linux: cp .env.example .env)

A) TEST BEZ PAYTEN KREDENCIJALA (odmah radi):
  npm run mock
  -> server na http://localhost:3000 sa LAZNOM Payten stranom
     (dugmad "Plati" i "Odbij karticu"). Ceo tok radi kao pravi.

B) PRAVI PAYTEN TEST:
  U .env upisi: MSU_MOCK=0, MSU_MERCHANT, MSU_MERCHANTUSER, MSU_MERCHANTPASSWORD,
  MSU_SECRET_KEY i TEAM_PREFIX (npr. team07). Zatim:
  npm start

  RETURNURL mora da bude adresa do koje Payten strana moze da preusmeri browser.
  Ako localhost ne prolazi, napravi javnu https adresu tunelom:
    npx cloudflared tunnel --url http://localhost:3000
  (ili ngrok). Dobijenu https://....trycloudflare.com adresu upisi u
  PUBLIC_BASE_URL u .env i restartuj server. Isto upisi i u GameConfig.backendUrl.

Provera: otvori http://localhost:3000/api/health -> {"ok":true,...}


==============================================================
3. UNITY PODESAVANJE
==============================================================

1. Zameni folder Scripts novim (ili iskopiraj samo nove/izmenjene fajlove).
2. GameConfig asset -> "Placanje i respawn": Backend Url = http://localhost:3000
3. HTTP na localhost: Edit -> Project Settings -> Player -> Other Settings ->
   "Allow downloads over HTTP" = Always allowed. (Za https tunel ne treba.)
4. UI (pravi UI dizajner, ti samo prevuces reference):

   CONTINUE? panel -> ContinueBinder (na objektu koji je UVEK aktivan, npr. Canvas):
     Panel, Countdown Text (veliki broj 10..0), Cost Text ("100 gemova"),
     Gems Text ("Imas: 250"), Continue Button + Continue Label,
     Shop Button ("Kupi gemove"), Give Up Button ("Odustani"), Shop = ShopBinder
   Prodavnica -> ShopBinder (takodje na uvek aktivnom objektu):
     Panel, Pack Buttons (3 dugmeta - tekst "300 gemova / 499.00 RSD" puni skripta),
     Save Card Toggle ("Sacuvaj karticu"), Gems Text, Status Text,
     Close Button, Cancel Wait Button ("Odustani od cekanja"),
     Open Buttons (npr. dugme "Prodavnica" na naslovnom ekranu)
   HUD: HUDBinder -> Gems Text (broj gemova)

   Panel prodavnice treba da bude IZNAD CONTINUE? panela (nize u Hierarchy).
5. PaymentService ne treba stavljati u scenu - napravi se sam.

Test: npm run mock -> Play -> Enter -> pusti da te ubije bure ->
CONTINUE? -> Kupi gemove -> paket -> otvori se browser -> "Plati" ->
vrati se u igru -> za 2 s stignu gemovi -> NASTAVI (ili Enter).


==============================================================
4. KAKO SMO POKRILI "6 GRESAKA" IZ PREZENTACIJE
==============================================================

1 Kredencijali u klijentu  -> MERCHANTPASSWORD je samo u backend/.env; igra zna samo backendUrl.
2 Verujes frontendu        -> gemove dodaje SAMO backend posle provere sdSha512 potpisa
                              i QUERYTRANSACTION (status AP). Igra samo pita "je l' placeno?".
                              Cenu respawna i paketa zna samo server.
3 Cuvas karticu            -> cuva se samo cardToken (ako igrac stikla "Sacuvaj karticu").
4 Recikliras order ID      -> svaka kupovina = novi MERCHANTPAYMENTID: team07-<vreme>-<random>.
5 Dupli loot               -> gemovi se dodeljuju tacno jednom po porudzbini (refresh
                              RETURNURL-a ne dodaje opet). Respawn ima requestId, pa
                              ponovljen zahtev ne skida gemove dvaput.
6 MIT bez pitanja          -> nema automatske naplate; svaka kupovina je klik igraca (CIT).

Dupla provera: ako igrac zatvori tab pre povratka, igra i dalje pita backend,
a backend na svakih 5 s pita MSU (QUERYTRANSACTION) - gemovi stignu svejedno.
Lazan RETURNURL sa losim potpisom ne dodaje gemove i ne kvari pravu porudzbinu.


==============================================================
5. BACKEND API (za vas, igra ovo vec koristi)
==============================================================

GET  /api/shop                    paketi + cena respawna
GET  /api/players/:id             {gems, hasSavedCard}
POST /api/players/:id/spend       {reason:"respawn", requestId}  -> 402 ako nema dovoljno
POST /api/orders                  {playerId, packId, saveCard}   -> {orderId, paymentUrl}
GET  /api/orders/:id              {status: pending|paid|failed, gems, wallet}
POST /pay/return                  RETURNURL (ovde Payten salje rezultat)

Paketi (menjaju se u server.js -> PACKS):
  small   100 gemova   199.00 RSD
  medium  300 gemova   499.00 RSD
  large  1000 gemova  1499.00 RSD
Respawn: 100 gemova (RESPAWN_COST u .env)


==============================================================
6. ZA DEMO PRED ZIRIJEM
==============================================================

1. Pokazi novcanik: 0 gemova.
2. Pogini -> CONTINUE? 10..9..8 -> "Kupi gemove" -> "300 gemova".
3. Payten test strana -> test kartica -> 3-D Secure -> PLACENO.
4. Nazad u igru: "+300 gemova!" -> NASTAVI -> igrac ustaje, gorila je i dalje ranjena.
5. Pokazi terminal backenda: porudzbina, +300, -100 (dokaz da server odlucuje).
Recenica za ziri: "Placanje nije dodatak igri - CONTINUE? je game mechanic."


==============================================================
7. SLEDECI LEVELI (ako ostane vremena)
==============================================================

LVL 3  One-click: cardToken se vec cuva; sledeca kupovina koristi CARDTOKEN
       umesto unosa kartice (pitaj Payten mentore za tacan poziv u vasem test nalogu).
BONUS  Pay by Link "Drugar te casti": dugme koje pravi link za placanje i
       salje ga prijatelju - gemovi stizu tebi.
