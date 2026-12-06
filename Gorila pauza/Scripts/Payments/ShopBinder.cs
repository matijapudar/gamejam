using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Prodavnica gemova. Panel pravi UI dizajner; ova skripta samo puni tekstove i reaguje na klikove.
/// Paketi (kolicina i cena) stizu sa servera - na dugmicima se prikazuju redom kako ih server posalje.
/// Dok je prodavnica otvorena, odbrojavanje na CONTINUE? ekranu stoji.
/// </summary>
public class ShopBinder : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    [SerializeField] GameObject panel;
    [SerializeField] Button[] packButtons;          // po jedno dugme za svaki paket
    [SerializeField] TMP_Text[] packLabels;         // tekst na dugmetu (opciono, inace trazi u detetu)
    [SerializeField] Toggle saveCardToggle;         // "Sacuvaj karticu za sledeci put"
    [SerializeField] TMP_Text gemsText;
    [SerializeField] TMP_Text statusText;
    [SerializeField] Button closeButton;
    [SerializeField] Button cancelWaitButton;       // "Odustani" dok ceka placanje
    [SerializeField] Button[] openButtons;          // dugmici koji otvaraju prodavnicu (naslovni ekran, CONTINUE?)

    void Awake()
    {
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (cancelWaitButton != null) cancelWaitButton.onClick.AddListener(() => PaymentService.I.CancelPurchase());
        if (openButtons != null)
            foreach (Button b in openButtons) if (b != null) b.onClick.AddListener(Open);
        if (packButtons != null)
            for (int i = 0; i < packButtons.Length; i++)
            {
                int index = i;
                if (packButtons[i] != null) packButtons[i].onClick.AddListener(() => Buy(index));
            }
        SetVisible(false);
    }

    void OnEnable()
    {
        GameEvents.GemsChanged += OnGems;
        GameEvents.PurchaseStarted += OnStarted;
        GameEvents.PurchaseCompleted += OnCompleted;
        GameEvents.PurchaseFailed += OnFailed;
    }

    void OnDisable()
    {
        GameEvents.GemsChanged -= OnGems;
        GameEvents.PurchaseStarted -= OnStarted;
        GameEvents.PurchaseCompleted -= OnCompleted;
        GameEvents.PurchaseFailed -= OnFailed;
        IsOpen = false;
    }

    public void Open()
    {
        PaymentService.I.RefreshShop();
        PaymentService.I.RefreshWallet();
        SetVisible(true);
        SetStatus(PaymentService.I.PurchaseInProgress ? "Čekam plaćanje u browseru..." : "Izaberi paket");
        Refresh();
    }

    public void Close()
    {
        SetVisible(false);
    }

    void SetVisible(bool on)
    {
        IsOpen = on;
        if (panel != null) panel.SetActive(on);
    }

    void Buy(int index)
    {
        var packs = PaymentService.I.Packs;
        if (packs == null || index >= packs.Length) return;
        bool save = saveCardToggle != null && saveCardToggle.isOn;
        SetStatus("Otvaram Payten stranu...");
        PaymentService.I.BuyPack(packs[index].id, save);
        Refresh();
    }

    void Refresh()
    {
        var ps = PaymentService.I;
        if (gemsText != null) gemsText.text = ps.Gems.ToString();
        var packs = ps.Packs;
        if (packButtons == null) return;
        for (int i = 0; i < packButtons.Length; i++)
        {
            if (packButtons[i] == null) continue;
            bool has = packs != null && i < packs.Length;
            packButtons[i].gameObject.SetActive(has);
            packButtons[i].interactable = has && !ps.PurchaseInProgress;
            if (!has) continue;
            TMP_Text label = (packLabels != null && i < packLabels.Length && packLabels[i] != null)
                ? packLabels[i] : packButtons[i].GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = packs[i].gems + " gemova\n" + packs[i].amount + " " + ps.Currency;
        }
        if (cancelWaitButton != null) cancelWaitButton.gameObject.SetActive(ps.PurchaseInProgress);
    }

    void SetStatus(string s) { if (statusText != null) statusText.text = s; }

    void OnGems(int g) { if (IsOpen) Refresh(); }
    void OnStarted() { SetStatus("Plati u browseru, pa se vrati u igru..."); Refresh(); }
    void OnCompleted(int gems) { SetStatus("Stiglo je " + gems + " gemova!"); Refresh(); }
    void OnFailed(string msg) { SetStatus(msg); Refresh(); }
}
