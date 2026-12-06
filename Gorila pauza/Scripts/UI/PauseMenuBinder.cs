using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Pause ekran. Esc / P (ili dugme pauze u HUD-u) pauzira igru; GameManager zaustavlja vreme.
/// Strelice biraju dugme, Enter potvrdjuje, mis radi isto (hover = izbor).
/// Pecurka-kursor stoji levo od izabranog dugmeta i blago se njise.
///
/// Stavi na objekat koji je UVEK aktivan (npr. Canvas); "Pause Root" se pali i gasi sam.
/// Sve reference su opcione.
/// </summary>
public class PauseMenuBinder : MonoBehaviour
{
    /// <summary>Kad postoji aktivan PauseMenuBinder, on obradjuje Esc u pauzi (GameManager ga pusta).</summary>
    public static bool HandlesInput { get; private set; }

    [Header("Paneli")]
    [SerializeField] GameObject pauseRoot;         // ceo pause ekran (zatamnjenje + panel)
    [SerializeField] GameObject controlsPanel;     // "Kontrole" (slika kontrole_spisak)

    [Header("Dugmici")]
    [SerializeField] Button resumeButton;
    [SerializeField] Button restartButton;
    [SerializeField] Button controlsButton;
    [SerializeField] Button soundButton;
    [SerializeField] Button quitButton;
    [SerializeField] Button controlsBackButton;    // dugme "Nazad" na panelu Kontrole (opciono)
    [SerializeField] Button hudPauseButton;        // ikonica pauze u HUD-u (opciono)

    [Header("Zvuk: natpis na dugmetu (slika ILI tekst)")]
    [SerializeField] Image soundLabelImage;
    [SerializeField] Sprite soundOnSprite;          // natpis_zvuk_da
    [SerializeField] Sprite soundOffSprite;         // natpis_zvuk_ne
    [SerializeField] TMP_Text soundLabelText;

    [Header("Kursor (pecurka)")]
    [SerializeField] RectTransform selector;        // pivot (1, 0.5) = desna ivica uz dugme
    [SerializeField] float selectorGap = 3f;        // razmak od dugmeta (u UI pikselima)
    [SerializeField] float bobPixels = 1f;
    [SerializeField] float bobSpeed = 4f;

    [Header("Info (opciono)")]
    [SerializeField] TMP_Text infoText;             // "NIVO 1   GEMOVI 250"

    const string SoundKey = "sound_on";
    bool soundOn = true;
    GameObject lastSelected;
    int openedFrame = -1;

    void Awake()
    {
        if (resumeButton != null) resumeButton.onClick.AddListener(() => Gm(g => g.Resume()));
        if (restartButton != null) restartButton.onClick.AddListener(() => Gm(g => g.RestartLevel()));
        if (quitButton != null) quitButton.onClick.AddListener(() => Gm(g => g.BackToTitle()));
        if (controlsButton != null) controlsButton.onClick.AddListener(() => ShowControls(true));
        if (controlsBackButton != null) controlsBackButton.onClick.AddListener(() => ShowControls(false));
        if (soundButton != null) soundButton.onClick.AddListener(ToggleSound);
        if (hudPauseButton != null) hudPauseButton.onClick.AddListener(() => Gm(g => g.Pause()));

        foreach (Button b in new[] { resumeButton, restartButton, controlsButton, soundButton, quitButton, controlsBackButton })
            if (b != null && b.GetComponent<SelectOnHover>() == null) b.gameObject.AddComponent<SelectOnHover>();

        soundOn = PlayerPrefs.GetInt(SoundKey, 1) == 1;
        ApplySound();
        if (pauseRoot != null) pauseRoot.SetActive(false);
        if (controlsPanel != null) controlsPanel.SetActive(false);
        if (selector != null) selector.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        HandlesInput = true;
        GameEvents.GameStateChanged += OnState;
        GameEvents.GemsChanged += OnGems;
    }

    void OnDisable()
    {
        HandlesInput = false;
        GameEvents.GameStateChanged -= OnState;
        GameEvents.GemsChanged -= OnGems;
    }

    void OnState(GameState s)
    {
        bool paused = s == GameState.Paused;
        if (pauseRoot != null) pauseRoot.SetActive(paused);
        if (hudPauseButton != null) hudPauseButton.interactable = s == GameState.Playing;
        if (!paused)
        {
            ShowControls(false);
            if (selector != null) selector.gameObject.SetActive(false);
            return;
        }
        openedFrame = Time.frameCount;
        RefreshInfo();
        Select(resumeButton);
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Paused || Time.frameCount == openedFrame) return;

        if (InputReader.PausePressed)
        {
            if (controlsPanel != null && controlsPanel.activeSelf) ShowControls(false);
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
        if (selector == null) return;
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
        if (on) Select(controlsBackButton != null ? controlsBackButton : null);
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
        if (soundLabelImage != null)
        {
            Sprite s = soundOn ? soundOnSprite : soundOffSprite;
            if (s != null) { soundLabelImage.sprite = s; soundLabelImage.SetNativeSize(); }
        }
        if (soundLabelText != null) soundLabelText.text = soundOn ? "ZVUK: DA" : "ZVUK: NE";
    }

    void OnGems(int g) { RefreshInfo(); }

    void RefreshInfo()
    {
        if (infoText == null) return;
        int gems = PaymentService.HasInstance ? PaymentService.I.Gems : 0;
        infoText.text = "NIVO " + GameManager.Level + "   GEMOVI " + gems;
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
}
