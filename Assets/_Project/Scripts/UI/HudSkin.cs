using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Izgled HUD-a: trake zdravlja i gladi od pixel-art sprite-ova (srce i batak kao ikonice),
/// gore desno ispod ikonice pauze i gemova. Skor i rekord su sakriveni.
/// Sprite-ovi: Assets/_Project/Resources/UI/HUD (izvezeni iz hud.ase).
///
/// NISTA NE TREBA PODESAVATI U SCENI: skripta sama napravi sebe u svakoj sceni sa GameManager-om
/// i nadje delove HUD-a po imenu (ZdravljeBar, GladBar, ...).
/// Velicine su u pikselima HUD Canvas-a (1280x720); jedan piksel crteza = 'pixel' piksela HUD-a.
/// </summary>
public class HudSkin : MonoBehaviour
{
    const string SpritePath = "UI/HUD/";

    [SerializeField] float pixel = 4f;          // uvecanje crteza (ceo broj = ostre ivice)
    [SerializeField] float rightMargin = 24f;
    [SerializeField] float gemsY = -32f;        // centar reda gemova (iznad zdravlja)
    [SerializeField] float healthY = -78f;      // centar reda zdravlja (od vrha ekrana)
    [SerializeField] float hungerY = -124f;     // centar reda gladi
    [SerializeField] float levelY = -150f;      // vrh natpisa NIVO
    [SerializeField] float iconGap = 2f;        // razmak ikonica - traka (u pikselima crteza)

