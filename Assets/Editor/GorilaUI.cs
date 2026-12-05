using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;
using Object = UnityEngine.Object;

/// <summary>
/// Meni: Gorila / Napravi UI. Gradi ceo UI (Title sa video petljom, HUD, Win i GameOver paneli)
/// i povezuje ga sa HUDBinder i MenuBinder. Moze da se pokrene vise puta (stari UI se zameni).
/// </summary>
public static class GorilaUI
{
    const string VideoPath = "Assets/Video/TitleLoop.mp4";
    const string StillPath = "Assets/Sprites/UI/TitleStill.png";
    const string WhitePath = "Assets/Sprites/UI/White.png";
    const string RTPath = "Assets/Video/TitleRT.renderTexture";
    const string FontPath = "Assets/Fonts/GorilaFont.asset";
    const string PopupPrefabPath = "Assets/Prefabs/DamagePopup.prefab";

    static readonly Color Gold = new Color32(0xFF, 0xE4, 0x5C, 255);
    static readonly Color Cream = new Color32(0xF4, 0xEB, 0xD0, 255);
    static readonly Color Dark = new Color32(0x1D, 0x37, 0x2D, 255);
    static readonly Color Red = new Color32(0xE5, 0x53, 0x4B, 255);
    static readonly Color Orange = new Color32(0xF0, 0xA0, 0x30, 255);
    static readonly Color Boss = new Color32(0xB0, 0x3A, 0x6E, 255);

    static TMP_FontAsset font;
    static Sprite white;

    [MenuItem("Gorila/Napravi UI")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Prvo zaustavi Play, pa pokreni ponovo."); return; }

        if (TMP_Settings.instance == null)
        {
            Type t = Type.GetType("TMPro.EditorUtilities.TMP_PackageResourceImporter, Unity.TextMeshPro.Editor");
            MethodInfo m = t != null ? t.GetMethod("ImportResources", BindingFlags.Public | BindingFlags.Static) : null;
            if (m != null) m.Invoke(null, new object[] { true, false, false });
            AssetDatabase.Refresh();
            Debug.LogWarning("Uvezeni TextMeshPro osnovni fajlovi. Pokreni Gorila > Napravi UI JOS JEDNOM.");
            return;
        }

        Directory.CreateDirectory("Assets/Fonts");
        Directory.CreateDirectory("Assets/Sprites/UI");
        Directory.CreateDirectory("Assets/Prefabs");

        MakeFont();
        MakeWhite();
        Texture2D still = PrepareStill();
        RenderTexture rt = MakeRT();
        AssetDatabase.ImportAsset(VideoPath);
        VideoClip clip = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoPath);
        if (clip == null) Debug.LogWarning("Nema videa na " + VideoPath);

        // stari UI napolje
        GameObject old = GameObject.Find("GorilaUI");
        if (old != null) Object.DestroyImmediate(old);

