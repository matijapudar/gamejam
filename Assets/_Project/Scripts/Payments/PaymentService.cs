using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Jedina skripta koja prica sa backendom. Igra NIKAD ne zna Payten kredencijale
/// i nikad sama ne dodaje gemove - samo pita backend (on proverava placanje).
///
/// Nastaje sam (PaymentService.I) i prezivljava ucitavanje scene.
///   I.Gems / I.RespawnCost / I.Packs       - poslednje stanje sa servera
///   I.BuyPack(packId, saveCard)            - otvara Payten stranu i ceka rezultat
///   I.SpendForRespawn(callback)            - skida gemove za respawn (na serveru)
/// </summary>
public class PaymentService : MonoBehaviour
{
    static PaymentService instance;
    public static bool HasInstance { get { return instance != null; } }
    public static PaymentService I
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("PaymentService");
                instance = go.AddComponent<PaymentService>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    public int Gems { get; private set; }
    public int RespawnCost { get; private set; }
    public bool HasSavedCard { get; private set; }
    /// <summary>Sacuvana kartica za prikaz (npr. MASTERCARD, 8652). Token zna samo server.</summary>
    public string SavedCardBrand { get; private set; }
    public string SavedCardLast4 { get; private set; }
    public string Currency { get; private set; }
    public PackDto[] Packs { get; private set; }
    public bool PurchaseInProgress { get; private set; }
    public bool Online { get; private set; }

    Coroutine pollRoutine;

