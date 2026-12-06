using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Ekrani POBEDA i KRAJ IGRE u istom stilu kao pauza: zatamnjenje, kameni panel sa mahovinom,
/// drvena tabla sa naslovom, drvena dugmad i pecurka kao kursor.
///   POBEDA:     Sledeci nivo (Enter) / Glavni meni
///   KRAJ IGRE:  Pokusaj ponovo (Enter) / Glavni meni
/// Stari paneli iz scene (WinPanel, GameOverPanel) se sakrivaju.
///
/// NISTA NE TREBA PODESAVATI U SCENI: skripta sama napravi sebe u svakoj sceni sa GameManager-om.
/// Tekstovi su bez kvacica jer ih podrazumevani TMP font nema.
/// </summary>
public class EndScreens : MonoBehaviour
{
    static readonly string[] OldPanels = { "WinPanel", "GameOverPanel" };

    GameObject winRoot, loseRoot;
    TMP_Text winInfo, winScore, loseScore, loseHigh;
    Button nextButton, winMenuButton, retryButton, loseMenuButton;
    RectTransform selector;
    GameObject[] oldPanels;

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
        if (Object.FindAnyObjectByType<EndScreens>() != null) return;
        new GameObject("EndScreens").AddComponent<EndScreens>();
    }

    void Awake()
    {
        UiKit.MakeCanvas(gameObject, 55);
        Build();

        nextButton.onClick.AddListener(() => Gm(g => g.NextLevel()));
        retryButton.onClick.AddListener(() => Gm(g => g.Restart()));
        winMenuButton.onClick.AddListener(() => Gm(g => g.BackToTitle()));
        loseMenuButton.onClick.AddListener(() => Gm(g => g.BackToTitle()));

        winRoot.SetActive(false);
        loseRoot.SetActive(false);
        selector.gameObject.SetActive(false);
    }

    void Start()
    {
        oldPanels = new GameObject[OldPanels.Length];
        foreach (RectTransform rt in WorldUtil.FindAll<RectTransform>(true))
            for (int i = 0; i < OldPanels.Length; i++)
                if (rt.name == OldPanels[i]) oldPanels[i] = rt.gameObject;
    }

    void OnEnable() { GameEvents.GameStateChanged += OnState; }
    void OnDisable() { GameEvents.GameStateChanged -= OnState; }

    void OnState(GameState s)
    {
        GameManager gm = GameManager.Instance;
        bool win = s == GameState.Win, lose = s == GameState.GameOver;
        winRoot.SetActive(win);
        loseRoot.SetActive(lose);
        if (gm == null) return;

        if (win)
        {
            winInfo.text = "LEVEL " + GameManager.Level + " CLEARED";
            winScore.text = "SCORE " + gm.Score;
        }
        else if (lose)
        {
            loseScore.text = "SCORE " + gm.Score;
            loseHigh.text = "BEST " + gm.HighScore;
        }
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    void LateUpdate()
    {
        // stari paneli iz scene ostaju sakriveni (MenuBinder ih pali)
        if (oldPanels != null)
            foreach (GameObject p in oldPanels) if (p != null && p.activeSelf) p.SetActive(false);

        // nijedno dugme nije izabrano (Enter radi GameManager)
        if ((winRoot.activeSelf || loseRoot.activeSelf) && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            EventSystem.current.SetSelectedGameObject(null);

        // pecurka: uz dugme preko kog je mis, inace uz glavno dugme (Enter)
        Button target = null;
        if (winRoot.activeSelf) target = Pick(nextButton, winMenuButton);
        else if (loseRoot.activeSelf) target = Pick(retryButton, loseMenuButton);
        selector.gameObject.SetActive(target != null);
        if (target == null) return;

        Vector3[] c = new Vector3[4];
        ((RectTransform)target.transform).GetWorldCorners(c);
        Vector3 leftMiddle = (c[0] + c[1]) * 0.5f;
        float scale = selector.lossyScale.x;
        float bob = Mathf.Round(Mathf.Sin(Time.unscaledTime * 4f)) * scale;
        selector.position = leftMiddle + new Vector3(-3f * scale + bob, 0f, 0f);
    }

    static Button Pick(Button main, Button other)
    {
        Vector2 mouse = MousePosition();
        return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)other.transform, mouse, null) ? other : main;
    }

    static Vector2 MousePosition()
    {
#if ENABLE_INPUT_SYSTEM
        return UnityEngine.InputSystem.Mouse.current != null ? UnityEngine.InputSystem.Mouse.current.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }

    // ---------------- UI ----------------

    void Build()
    {
        winRoot = MakeScreen("Pobeda", "YOU WIN!", UiKit.Gold, out winInfo, out winScore,
                         "NEXT LEVEL", out nextButton, out winMenuButton, "ENTER = NEXT LEVEL");
        loseRoot = MakeScreen("KrajIgre", "GAME OVER", new Color32(0xE0, 0x6A, 0x5A, 255), out loseScore, out loseHigh,
                          "TRY AGAIN", out retryButton, out loseMenuButton, "ENTER = TRY AGAIN");

        Image sel = UiKit.Img("Selector", transform, UiKit.S("pauza_kursor_pecurka"), Image.Type.Simple);
        sel.SetNativeSize();
        sel.raycastTarget = false;
        sel.rectTransform.pivot = new Vector2(1f, 0.5f);
        selector = sel.rectTransform;
        selector.SetAsLastSibling();
    }

    GameObject MakeScreen(string name, string title, Color titleColor, out TMP_Text line1, out TMP_Text line2,
                      string mainLabel, out Button main, out Button menu, string hint)
    {
        GameObject root = UiKit.Root(name, transform);
        UiKit.Overlay(root.transform);

        Image panel = UiKit.Panel("Panel", root.transform, 190f, 150f, new Vector2(0f, 0f));

        // drvena tabla sa naslovom (kao "PAUZA")
        Image sign = UiKit.Img("Sign", panel.transform, UiKit.S("pauza_dugme_normal"), Image.Type.Sliced);
        UiKit.Size(sign.rectTransform, 124f, 28f, new Vector2(0f, 75f));
        TMP_Text t = UiKit.Text("Title", sign.transform, title, 16f, titleColor);
        UiKit.Stretch(t.rectTransform);

        line1 = UiKit.Text("Info1", panel.transform, "", 10f, UiKit.Light);
        UiKit.Size(line1.rectTransform, 180f, 14f, new Vector2(0f, 44f));
        line2 = UiKit.Text("Info2", panel.transform, "", 10f, UiKit.Gold);
        UiKit.Size(line2.rectTransform, 180f, 14f, new Vector2(0f, 28f));

        main = UiKit.Button("BtnGlavno", panel.transform, 140f, 22f, new Vector2(0f, -4f), mainLabel, out _);
        menu = UiKit.Button("BtnMeni", panel.transform, 140f, 22f, new Vector2(0f, -32f), "MAIN MENU", out _);
        // tastatura: Enter radi glavno dugme (GameManager), pa dugmad nikad nisu "izabrana"
        // (inace bi Enter okinuo i izabrano dugme i GameManager = dupla akcija). Mis samo klikce.
        foreach (Button b in new[] { main, menu })
        {
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            SelectOnHover h0 = b.GetComponent<SelectOnHover>();
            if (h0 != null) Destroy(h0);
        }

        TMP_Text h = UiKit.Text("Hint", root.transform, hint, 8f, UiKit.Light);
        UiKit.Size(h.rectTransform, 300f, 12f, new Vector2(0f, -88f));
        return root;
    }

    static void Gm(System.Action<GameManager> a)
    {
        if (GameManager.Instance != null) a(GameManager.Instance);
    }
}
