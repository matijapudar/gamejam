using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// CONTINUE? ekran posle smrti: odbrojavanje, cena u gemovima i tri dugmeta.
///   Nastavi (Enter)  -> skida gemove na serveru i vraca igraca tamo gde je pao
///   Kupi gemove      -> otvara prodavnicu (odbrojavanje stoji dok je otvorena)
///   Odustani         -> KRAJ IGRE
/// Prikazuje i broj gemova gore desno (ispod ikonice pauze).
///
/// NISTA NE TREBA PODESAVATI U SCENI: skripta sama napravi sebe, svoj Canvas i prodavnicu (ShopBinder)
/// u svakoj sceni sa GameManager-om. Koristi iste sprite-ove kao pauza (Resources/UI/Pause).
/// Tekstovi su bez kvacica (Č, Š, Ž) jer ih podrazumevani TMP font nema.
/// </summary>
public class ContinueBinder : MonoBehaviour
{
    GameObject panel;
    TMP_Text countdownText, costText, gemsText, continueLabel, hudGemsText;
    Image hudGemIcon;
    Button continueButton, shopButton, giveUpButton;
    ShopBinder shop;

    // ---------------- sam se napravi u svakoj sceni sa GameManager-om ----------------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureExists();
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode mode) { EnsureExists(); }

    static void EnsureExists()
    {
        if (Object.FindAnyObjectByType<GameManager>() == null) return;
        if (Object.FindAnyObjectByType<ContinueBinder>() != null) return;
        new GameObject("PaymentUI").AddComponent<ContinueBinder>();
    }

    // ---------------- zivot ----------------

    void Awake()
    {
        UiKit.MakeCanvas(gameObject, 60);   // iznad HUD-a, ispod pauze nije bitno (ne mogu zajedno)
        BuildContinue();
        shop = gameObject.AddComponent<ShopBinder>();   // pravi svoj panel iznad CONTINUE? panela

        continueButton.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.ContinueWithGems(); });
        giveUpButton.onClick.AddListener(() => { if (GameManager.Instance != null) GameManager.Instance.GiveUp(); });
        shopButton.onClick.AddListener(() => shop.Open());
        panel.SetActive(false);
    }

    void Start()
    {
        PaymentService.I.RefreshWallet();   // da broj gemova u HUD-u bude tacan od pocetka
        GameState s = GameManager.Instance != null ? GameManager.Instance.State : GameState.Title;
        ShowHudGems(s != GameState.Title);
        OnGems(PaymentService.I.Gems);
    }

    void OnEnable()
    {
        GameEvents.GameStateChanged += OnState;
        GameEvents.GemsChanged += OnGems;
    }

    void OnDisable()
    {
        GameEvents.GameStateChanged -= OnState;
        GameEvents.GemsChanged -= OnGems;
    }

    void OnState(GameState s)
    {
        panel.SetActive(s == GameState.Continue);
        ShowHudGems(s != GameState.Title);
        if (s != GameState.Continue && shop != null) shop.Close();
    }

    void OnGems(int gems)
    {
        if (hudGemsText == null) return;
        hudGemsText.text = gems.ToString();
        // ikonica gema stoji odmah levo od broja
        float w = hudGemsText.GetPreferredValues(hudGemsText.text).x;
        hudGemIcon.rectTransform.anchoredPosition = new Vector2(-26f - w - 3f, -14f);
    }

    void ShowHudGems(bool on)
    {
        on = false;   // gemovi su sada u HUD-u, poravnati sa zdravljem i gladi (HudSkin)
        hudGemsText.gameObject.SetActive(on);
        hudGemIcon.gameObject.SetActive(on);
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Continue) return;

        var ps = PaymentService.I;
        int cost = ps.RespawnCost;
        bool enough = ps.Gems >= cost;

        countdownText.text = Mathf.CeilToInt(gm.ContinueTimeLeft).ToString();
        costText.text = "Cost: " + cost + " gems";
        gemsText.text = "You have: " + ps.Gems + (ps.Online ? "" : "  (no server)");
        continueButton.interactable = enough && !gm.ContinueBusy;
        continueLabel.text = gm.ContinueBusy ? "..." : (enough ? "CONTINUE" : "NOT ENOUGH GEMS");
    }

    // ---------------- UI ----------------

    void BuildContinue()
    {
        // gore desno, levo od ikonice pauze: [ikonica gema] [broj]
        hudGemsText = UiKit.Text("HudGems", transform, "0", 8f, UiKit.Light);
        hudGemsText.enableAutoSizing = false;
        hudGemsText.fontSize = 8f;
        RectTransform hr = hudGemsText.rectTransform;
        hr.anchorMin = hr.anchorMax = new Vector2(1f, 1f);
        hr.pivot = new Vector2(1f, 0.5f);
        hr.sizeDelta = new Vector2(60f, 16f);
        hr.anchoredPosition = new Vector2(-26f, -14f);  // u visini sredine ikonice pauze
        hudGemsText.alignment = TextAlignmentOptions.Right;

        hudGemIcon = UiKit.Img("HudGemIcon", transform, Resources.Load<Sprite>("UI/HUD/hud_gem"), Image.Type.Simple);
        hudGemIcon.SetNativeSize();                     // 13 x 11 piksela
        hudGemIcon.raycastTarget = false;
        RectTransform ir = hudGemIcon.rectTransform;
        ir.anchorMin = ir.anchorMax = new Vector2(1f, 1f);
        ir.pivot = new Vector2(1f, 0.5f);
        ir.anchoredPosition = new Vector2(-40f, -14f);

        panel = UiKit.Root("ContinueRoot", transform);
        UiKit.Overlay(panel.transform);

        Image box = UiKit.Panel("Panel", panel.transform, 200f, 200f, new Vector2(0f, 0f));

        TMP_Text title = UiKit.Text("Title", box.transform, "CONTINUE?", 20f, UiKit.Gold);
        UiKit.Size(title.rectTransform, 190f, 26f, new Vector2(0f, 74f));

        countdownText = UiKit.Text("Countdown", box.transform, "10", 36f, UiKit.Light);
        UiKit.Size(countdownText.rectTransform, 120f, 40f, new Vector2(0f, 40f));

        costText = UiKit.Text("Cost", box.transform, "Cost: 100 gems", 9f, UiKit.Light);
        UiKit.Size(costText.rectTransform, 190f, 12f, new Vector2(0f, 14f));

        gemsText = UiKit.Text("Gems", box.transform, "You have: 0", 9f, UiKit.Light);
        UiKit.Size(gemsText.rectTransform, 190f, 12f, new Vector2(0f, 2f));

        continueButton = UiKit.Button("BtnNastavi", box.transform, 150f, 22f, new Vector2(0f, -24f), "CONTINUE", out continueLabel);
        shopButton = UiKit.Button("BtnKupi", box.transform, 150f, 22f, new Vector2(0f, -50f), "BUY GEMS", out _);
        giveUpButton = UiKit.Button("BtnOdustani", box.transform, 150f, 22f, new Vector2(0f, -76f), "GIVE UP", out _);
    }
}