    string Base { get { return GameConfig.I.backendUrl.TrimEnd('/'); } }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        RespawnCost = GameConfig.I.respawnCostGems;
        Currency = "RSD";
        Packs = new PackDto[0];
    }

    void Start()
    {
        RefreshShop();
        RefreshWallet();
    }

    // ---------------- javni API ----------------

    public void RefreshShop()
    {
        StartCoroutine(Send("GET", "/api/shop", null, (ok, text) =>
        {
            if (!ok) return;
            ShopDto d = Parse<ShopDto>(text);
            if (d == null) return;
            if (d.respawnCost > 0) RespawnCost = d.respawnCost;
            if (!string.IsNullOrEmpty(d.currency)) Currency = d.currency;
            if (d.packs != null) Packs = d.packs;
            GameEvents.RaiseGemsChanged(Gems);
        }));
    }

    public void RefreshWallet()
    {
        StartCoroutine(Send("GET", "/api/players/" + PlayerIdentity.Id, null, (ok, text) =>
        {
            Online = ok;
            if (!ok) return;
            PlayerDto d = Parse<PlayerDto>(text);
            if (d == null) return;
            HasSavedCard = d.hasSavedCard;
            SavedCardBrand = d.savedCardBrand;
            SavedCardLast4 = d.savedCardLast4;
            SetGems(d.gems);
        }));
    }

    /// <summary>Skida cenu respawna na serveru. callback(true) = moze respawn.</summary>
    public void SpendForRespawn(Action<bool> callback)
    {
        var body = new SpendRequest { reason = "respawn", requestId = Guid.NewGuid().ToString("N") };
        StartCoroutine(Send("POST", "/api/players/" + PlayerIdentity.Id + "/spend", JsonUtility.ToJson(body), (ok, text) =>
        {
            SpendResponse r = Parse<SpendResponse>(text);
            if (r != null) SetGems(r.gems);
            bool success = ok && r != null && r.ok;
            if (!success)
            {
                if (r != null && r.needed > 0) GameEvents.RaiseToast("You need " + r.needed + " gems");
                else if (!ok) GameEvents.RaiseToast("No connection to the server");
            }
            if (callback != null) callback(success);
        }));
    }

    /// <summary>Kupovina paketa: backend napravi porudzbinu, otvori se Payten strana, igra ceka rezultat.</summary>
    public void BuyPack(string packId, bool saveCard)
    {
        if (PurchaseInProgress) return;
        PurchaseInProgress = true;
        var body = new OrderRequest { playerId = PlayerIdentity.Id, packId = packId, saveCard = saveCard };
        StartCoroutine(Send("POST", "/api/orders", JsonUtility.ToJson(body), (ok, text) =>
        {
            OrderResponse r = Parse<OrderResponse>(text);
            if (!ok || r == null || string.IsNullOrEmpty(r.paymentUrl))
            {
                PurchaseInProgress = false;
                string msg = (r != null && !string.IsNullOrEmpty(r.error)) ? r.error : "Shop is not available right now";
                GameEvents.RaisePurchaseFailed(msg);
                GameEvents.RaiseToast(msg);
                return;
            }
            Application.OpenURL(r.paymentUrl);
            GameEvents.RaisePurchaseStarted();
            pollRoutine = StartCoroutine(PollOrder(r.orderId));
        }));
    }

    /// <summary>Igrac je odustao od cekanja (porudzbina na serveru ostaje; ako plati kasnije, gemovi stizu).</summary>
    /// <summary>LVL 3 one-click: kupovina sacuvanom karticom, bez Payten strane (server naplati preko CARDTOKEN).</summary>
    public void BuyPackOneClick(string packId)
    {
        if (PurchaseInProgress) return;
        PurchaseInProgress = true;
        GameEvents.RaisePurchaseStarted();
        var body = new OneClickRequest { playerId = PlayerIdentity.Id, packId = packId };
        StartCoroutine(Send("POST", "/api/orders/oneclick", JsonUtility.ToJson(body), (ok, text) =>
        {
            PurchaseInProgress = false;
            OneClickResponse r = Parse<OneClickResponse>(text);
            if (ok && r != null && r.ok)
            {
                SetGems(r.wallet);
                GameEvents.RaisePurchaseCompleted(r.gems);
                GameEvents.RaiseToast("+" + r.gems + " gems!");
                return;
            }
            string msg = (r != null && !string.IsNullOrEmpty(r.error)) ? r.error : "Payment failed";
            GameEvents.RaisePurchaseFailed(msg);
            GameEvents.RaiseToast(msg);
            RefreshWallet();   // ako je kartica nevazeca, server ju je zaboravio
        }));
    }

    /// <summary>Igrac brise sacuvanu karticu.</summary>
    public void ForgetSavedCard()
    {
        StartCoroutine(Send("POST", "/api/players/" + PlayerIdentity.Id + "/forget-card", "{}", (ok, text) =>
        {
            HasSavedCard = false;
            SavedCardBrand = SavedCardLast4 = "";
            GameEvents.RaiseGemsChanged(Gems);   // osvezi prodavnicu
        }));
    }

    public void CancelPurchase()
    {
        if (pollRoutine != null) StopCoroutine(pollRoutine);
        pollRoutine = null;
        PurchaseInProgress = false;
        GameEvents.RaisePurchaseFailed("Purchase cancelled");
        RefreshWallet();
    }

    // ---------------- interno ----------------

    IEnumerator PollOrder(string orderId)
    {
        var cfg = GameConfig.I;
        float waited = 0f;
        while (waited < cfg.purchaseTimeout)
        {
            yield return new WaitForSecondsRealtime(cfg.purchasePollInterval);
            waited += cfg.purchasePollInterval;

            string status = null, message = null;
            int gems = 0, wallet = -1;
            yield return Send("GET", "/api/orders/" + orderId, null, (ok, text) =>
            {
                if (!ok) return;
                OrderStatusDto d = Parse<OrderStatusDto>(text);
                if (d == null) return;
                status = d.status; message = d.message; gems = d.gems; wallet = d.wallet;
            });

            if (status == "paid")
            {
                PurchaseInProgress = false;
                pollRoutine = null;
                if (wallet >= 0) SetGems(wallet);
                GameEvents.RaisePurchaseCompleted(gems);
                GameEvents.RaiseToast("+" + gems + " gems!");
                yield break;
            }
            if (status == "failed")
            {
                PurchaseInProgress = false;
                pollRoutine = null;
                string msg = string.IsNullOrEmpty(message) ? "Payment failed" : message;
                GameEvents.RaisePurchaseFailed(msg);
                GameEvents.RaiseToast(msg + " - try again");
                yield break;
            }
        }
        PurchaseInProgress = false;
        pollRoutine = null;
        GameEvents.RaisePurchaseFailed("Payment timed out");
        RefreshWallet();
    }

    void SetGems(int g)
    {
        Gems = Mathf.Max(0, g);
        GameEvents.RaiseGemsChanged(Gems);
    }

    IEnumerator Send(string method, string path, string json, Action<bool, string> done)
    {
        using (var req = new UnityWebRequest(Base + path, method))
        {
            req.downloadHandler = new DownloadHandlerBuffer();
            if (json != null)
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            req.timeout = 15;
            yield return req.SendWebRequest();

            bool ok = req.result == UnityWebRequest.Result.Success;
            string text = req.downloadHandler != null ? req.downloadHandler.text : "";
            if (!ok) Debug.LogWarning("PaymentService " + method + " " + path + ": " + req.error + " " + text);
            done(ok, text);
        }
    }

    static T Parse<T>(string text) where T : class
    {
        if (string.IsNullOrEmpty(text)) return null;
        try { return JsonUtility.FromJson<T>(text); }
        catch (Exception) { return null; }
    }

    // ---------------- JSON oblici (isti kao na backendu) ----------------
    [Serializable] public class PackDto { public string id; public string name; public int gems; public string amount; }
    [Serializable] class ShopDto { public string currency; public int respawnCost; public PackDto[] packs; }
    [Serializable] class PlayerDto { public string playerId; public int gems; public bool hasSavedCard; public string savedCardBrand; public string savedCardLast4; }
    [Serializable] class OneClickRequest { public string playerId; public string packId; }
    [Serializable] class OneClickResponse { public bool ok; public string orderId; public int gems; public int wallet; public string error; public bool needHpp; }
    [Serializable] class SpendRequest { public string reason; public string requestId; }
    [Serializable] class SpendResponse { public bool ok; public int gems; public int needed; public bool repeated; }
    [Serializable] class OrderRequest { public string playerId; public string packId; public bool saveCard; }
    [Serializable] class OrderResponse { public string orderId; public string paymentUrl; public string error; }
    [Serializable] class OrderStatusDto { public string orderId; public string status; public int gems; public int wallet; public string message; }
}