    static readonly string[] Hidden = { "SkorLabel", "SkorText", "RekordLabel", "RekordText", "GorilaLabel", "ZdravljeLabel", "GladLabel" };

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
        if (Object.FindAnyObjectByType<HudSkin>() != null) return;
        new GameObject("HudSkin").AddComponent<HudSkin>();
    }

    void Start()
    {
        foreach (string n in Hidden)
        {
            Transform t = Find(n);
            if (t != null) t.gameObject.SetActive(false);
        }

        SkinBar("ZdravljeBar", "hud_health", healthY, new Vector2(11f, 10f));
        SkinBar("GladBar", "hud_hunger", hungerY, new Vector2(11f, 11f));
        SkinBossBar();
        BuildGemsRow();

        Transform lvl = Find("NivoText");
        if (lvl != null)
        {
            RectTransform rt = (RectTransform)lvl;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(260f, 26f);
            rt.anchoredPosition = new Vector2(-rightMargin, levelY);
            TMP_Text t = lvl.GetComponent<TMP_Text>();
            if (t != null) t.alignment = TextAlignmentOptions.TopRight;
        }

        HUDBinder hud = Object.FindAnyObjectByType<HUDBinder>();
        if (hud != null) hud.RefreshBaseColors();
    }

    void SkinBar(string barName, string prefix, float y, Vector2 iconPixels)
    {
        Transform bar = Find(barName);
        if (bar == null) { Debug.LogWarning("HudSkin: nema " + barName); return; }

        Sprite frame = S(prefix + "_okvir");   // 40 x 7
        Sprite fill = S(prefix + "_fill");     // 36 x 5, u okviru od (2, 1)
        Sprite icon = S(prefix + "_ikona");

        RectTransform rt = (RectTransform)bar;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.sizeDelta = new Vector2(40f * pixel, 7f * pixel);
        rt.anchoredPosition = new Vector2(-rightMargin, y);

        Transform okvir = bar.Find("Okvir");
        if (okvir != null)
        {
            Image img = okvir.GetComponent<Image>();
            RectTransform o = (RectTransform)okvir;
            o.anchorMin = Vector2.zero; o.anchorMax = Vector2.one;
            o.offsetMin = o.offsetMax = Vector2.zero;
            if (img != null) { img.sprite = frame; img.type = Image.Type.Simple; img.color = Color.white; }
        }
        Transform pozadina = bar.Find("Pozadina");
        if (pozadina != null) pozadina.gameObject.SetActive(false);   // unutrasnjost okvira je vec pozadina

        Transform punjenje = bar.Find("Punjenje");
        if (punjenje != null)
        {
            Image img = punjenje.GetComponent<Image>();
            RectTransform f = (RectTransform)punjenje;
            f.anchorMin = new Vector2(2f / 40f, 1f / 7f);
            f.anchorMax = new Vector2(38f / 40f, 6f / 7f);
            f.offsetMin = f.offsetMax = Vector2.zero;
            f.SetAsLastSibling();
            if (img != null)
            {
                float amount = img.fillAmount;
                img.sprite = fill;
                img.color = Color.white;
                img.type = Image.Type.Filled;
                img.fillMethod = Image.FillMethod.Horizontal;
                img.fillOrigin = (int)Image.OriginHorizontal.Left;
                img.fillAmount = amount;
            }
        }

        // ikonica levo od trake
        string iconName = barName + "Ikona";
        Transform existing = bar.parent.Find(iconName);
        GameObject go = existing != null ? existing.gameObject : new GameObject(iconName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(bar.parent, false);
        Image ic = go.GetComponent<Image>();
        ic.sprite = icon;
        ic.raycastTarget = false;
        RectTransform ir = (RectTransform)go.transform;
        ir.anchorMin = ir.anchorMax = new Vector2(1f, 1f);
        ir.pivot = new Vector2(1f, 0.5f);
        ir.sizeDelta = iconPixels * pixel;
        ir.anchoredPosition = new Vector2(-rightMargin - 40f * pixel - iconGap * pixel, y);
    }

    // ---------------- red sa gemovima: ikonica u koloni ikonica, broj u koloni traka ----------------

    TMP_Text gemsText;

    void OnEnable() { GameEvents.GemsChanged += OnGems; }
    void OnDisable() { GameEvents.GemsChanged -= OnGems; }

    void OnGems(int gems) { if (gemsText != null) gemsText.text = gems.ToString(); }

    void BuildGemsRow()
    {
        Transform bar = Find("ZdravljeBar");
        if (bar == null) return;
        Transform parent = bar.parent;
        float iconRight = -rightMargin - 40f * pixel - iconGap * pixel;

        Transform existing = parent.Find("GemoviIkona");
        GameObject go = existing != null ? existing.gameObject : new GameObject("GemoviIkona", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image ic = go.GetComponent<Image>();
        ic.sprite = S("hud_gem");
        ic.raycastTarget = false;
        RectTransform ir = (RectTransform)go.transform;
        ir.anchorMin = ir.anchorMax = new Vector2(1f, 1f);
        ir.pivot = new Vector2(1f, 0.5f);
        ir.sizeDelta = new Vector2(13f, 11f) * pixel;          // isto uvecanje kao srce i batak
        ir.anchoredPosition = new Vector2(iconRight, gemsY);

        Transform tex = parent.Find("GemoviBroj");
        GameObject tg = tex != null ? tex.gameObject : new GameObject("GemoviBroj", typeof(RectTransform), typeof(TextMeshProUGUI));
        tg.transform.SetParent(parent, false);
        gemsText = tg.GetComponent<TMP_Text>();
        if (PixelFont.Asset != null) gemsText.font = PixelFont.Asset;
        gemsText.fontSize = 6f * pixel;
        gemsText.enableAutoSizing = false;
        gemsText.color = new Color(0.95f, 0.9f, 0.78f);
        gemsText.alignment = TextAlignmentOptions.MidlineLeft;
        gemsText.raycastTarget = false;
        RectTransform tr = gemsText.rectTransform;
        tr.anchorMin = tr.anchorMax = new Vector2(1f, 1f);
        tr.pivot = new Vector2(0f, 0.5f);                       // broj pocinje tamo gde pocinju trake
        tr.sizeDelta = new Vector2(40f * pixel, 11f * pixel);
        tr.anchoredPosition = new Vector2(-rightMargin - 40f * pixel, gemsY);
        OnGems(PaymentService.HasInstance ? PaymentService.I.Gems : 0);
    }

    // traka gorile: isti stil (okvir + punjenje), zelena kao mahovina; velicina 150 x 14 ostaje,
    // poziciju iznad glave gorile drzi BossBarFollow
    void SkinBossBar()
    {
        Transform bar = Find("GorilaBar");
        if (bar == null) return;
        ((RectTransform)bar).sizeDelta = new Vector2(150f, 14f);   // crtez 75 x 7, svaki piksel = 2

        Transform okvir = bar.Find("Okvir");
        if (okvir != null)
        {
            RectTransform o = (RectTransform)okvir;
            o.anchorMin = Vector2.zero; o.anchorMax = Vector2.one;
            o.offsetMin = o.offsetMax = Vector2.zero;
            Image img = okvir.GetComponent<Image>();
            if (img != null) { img.sprite = S("hud_boss_okvir"); img.type = Image.Type.Simple; img.color = Color.white; }
        }
        Transform pozadina = bar.Find("Pozadina");
        if (pozadina != null) pozadina.gameObject.SetActive(false);

        Transform punjenje = bar.Find("Punjenje");
        if (punjenje != null)
        {
            RectTransform f = (RectTransform)punjenje;
            f.anchorMin = new Vector2(2f / 75f, 1f / 7f);
            f.anchorMax = new Vector2(73f / 75f, 6f / 7f);
            f.offsetMin = f.offsetMax = Vector2.zero;
            f.SetAsLastSibling();
            Image img = punjenje.GetComponent<Image>();
            if (img != null)
            {
                float amount = img.fillAmount;
                img.sprite = S("hud_boss_fill");
                img.color = Color.white;
                img.type = Image.Type.Filled;
                img.fillMethod = Image.FillMethod.Horizontal;
                img.fillOrigin = (int)Image.OriginHorizontal.Left;
                img.fillAmount = amount;
            }
        }
    }

    static Transform Find(string name)
    {
        foreach (RectTransform rt in WorldUtil.FindAll<RectTransform>(true))
            if (rt.name == name) return rt;
        return null;
    }

    static Sprite S(string name)
    {
        Sprite s = Resources.Load<Sprite>(SpritePath + name);
        if (s == null) Debug.LogWarning("HudSkin: nema sprite-a Resources/" + SpritePath + name);
        return s;
    }
}
