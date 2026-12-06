using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using TMPro;

/// <summary>
/// Pixel font za sav tekst u igri (Press Start 2P, licenca OFL - Resources/Fonts/OFL.txt).
///  - PixelFont.Asset: TMP font napravljen iz Resources/Fonts/PressStart2P-Regular.ttf
///  - svaki TMP tekst u sceni (i onaj koji nastane kasnije, npr. brojevi stete) dobija ovaj font
///  - tekst koji je u sceni ostao na srpskom se prevodi na engleski (tabela ispod)
///  - font je sirok, pa se velicina teksta sama smanji ako ne staje (auto size)
///
/// NISTA NE TREBA PODESAVATI U SCENI: skripta sama napravi sebe u svakoj sceni.
/// </summary>
public class PixelFont : MonoBehaviour
{
    const string FontPath = "Fonts/PressStart2P-Regular";

    static TMP_FontAsset asset;
    static bool tried;

    /// <summary>Pixel font (null ako .ttf nije nadjen).</summary>
    public static TMP_FontAsset Asset
    {
        get
        {
            if (asset == null && !tried)
            {
                tried = true;
                Font f = Resources.Load<Font>(FontPath);
                if (f == null) { Debug.LogWarning("PixelFont: nema fonta Resources/" + FontPath); return null; }
                // velicina 32 = 4 x 8 piksela fonta -> ostre ivice slova
                asset = TMP_FontAsset.CreateFontAsset(f, 32, 4, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
                if (asset != null) asset.name = "PressStart2P (pixel)";
                else Debug.LogWarning("PixelFont: TMP font nije napravljen iz " + FontPath);
            }
            return asset;
        }
    }

    /// <summary>Postavi pixel font na tekst i ukljuci smanjivanje ako ne staje.</summary>
    public static void Apply(TMP_Text t)
    {
        TMP_FontAsset a = Asset;
        if (t == null || a == null) return;
        if (t.font != a)
        {
            t.font = a;
            if (!t.enableAutoSizing)
            {
                t.fontSizeMax = t.fontSize;
                t.fontSizeMin = Mathf.Max(4f, t.fontSize * 0.4f);
                t.enableAutoSizing = true;
            }
        }
    }

    // tekstovi iz scene (napravljeni u editoru) -> engleski
    static readonly Dictionary<string, string> Translations = new Dictionary<string, string>
    {
        { "PRITISNI ENTER", "PRESS ENTER" },
        { "ili klikni mišem", "or click the mouse" },
        { "POKUŠAJ PONOVO (Enter)", "TRY AGAIN (Enter)" },
        { "SLEDEĆI NIVO (Enter)", "NEXT LEVEL (Enter)" },
        { "GLAVNI MENI", "MAIN MENU" },
        { "KRAJ IGRE", "GAME OVER" },
        { "POBEDA!", "YOU WIN!" },
        { "ZDRAVLJE", "HEALTH" },
        { "GLAD", "HUNGER" },
        { "GORILA", "GORILLA" },
        { "EFEKAT", "EFFECT" },
        { "REKORD", "BEST" },
        { "SKOR", "SCORE" },
        { "Skor: 0", "Score: 0" },
        { "Rekord: 0", "Best: 0" },
        { "NIVO 1", "LEVEL 1" },
        { "Nivo 2", "Level 2" },
    };

    float timer;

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
        if (Object.FindAnyObjectByType<PixelFont>() != null) return;
        new GameObject("PixelFont").AddComponent<PixelFont>();
    }

    void Start() { Sweep(); }

    void LateUpdate()
    {
        // novi tekstovi (iskacuci brojevi, paneli) -> proveri na svakih 0.25 s (radi i u pauzi)
        timer -= Time.unscaledDeltaTime;
        if (timer > 0f) return;
        timer = 0.25f;
        Sweep();
    }

    static void Sweep()
    {
        // prevod radi i ako font iz nekog razloga ne moze da se napravi
        foreach (TMP_Text t in WorldUtil.FindAll<TMP_Text>(true))
        {
            Apply(t);
            string s = t.text;
            string en;
            if (!string.IsNullOrEmpty(s) && Translations.TryGetValue(s.Trim(), out en)) t.text = en;
        }
    }
}