        // Canvas
        GameObject canvasGo = new GameObject("GorilaUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = canvasGo.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1280, 720);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        Transform root = canvasGo.transform;

        // ---------------- HUD ----------------
        RectTransform hud = NewRect("HUD", root); Stretch(hud);

        Label("ZdravljeLabel", hud, "ZDRAVLJE", 18, Cream, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(24, -14), new Vector2(260, 24));
        Image healthFill = Bar("ZdravljeBar", hud, new Vector2(0, 1), new Vector2(24, -42), new Vector2(260, 22), Red);
        Label("GladLabel", hud, "GLAD", 18, Cream, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(24, -76), new Vector2(260, 24));
        Image hungerFill = Bar("GladBar", hud, new Vector2(0, 1), new Vector2(24, -104), new Vector2(260, 22), Orange);
        TextMeshProUGUI levelText = Label("NivoText", hud, "NIVO 1", 22, Gold, TextAlignmentOptions.Left, new Vector2(0, 1), new Vector2(24, -140), new Vector2(260, 28));

        Label("SkorLabel", hud, "SKOR", 16, Cream, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(200, 22));
        TextMeshProUGUI scoreText = Label("SkorText", hud, "000000", 34, Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(300, 44));
        Label("RekordLabel", hud, "REKORD", 16, Cream, TextAlignmentOptions.Right, new Vector2(0.5f, 1), new Vector2(-10, -76), new Vector2(140, 22));
        TextMeshProUGUI highText = Label("RekordText", hud, "000000", 18, Cream, TextAlignmentOptions.Left, new Vector2(0.5f, 1), new Vector2(10, -76), new Vector2(160, 22));

        Label("GorilaLabel", hud, "GORILA", 18, Cream, TextAlignmentOptions.Right, new Vector2(1, 1), new Vector2(-24, -14), new Vector2(300, 24));
        Image bossFill = Bar("GorilaBar", hud, new Vector2(1, 1), new Vector2(-24, -42), new Vector2(300, 22), Boss);

        // baner efekta
        Image banner = Box("EfekatBaner", hud, new Color(0, 0, 0, 0.65f));
        Place(banner.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -118), new Vector2(560, 64));
        TextMeshProUGUI effectText = Label("EfekatText", banner.transform, "EFEKAT", 24, Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(540, 34));
        Image effectTimer = Bar("EfekatTajmer", banner.transform, new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(480, 8), Gold, true);

