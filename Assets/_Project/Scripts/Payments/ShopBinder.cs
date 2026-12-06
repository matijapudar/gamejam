using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Prodavnica gemova. Paketi (kolicina i cena) stizu sa servera i prikazuju se redom.
/// Klik na paket -> backend napravi porudzbinu -> otvori se Payten strana u browseru ->
/// igra ceka da backend potvrdi placanje -> gemovi stignu.
/// Dok je prodavnica otvorena, odbrojavanje na CONTINUE? ekranu stoji.
///
/// Pravi ga ContinueBinder (isti objekat i Canvas); panel se sam napravi u Awake.
/// </summary>
public class ShopBinder : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    const int PackSlots = 3;

    GameObject panel;
    readonly Button[] packButtons = new Button[PackSlots];
    readonly TMP_Text[] packLabels = new TMP_Text[PackSlots];
    Toggle saveCardToggle;
    TMP_Text gemsText, statusText;
    Button closeButton, cancelWaitButton;

    void Awake()
    {
        Build();
        closeButton.onClick.AddListener(Close);
        cancelWaitButton.onClick.AddListener(() => PaymentService.I.CancelPurchase());
        for (int i = 0; i < PackSlots; i++)
        {
            int index = i;
            packButtons[i].onClick.AddListener(() => Buy(index));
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
        SetStatus(PaymentService.I.PurchaseInProgress ? "Cekam placanje u browseru..." : "Izaberi paket");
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
        gemsText.text = "Imas: " + ps.Gems + " gemova";
        var packs = ps.Packs;
        bool any = packs != null && packs.Length > 0;
        for (int i = 0; i < PackSlots; i++)
        {
            bool has = packs != null && i < packs.Length;
            packButtons[i].gameObject.SetActive(has);
            packButtons[i].interactable = has && !ps.PurchaseInProgress;
            if (has) packLabels[i].text = packs[i].gems + " gemova  -  " + packs[i].amount + " " + ps.Currency;
        }
        cancelWaitButton.gameObject.SetActive(ps.PurchaseInProgress);
        if (!any && !ps.PurchaseInProgress) SetStatus(ps.Online ? "Ucitavam pakete..." : "Nema veze sa serverom (pokreni backend)");
    }

    void SetStatus(string s) { if (statusText != null) statusText.text = s; }

    void Update()
    {
        // paketi stizu sa servera malo posle otvaranja
        if (IsOpen && Time.frameCount % 30 == 0) Refresh();
    }

    void OnGems(int g) { if (IsOpen) Refresh(); }
    void OnStarted() { SetStatus("Plati u browseru, pa se vrati u igru..."); Refresh(); }
    void OnCompleted(int gems) { SetStatus("Stiglo je " + gems + " gemova!"); Refresh(); }
    void OnFailed(string msg) { SetStatus(Ascii(msg)); Refresh(); }

    // poruke sa servera mogu imati kvacice, a podrazumevani TMP font ih nema
    static string Ascii(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        return s.Replace('č', 'c').Replace('ć', 'c').Replace('š', 's').Replace('ž', 'z').Replace('đ', 'd')
                .Replace('Č', 'C').Replace('Ć', 'C').Replace('Š', 'S').Replace('Ž', 'Z').Replace('Đ', 'D');
    }

    // ---------------- UI ----------------

    void Build()
    {
        panel = UiKit.Root("ShopRoot", transform);
        UiKit.Overlay(panel.transform);

        Image box = UiKit.Panel("Panel", panel.transform, 230f, 210f, Vector2.zero);

        TMP_Text title = UiKit.Text("Title", box.transform, "PRODAVNICA", 18f, UiKit.Gold);
        UiKit.Size(title.rectTransform, 220f, 24f, new Vector2(0f, 80f));

        gemsText = UiKit.Text("Gems", box.transform, "Imas: 0 gemova", 9f, UiKit.Light);
        UiKit.Size(gemsText.rectTransform, 220f, 12f, new Vector2(0f, 60f));

        for (int i = 0; i < PackSlots; i++)
            packButtons[i] = UiKit.Button("Paket" + (i + 1), box.transform, 190f, 24f, new Vector2(0f, 34f - i * 28f), "...", out packLabels[i]);

        saveCardToggle = MakeToggle(box.transform, new Vector2(0f, -54f), "Sacuvaj karticu za sledeci put");

        statusText = UiKit.Text("Status", box.transform, "", 8f, UiKit.Gold);
        UiKit.Size(statusText.rectTransform, 220f, 12f, new Vector2(0f, -70f));

        closeButton = UiKit.Button("BtnZatvori", box.transform, 90f, 20f, new Vector2(-50f, -88f), "ZATVORI", out _);
        cancelWaitButton = UiKit.Button("BtnOdustani", box.transform, 90f, 20f, new Vector2(50f, -88f), "ODUSTANI", out _);
    }

    Toggle MakeToggle(Transform parent, Vector2 pos, string text)
    {
        GameObject root = new GameObject("SaveCard", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        UiKit.Size((RectTransform)root.transform, 190f, 14f, pos);

        Image box = UiKit.Img("Box", root.transform, null, Image.Type.Simple);
        box.color = UiKit.Light;
        RectTransform br = box.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0f, 0.5f);
        br.pivot = new Vector2(0f, 0.5f);
        br.sizeDelta = new Vector2(10f, 10f);
        br.anchoredPosition = new Vector2(10f, 0f);

        Image check = UiKit.Img("Check", box.transform, null, Image.Type.Simple);
        check.color = new Color32(0xB8, 0x2E, 0x2E, 255);   // crvena kao pecurka
        UiKit.Size(check.rectTransform, 6f, 6f, Vector2.zero);

        TMP_Text label = UiKit.Text("Label", root.transform, text, 8f, UiKit.Light);
        RectTransform lr = label.rectTransform;
        lr.anchorMin = new Vector2(0f, 0f);
        lr.anchorMax = new Vector2(1f, 1f);
        lr.offsetMin = new Vector2(26f, 0f);
        lr.offsetMax = Vector2.zero;
        label.alignment = TextAlignmentOptions.Left;

        Toggle t = root.AddComponent<Toggle>();
        t.targetGraphic = box;
        t.graphic = check;
        t.isOn = false;
        return t;
    }
}