/// <summary>Pomocne metode za pravljenje UI-ja iz koda (Canvas, panel, dugmad, tekst) u stilu pauze.</summary>
public static class UiKit
{
    public static readonly Color Light = new Color32(0xF2, 0xE6, 0xC8, 255);
    public static readonly Color Gold = new Color32(0xF2, 0xC1, 0x4E, 255);

    const string SpritePath = "UI/Pause/";

    public static Canvas MakeCanvas(GameObject go, int order)
    {
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        canvas.pixelPerfect = true;
        canvas.referencePixelsPerUnit = 32f;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(512f, 288f);
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 32f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static Sprite S(string name)
    {
        Sprite s = Resources.Load<Sprite>(SpritePath + name);
        if (s == null) Debug.LogWarning("UiKit: nema sprite-a Resources/" + SpritePath + name);
        return s;
    }

    public static GameObject Root(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Stretch((RectTransform)go.transform);
        return go;
    }

    public static Image Overlay(Transform parent)
    {
        Image img = Img("Overlay", parent, null, Image.Type.Simple);
        img.color = new Color32(0x0A, 0x08, 0x0E, 165);
        Stretch(img.rectTransform);
        return img;
    }

    public static Image Panel(string name, Transform parent, float w, float h, Vector2 pos)
    {
        Image img = Img(name, parent, S("pauza_panel"), Image.Type.Tiled);
        Size(img.rectTransform, w, h, pos);
        return img;
    }

    public static Button Button(string name, Transform parent, float w, float h, Vector2 pos, string text, out TMP_Text label)
    {
        Image bg = Img(name, parent, S("pauza_dugme_normal"), Image.Type.Sliced);
        Size(bg.rectTransform, w, h, pos);
        Button b = bg.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        b.transition = Selectable.Transition.SpriteSwap;
        b.spriteState = new SpriteState
        {
            highlightedSprite = S("pauza_dugme_selected"),
            pressedSprite = S("pauza_dugme_pressed"),
            selectedSprite = S("pauza_dugme_selected"),
            disabledSprite = S("pauza_dugme_disabled"),
        };
        b.navigation = new Navigation { mode = Navigation.Mode.Vertical };
        // bez SelectOnHover: Enter na CONTINUE?/kraju igre radi GameManager, pa izabrano dugme ne sme da okine i ono

        label = Text("Label", bg.transform, text, 9f, Light);
        Stretch(label.rectTransform);
        return b;
    }

    public static TMP_Text Text(string name, Transform parent, string text, float size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (PixelFont.Asset != null) t.font = PixelFont.Asset;   // pixel font (pre ivice, jer ivica pravi kopiju materijala)
        t.text = text;
        t.fontSize = size;
        t.enableAutoSizing = true;                    // pixel font je sirok: smanji se ako ne staje
        t.fontSizeMax = size;
        t.fontSizeMin = Mathf.Max(3f, size * 0.5f);
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.outlineWidth = 0.25f;                       // tamna ivica da se cita preko kamena i drveta
        t.outlineColor = new Color32(0x14, 0x0E, 0x10, 255);
        return t;
    }

    public static Image Img(string name, Transform parent, Sprite sprite, Image.Type type)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.type = type;
        img.pixelsPerUnitMultiplier = 1f;
        return img;
    }

    public static void Size(RectTransform rt, float w, float h, Vector2 pos)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = pos;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