        // poruka na sredini
        Image toast = Box("Poruka", hud, new Color(0, 0, 0, 0.65f));
        Place(toast.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(700, 70));
        TextMeshProUGUI toastText = Label("PorukaText", toast.transform, "", 28, Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680, 60));

        // brojevi stete
        RectTransform popups = NewRect("Brojevi", hud); Stretch(popups);
        DamagePopup popupPrefab = MakePopupPrefab();

        // ---------------- WIN ----------------
        Image win = Box("WinPanel", root, new Color(0, 0, 0, 0.78f)); Stretch(win.rectTransform);
        Label("WinNaslov", win.transform, "POBEDA!", 56, Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, 190), new Vector2(800, 80));
        TextMeshProUGUI winScore = Label("WinSkor", win.transform, "Skor: 0", 30, Cream, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, 100), new Vector2(800, 44));
        TextMeshProUGUI nextText = Label("WinNivo", win.transform, "Nivo 2", 24, Cream, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(800, 36));
        Button nextBtn = MakeButton("SledeciNivoDugme", win.transform, "SLEDEĆI NIVO (Enter)", new Vector2(0, -50), new Vector2(420, 64));
        Button winMenuBtn = MakeButton("WinMeniDugme", win.transform, "GLAVNI MENI", new Vector2(0, -135), new Vector2(420, 64));
        win.gameObject.SetActive(false);

        // ---------------- GAME OVER ----------------
        Image over = Box("GameOverPanel", root, new Color(0, 0, 0, 0.78f)); Stretch(over.rectTransform);
        Label("OverNaslov", over.transform, "KRAJ IGRE", 56, Red, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, 190), new Vector2(800, 80));
        TextMeshProUGUI overScore = Label("OverSkor", over.transform, "Skor: 0", 30, Cream, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, 100), new Vector2(800, 44));
        TextMeshProUGUI overHigh = Label("OverRekord", over.transform, "Rekord: 0", 24, Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(800, 36));
        Button retryBtn = MakeButton("PonovoDugme", over.transform, "POKUŠAJ PONOVO (Enter)", new Vector2(0, -50), new Vector2(420, 64));
        Button overMenuBtn = MakeButton("OverMeniDugme", over.transform, "GLAVNI MENI", new Vector2(0, -135), new Vector2(420, 64));
        over.gameObject.SetActive(false);

        // ---------------- TITLE ----------------
        RectTransform title = NewRect("TitlePanel", root); Stretch(title);
        RawImage stillImg = NewRect("Slika", title).gameObject.AddComponent<RawImage>();
        Stretch(stillImg.rectTransform); stillImg.texture = still; stillImg.raycastTarget = false;
        RawImage videoImg = NewRect("Video", title).gameObject.AddComponent<RawImage>();
        Stretch(videoImg.rectTransform); videoImg.texture = rt; videoImg.raycastTarget = false;
        VideoPlayer vp = videoImg.gameObject.AddComponent<VideoPlayer>();
        vp.playOnAwake = false;
        vp.source = VideoSource.VideoClip;
        vp.clip = clip;
        vp.renderMode = VideoRenderMode.RenderTexture;
        vp.targetTexture = rt;
        vp.isLooping = true;
        vp.audioOutputMode = VideoAudioOutputMode.None;
        vp.skipOnDrop = true;
        vp.timeUpdateMode = VideoTimeUpdateMode.DSPTime;
        TitleVideo tv = videoImg.gameObject.AddComponent<TitleVideo>();
        SetRef(tv, "target", videoImg);

        Image clickArea = Box("KlikPovrsina", title, new Color(1, 1, 1, 0)); Stretch(clickArea.rectTransform);
        clickArea.raycastTarget = true;
        Button startBtn = clickArea.gameObject.AddComponent<Button>();
        startBtn.transition = Selectable.Transition.None;
        startBtn.targetGraphic = clickArea;

        TextMeshProUGUI enter = Label("PritisniEnter", title, "PRITISNI ENTER", 40, Gold, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -330), new Vector2(900, 56));
        enter.gameObject.AddComponent<BlinkText>();
        Label("IliKlikni", title, "ili klikni mišem", 20, Cream, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -388), new Vector2(900, 30));

        // ---------------- povezivanje ----------------
        HUDBinder hb = canvasGo.AddComponent<HUDBinder>();
        SetRef(hb, "healthFill", healthFill);
        SetRef(hb, "hungerFill", hungerFill);
        SetRef(hb, "bossFill", bossFill);
        SetRef(hb, "scoreText", scoreText);
        SetRef(hb, "highScoreText", highText);
        SetRef(hb, "levelText", levelText);
        SetRef(hb, "effectBanner", banner.gameObject);
        SetRef(hb, "effectText", effectText);
        SetRef(hb, "effectTimerFill", effectTimer);
        SetRef(hb, "toastRoot", toast.gameObject);
        SetRef(hb, "toastText", toastText);
        SetRef(hb, "damagePopupPrefab", popupPrefab);
        SetRef(hb, "popupParent", popups);

        MenuBinder mb = canvasGo.AddComponent<MenuBinder>();
        SetRef(mb, "titlePanel", title.gameObject);
        SetRef(mb, "winPanel", win.gameObject);
        SetRef(mb, "gameOverPanel", over.gameObject);
        SetRef(mb, "hudRoot", hud.gameObject);
        SetRef(mb, "winScoreText", winScore);
        SetRef(mb, "gameOverScoreText", overScore);
        SetRef(mb, "gameOverHighText", overHigh);
        SetRef(mb, "nextLevelText", nextText);
        SetRef(mb, "startButton", startBtn);
        SetRef(mb, "nextLevelButton", nextBtn);
        SetRef(mb, "retryButton", retryBtn);
        SetRef(mb, "menuButton", winMenuBtn);
        SetRef(mb, "gameOverMenuButton", overMenuBtn);

        // EventSystem
        EventSystem es = Object.FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject esGo = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            var mod = esGo.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            mod.AssignDefaultActions();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif
        }

        EditorSceneManager.MarkSceneDirty(canvasGo.scene);
        EditorSceneManager.SaveScene(canvasGo.scene);
        Debug.Log("UI napravljen i scena sacuvana. Pritisni Play.");
    }

    // ---------------- pomocne ----------------
    static void MakeFont()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font != null) return;
        Font ttf = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
        if (ttf == null) { Debug.LogWarning("Nema LiberationSans.ttf, koristim podrazumevani TMP font."); return; }
        TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(ttf);
        fa.name = "GorilaFont";
        AssetDatabase.CreateAsset(fa, FontPath);
        if (fa.material != null) { fa.material.name = "GorilaFont Material"; AssetDatabase.AddObjectToAsset(fa.material, fa); }
        if (fa.atlasTextures != null)
            foreach (Texture2D tex in fa.atlasTextures) { tex.name = "GorilaFont Atlas"; AssetDatabase.AddObjectToAsset(tex, fa); }
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        font = fa;
    }

    static void MakeWhite()
    {
        if (!File.Exists(WhitePath))
        {
            Texture2D t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            t.SetPixels(px);
            File.WriteAllBytes(WhitePath, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(WhitePath);
            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(WhitePath);
            imp.textureType = TextureImporterType.Sprite;
            imp.SaveAndReimport();
        }
        white = AssetDatabase.LoadAssetAtPath<Sprite>(WhitePath);
    }

    static Texture2D PrepareStill()
    {
        AssetDatabase.ImportAsset(StillPath);
        TextureImporter imp = AssetImporter.GetAtPath(StillPath) as TextureImporter;
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Default;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(StillPath);
    }

    static RenderTexture MakeRT()
    {
        RenderTexture rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(RTPath);
        if (rt == null)
        {
            rt = new RenderTexture(1280, 720, 0);
            rt.name = "TitleRT";
            rt.filterMode = FilterMode.Point;
            AssetDatabase.CreateAsset(rt, RTPath);
        }
        return rt;
    }

    static DamagePopup MakePopupPrefab()
    {
        GameObject go = new GameObject("DamagePopup", typeof(RectTransform));
        RectTransform rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(160, 50);
        TextMeshProUGUI t = Label("Text", go.transform, "-10", 34, Red, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160, 50));
        DamagePopup dp = go.AddComponent<DamagePopup>();
        SetRef(dp, "text", t);
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, PopupPrefabPath);
        Object.DestroyImmediate(go);
        return saved.GetComponent<DamagePopup>();
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        r.anchorMin = anchor; r.anchorMax = anchor; r.pivot = anchor;
        r.anchoredPosition = pos; r.sizeDelta = size;
    }

    static Image Box(string name, Transform parent, Color c)
    {
        Image i = NewRect(name, parent).gameObject.AddComponent<Image>();
        i.color = c; i.raycastTarget = false;
        return i;
    }

    static TextMeshProUGUI Label(string name, Transform parent, string text, float size, Color c, TextAlignmentOptions al, Vector2 anchor, Vector2 pos, Vector2 sz)
    {
        RectTransform r = NewRect(name, parent);
        Place(r, anchor, pos, sz);
        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.color = c; t.alignment = al;
        t.fontStyle = FontStyles.Bold;
        t.raycastTarget = false;
        return t;
    }

    // vraca "fill" sliku (Filled); okvir i pozadina su iza nje
    static Image Bar(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color fillColor, bool noFrame = false)
    {
        RectTransform holder = NewRect(name, parent);
        Place(holder, anchor, pos, size);
        if (!noFrame)
        {
            Image frame = Box("Okvir", holder, Color.black);
            frame.rectTransform.anchorMin = Vector2.zero; frame.rectTransform.anchorMax = Vector2.one;
            frame.rectTransform.offsetMin = new Vector2(-3, -3); frame.rectTransform.offsetMax = new Vector2(3, 3);
        }
        Image back = Box("Pozadina", holder, new Color(0.12f, 0.12f, 0.12f, 1f)); Stretch(back.rectTransform);
        Image fill = Box("Punjenje", holder, fillColor); Stretch(fill.rectTransform);
        fill.sprite = white;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 1f;
        return fill;
    }

    static Button MakeButton(string name, Transform parent, string label, Vector2 pos, Vector2 size)
    {
        Image bg = Box(name, parent, Gold);
        Place(bg.rectTransform, new Vector2(0.5f, 0.5f), pos, size);
        bg.raycastTarget = true;
        Button b = bg.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.93f, 0.7f, 1f);
        cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        cb.selectedColor = Color.white;
        b.colors = cb;
        Label("Tekst", bg.transform, label, 26, Dark, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return b;
    }

    static void SetRef(Object o, string field, Object v)
    {
        SerializedObject so = new SerializedObject(o);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning("Nema polja " + field + " na " + o.GetType().Name); return; }
        p.objectReferenceValue = v;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
