using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Pause ekran. Esc / P (ili ikonica pauze gore desno) pauzira igru; GameManager zaustavlja vreme.
/// Strelice biraju dugme, Enter potvrdjuje, mis radi isto (hover = izbor).
/// Pecurka-kursor stoji levo od izabranog dugmeta i blago se njise.
///
/// NISTA NE TREBA PODESAVATI U SCENI: skripta sama napravi sebe i ceo UI pri ucitavanju scene,
/// od sprite-ova iz Assets/_Project/Resources/UI/Pause (kameni panel, drvena dugmad, natpisi).
/// Velicine su u UI pikselima za 512x288 (kao u README - Pauza.txt).
/// </summary>
public class PauseMenuBinder : MonoBehaviour
{
    /// <summary>Kad postoji aktivan PauseMenuBinder, on obradjuje Esc u pauzi (GameManager ga pusta).</summary>
    public static bool HandlesInput { get; private set; }

    const string SpritePath = "UI/Pause/";
    const string SoundKey = "sound_on";

    [Header("Kursor (pecurka)")]
    [SerializeField] float selectorGap = 3f;   // razmak od dugmeta (u UI pikselima)
    [SerializeField] float bobPixels = 1f;
    [SerializeField] float bobSpeed = 4f;

    GameObject pauseRoot, controlsPanel;
    Button resumeButton, restartButton, controlsButton, soundButton, quitButton, controlsBackButton, hudPauseButton;
    Image soundLabelImage;
    Sprite soundOnSprite, soundOffSprite;
    RectTransform selector;
    TMP_Text infoText;

