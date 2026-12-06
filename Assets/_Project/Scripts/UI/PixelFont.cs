using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using TMPro;

/// <summary>
/// Pixel font za sav tekst u igri: KonkeyPixel (tanka 5x7 pixel slova, ista kao prvi natpisi u pauzi).
///  - PixelFont.Asset: TMP font napravljen iz Resources/Fonts/KonkeyPixel.ttf
///  - znak koji KonkeyPixel nema crta se iz Press Start 2P (rezervni font, licenca OFL - Resources/Fonts/OFL.txt)
///  - svaki TMP tekst u sceni (i onaj koji nastane kasnije, npr. brojevi stete) dobija ovaj font
///  - tekst koji je u sceni ostao na srpskom se prevodi na engleski (tabela ispod)
///  - ako tekst ne staje, velicina se sama smanji (auto size)
///
/// NISTA NE TREBA PODESAVATI U SCENI: skripta sama napravi sebe u svakoj sceni.
/// </summary>
public class PixelFont : MonoBehaviour
{
    const string FontPath = "Fonts/KonkeyPixel";
    const string FallbackPath = "Fonts/PressStart2P-Regular";

    static TMP_FontAsset asset;
    static bool tried;

    /// <summary>Pixel font (null ako nijedan .ttf nije nadjen).</summary>
    public static TMP_FontAsset Asset
    {
        get
        {
            if (asset == null && !tried)
            {
                tried = true;
                // oba fonta: 1 piksel slova = 1/8 velicine fonta (ista visina slova kao do sada)
                // KonkeyPixel: 64 = 8 piksela atlasa po pikselu slova -> ostre, kockaste ivice na svakoj velicini
                asset = Make(FontPath, 64, 8, "KonkeyPixel (pixel)");
                // Press Start 2P: 32 = 4 x 8
                TMP_FontAsset backup = Make(FallbackPath, 32, 4, "PressStart2P (rezerva)");
                if (asset == null) asset = backup;
                else if (backup != null)
                {
                    if (asset.fallbackFontAssetTable == null) asset.fallbackFontAssetTable = new List<TMP_FontAsset>();
                    asset.fallbackFontAssetTable.Add(backup);
                }
                if (asset == null) Debug.LogWarning("PixelFont: nema fonta u Resources/" + FontPath);
            }
            return asset;
        }
    }

    static TMP_FontAsset Make(string path, int size, int padding, string name)
    {
        Font f = Resources.Load<Font>(path);
        if (f == null) return null;
        TMP_FontAsset a = TMP_FontAsset.CreateFontAsset(f, size, padding, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
        if (a != null) a.name = name;
        else Debug.LogWarning("PixelFont: TMP font nije napravljen iz " + path);
        return a;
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
        { "DONKEY KONG", "KONKEY DONG" },
        { "Donkey Kong", "Konkey Dong" },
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