    bool soundOn = true;
    GameObject lastSelected;
    int openedFrame = -1;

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
        if (Object.FindAnyObjectByType<PauseMenuBinder>() != null) return;
        new GameObject("PauseMenu").AddComponent<PauseMenuBinder>();
    }

    // ---------------- zivot ----------------

    void Awake()
    {
        BuildUI();

        resumeButton.onClick.AddListener(() => Gm(g => g.Resume()));
        restartButton.onClick.AddListener(() => Gm(g => g.RestartLevel()));
        quitButton.onClick.AddListener(() => Gm(g => g.BackToTitle()));
        controlsButton.onClick.AddListener(() => ShowControls(true));
        controlsBackButton.onClick.AddListener(() => ShowControls(false));
        soundButton.onClick.AddListener(ToggleSound);
        hudPauseButton.onClick.AddListener(() => Gm(g => g.Pause()));

        foreach (Button b in new[] { resumeButton, restartButton, controlsButton, soundButton, quitButton, controlsBackButton })
            if (b.GetComponent<SelectOnHover>() == null) b.gameObject.AddComponent<SelectOnHover>();

        soundOn = PlayerPrefs.GetInt(SoundKey, 1) == 1;
        ApplySound();
        pauseRoot.SetActive(false);
        controlsPanel.SetActive(false);
        selector.gameObject.SetActive(false);
    }

    void Start()
    {
        // stanje na pocetku (GameManager je mozda vec postavio Title/Playing)
        GameState s = GameManager.Instance != null ? GameManager.Instance.State : GameState.Title;
        hudPauseButton.gameObject.SetActive(s == GameState.Playing || s == GameState.Paused);
    }

    void OnEnable()
    {
        HandlesInput = true;
        GameEvents.GameStateChanged += OnState;
    }

    void OnDisable()
    {
        HandlesInput = false;
        GameEvents.GameStateChanged -= OnState;
    }

    void OnState(GameState s)
    {
        bool paused = s == GameState.Paused;
        pauseRoot.SetActive(paused);
        hudPauseButton.gameObject.SetActive(s == GameState.Playing || paused);
        hudPauseButton.interactable = s == GameState.Playing;
        if (!paused)
        {
            ShowControls(false);
            selector.gameObject.SetActive(false);
            return;
        }
        openedFrame = Time.frameCount;
        RefreshInfo();
        Select(resumeButton);
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        // ikonica pauze se ne moze kliknuti dok svira uvodna spica
        if (gm.State == GameState.Playing) hudPauseButton.interactable = !GameManager.IntroHold;

        if (gm.State != GameState.Paused || Time.frameCount == openedFrame) return;

        if (InputReader.PausePressed)
        {
            if (controlsPanel.activeSelf) ShowControls(false);
            else gm.Resume();
            return;
        }

        // ako je izbor izgubljen (klik pored dugmeta), vrati ga
        EventSystem es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject == null && lastSelected != null && lastSelected.activeInHierarchy)
            es.SetSelectedGameObject(lastSelected);
    }

    void LateUpdate()
    {
        EventSystem es = EventSystem.current;
        GameObject sel = es != null ? es.currentSelectedGameObject : null;
        bool show = GameManager.Instance != null && GameManager.Instance.State == GameState.Paused && sel != null && IsOurButton(sel);
        selector.gameObject.SetActive(show);
        if (!show) return;

        lastSelected = sel;
        RectTransform target = sel.transform as RectTransform;
        if (target == null) return;
        Vector3[] c = new Vector3[4];
        target.GetWorldCorners(c);                    // 0 = dole levo, 1 = gore levo
        Vector3 leftMiddle = (c[0] + c[1]) * 0.5f;
        float scale = selector.lossyScale.x;
        float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * bobSpeed) * bobPixels) * scale;
        selector.position = leftMiddle + new Vector3(-selectorGap * scale + bob, 0f, 0f);
    }

    bool IsOurButton(GameObject go)
    {
        return Is(resumeButton, go) || Is(restartButton, go) || Is(controlsButton, go) ||
               Is(soundButton, go) || Is(quitButton, go) || Is(controlsBackButton, go);
    }

    static bool Is(Button b, GameObject go) { return b != null && b.gameObject == go; }

    void ShowControls(bool on)
    {
        if (controlsPanel == null) return;
        controlsPanel.SetActive(on);
        if (on) Select(controlsBackButton);
        else if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused) Select(controlsButton);
    }

    void ToggleSound()
    {
        soundOn = !soundOn;
        PlayerPrefs.SetInt(SoundKey, soundOn ? 1 : 0);
        PlayerPrefs.Save();
        ApplySound();
    }

    void ApplySound()
    {
        AudioListener.volume = soundOn ? 1f : 0f;
        Sprite s = soundOn ? soundOnSprite : soundOffSprite;
        if (soundLabelImage != null && s != null) { soundLabelImage.sprite = s; soundLabelImage.SetNativeSize(); }
    }

    void RefreshInfo()
    {
        if (infoText == null) return;
        int score = GameManager.Instance != null ? GameManager.Instance.Score : 0;
        infoText.text = "LEVEL " + GameManager.Level + "   SCORE " + score;
    }

    void Select(Button b)
    {
        EventSystem es = EventSystem.current;
        if (es == null) return;
        es.SetSelectedGameObject(null);               // reset, da se highlight sigurno osvezi
        if (b != null) es.SetSelectedGameObject(b.gameObject);
    }

    static void Gm(System.Action<GameManager> a)
    {
        if (GameManager.Instance != null) a(GameManager.Instance);
    }

    // ---------------- pravljenje UI-ja ----------------

    void BuildUI()
    {
        EnsureEventSystem();

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;                      // iznad HUD-a i menija
        canvas.pixelPerfect = true;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(512f, 288f);
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 32f;           // bitno, inace su ivice pogresne velicine
        canvas.referencePixelsPerUnit = 32f;           // CanvasScaler ovo postavi tek u sledecem frejmu, a SetNativeSize ga koristi odmah
        gameObject.AddComponent<GraphicRaycaster>();

        Sprite btnNormal = S("pauza_dugme_normal");
        Sprite panelSprite = S("pauza_panel");
        soundOnSprite = S("natpis_zvuk_da");
        soundOffSprite = S("natpis_zvuk_ne");

        // ikonica pauze gore desno (HUD)
        Image icon = Img("PauseIcon", transform, S("pauza_ikonica"), Image.Type.Simple);
        icon.SetNativeSize();
        Place(icon.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-6f, -6f)); // gore desno, iznad traka zdravlja i gladi
        hudPauseButton = icon.gameObject.AddComponent<Button>();
        hudPauseButton.targetGraphic = icon;
        hudPauseButton.navigation = new Navigation { mode = Navigation.Mode.None };

        // ceo pause ekran
        pauseRoot = new GameObject("PauseRoot", typeof(RectTransform));
        pauseRoot.transform.SetParent(transform, false);
        Stretch((RectTransform)pauseRoot.transform);

        Image overlay = Img("Overlay", pauseRoot.transform, null, Image.Type.Simple);
        overlay.color = new Color32(0x0A, 0x08, 0x0E, 165);
        overlay.raycastTarget = true;                  // klik pored panela ne prolazi do igre
        Stretch(overlay.rectTransform);

        Image panel = Img("Panel", pauseRoot.transform, panelSprite, Image.Type.Tiled);
        Size(panel.rectTransform, 176f, 186f, new Vector2(0f, 5f));

        Image sign = Img("Sign", panel.transform, btnNormal, Image.Type.Sliced);
        Size(sign.rectTransform, 104f, 26f, new Vector2(0f, 96f));
        Label("Title", sign.transform, S("pauza_naslov"), new Vector2(0f, 1f));

        infoText = new GameObject("Info", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        infoText.transform.SetParent(panel.transform, false);
        Size(infoText.rectTransform, 160f, 14f, new Vector2(0f, 67f));
        if (PixelFont.Asset != null) infoText.font = PixelFont.Asset;
        infoText.fontSize = 8f;
        infoText.enableAutoSizing = true;
        infoText.fontSizeMax = 8f;
        infoText.fontSizeMin = 4f;
        infoText.alignment = TextAlignmentOptions.Center;
        infoText.color = new Color32(0xF2, 0xE6, 0xC8, 255);
        infoText.raycastTarget = false;

        resumeButton   = MakeButton("BtnNastavi",  panel.transform, 45f,  "natpis_nastavi", out _);
        restartButton  = MakeButton("BtnRestart",  panel.transform, 19f,  "natpis_restart", out _);
        controlsButton = MakeButton("BtnKontrole", panel.transform, -7f,  "natpis_kontrole", out _);
        soundButton    = MakeButton("BtnZvuk",     panel.transform, -33f, "natpis_zvuk_da", out soundLabelImage);
        quitButton     = MakeButton("BtnIzadji",   panel.transform, -59f, "natpis_izadji", out _);

        Image sel = Img("Selector", pauseRoot.transform, S("pauza_kursor_pecurka"), Image.Type.Simple);
        sel.SetNativeSize();
        sel.raycastTarget = false;
        sel.rectTransform.pivot = new Vector2(1f, 0.5f);
        selector = sel.rectTransform;

        Label("Hint", pauseRoot.transform, S("natpis_uputstvo"), new Vector2(0f, -102f));

        // panel Kontrole
        Image cp = Img("ControlsPanel", pauseRoot.transform, panelSprite, Image.Type.Tiled);
        Size(cp.rectTransform, 176f, 150f, new Vector2(0f, 5f));
        controlsPanel = cp.gameObject;
        Image csign = Img("Sign", cp.transform, btnNormal, Image.Type.Sliced);
        Size(csign.rectTransform, 140f, 26f, new Vector2(0f, 78f));   // sire, za "CONTROLS"
        Label("Title", csign.transform, S("kontrole_naslov"), Vector2.zero);
        Label("List", cp.transform, S("kontrole_spisak"), new Vector2(0f, 8f));
        controlsBackButton = MakeButton("BtnNazad", cp.transform, -52f, "natpis_nazad", out _);

        selector.SetAsLastSibling();                   // pecurka iznad svega
    }

    Button MakeButton(string name, Transform parent, float y, string labelSprite, out Image label)
    {
        Image bg = Img(name, parent, S("pauza_dugme_normal"), Image.Type.Sliced);
        Size(bg.rectTransform, 132f, 20f, new Vector2(0f, y));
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
        label = Label("Label", bg.transform, S(labelSprite), Vector2.zero);
        return b;
    }

    Image Label(string name, Transform parent, Sprite sprite, Vector2 pos)
    {
        Image img = Img(name, parent, sprite, Image.Type.Simple);
        img.SetNativeSize();
        img.raycastTarget = false;                     // mis gadja dugme, ne natpis
        img.rectTransform.anchoredPosition = pos;
        return img;
    }

    static Image Img(string name, Transform parent, Sprite sprite, Image.Type type)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.type = type;
        img.pixelsPerUnitMultiplier = 1f;
        return img;
    }

    static void Size(RectTransform rt, float w, float h, Vector2 pos)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = pos;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static Sprite S(string name)
    {
        Sprite s = Resources.Load<Sprite>(SpritePath + name);
        if (s == null) Debug.LogWarning("PauseMenuBinder: nema sprite-a Resources/" + SpritePath + name);
        return s;
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null || Object.FindAnyObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }
}
