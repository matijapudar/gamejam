using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Efekat Monohromija (ukljucuje se zajedno sa efektom Flip - naopacke).
/// Svi sprite-ovi u sceni (Mario, Kong, princeza, bureta, pecurke, merdevine, blokovi) se zamene
/// plavim (#32808C nijanse) verzijama iz foldera Assets/_Project/Resources/Teal/ (isti oblici, samo boja),
/// a pozadina kamere postane tamna nijansa iste boje. Kad efekat istekne, vrate se originali.
/// Zamena ide po imenu sprite-a (isto ime u Teal folderu), svaki frame u LateUpdate, pa radi i dok Animator menja frame-ove.
/// UI (HUD, meniji) se ne menja.
/// Ako dodas novu sliku u igru, napravi njenu plavu verziju u Resources/Teal sa istim imenom sprite-a.
/// EffectManager ga sam doda na objekat Effects (scena se ne menja).
/// </summary>
public class MonochromeEffect : MonoBehaviour
{
    [SerializeField] float duration = 10.4f;
    [Tooltip("Boja pozadine kamere dok efekat traje.")]
    [SerializeField] Color backgroundColor = new Color32(14, 34, 38, 255);
    [Tooltip("Na koliko sekundi se traze novi sprite-ovi (bureta, pecurke).")]
    [SerializeField] float rescanInterval = 0.1f;
    [SerializeField] string resourcesFolder = "Teal";

    readonly Dictionary<string, Sprite> tealByName = new Dictionary<string, Sprite>();
    readonly HashSet<Sprite> tealSet = new HashSet<Sprite>();
    readonly Dictionary<string, Sprite> originalByName = new Dictionary<string, Sprite>();
    readonly List<SpriteRenderer> tracked = new List<SpriteRenderer>();
    readonly HashSet<SpriteRenderer> trackedSet = new HashSet<SpriteRenderer>();
    Camera cam;
    Color camColor;
    bool camChanged;
    Coroutine scanner;
    bool active;

    public float Duration { get { return duration; } }
    public bool IsActive { get { return active; } }
    /// <summary>Da li Monohromija trenutno traje (za pozadinu i sl. sto nema Teal sprite po imenu).</summary>
    public static bool AnyActive { get; private set; }

    public void Begin()
    {
        if (active) End();

        tealByName.Clear();
        tealSet.Clear();
        Sprite[] all = Resources.LoadAll<Sprite>(resourcesFolder);
        for (int i = 0; i < all.Length; i++)
        {
            tealByName[all[i].name] = all[i];
            tealSet.Add(all[i]);
        }
        if (tealByName.Count == 0)
            Debug.LogWarning("MonochromeEffect: nema plavih sprite-ova u Assets/_Project/Resources/" + resourcesFolder + "/");

        active = true;
        AnyActive = true;
        Scan();

        cam = Camera.main;
        if (cam != null)
        {
            camColor = cam.backgroundColor;
            cam.backgroundColor = backgroundColor;
            camChanged = true;
        }
        scanner = StartCoroutine(Rescan());
    }

    public void End()
    {
        if (scanner != null) { StopCoroutine(scanner); scanner = null; }
        for (int i = 0; i < tracked.Count; i++)
        {
            SpriteRenderer r = tracked[i];
            if (r == null) continue;
            Sprite s = r.sprite;
            Sprite orig;
            if (s != null && tealSet.Contains(s) && originalByName.TryGetValue(s.name, out orig)) r.sprite = orig;
        }
        tracked.Clear();
        trackedSet.Clear();
        originalByName.Clear();
        if (camChanged && cam != null) cam.backgroundColor = camColor;
        camChanged = false;
        active = false;
        AnyActive = false;
    }

    IEnumerator Rescan()
    {
        var wait = new WaitForSeconds(rescanInterval);
        while (true)
        {
            yield return wait;
            Scan();
        }
    }

    void Scan()
    {
        SpriteRenderer[] all = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            SpriteRenderer r = all[i];
            if (r == null || trackedSet.Contains(r)) continue;
            trackedSet.Add(r);
            tracked.Add(r);
            Swap(r);
        }
    }

    void Swap(SpriteRenderer r)
    {
        Sprite s = r.sprite;
        if (s == null || tealSet.Contains(s)) return;
        Sprite t;
        if (!tealByName.TryGetValue(s.name, out t)) return;
        originalByName[s.name] = s;
        r.sprite = t;
    }

    // Animator svaki frame upisuje originalni sprite, pa ga ovde odmah ponovo menjamo (pre crtanja)
    void LateUpdate()
    {
        if (!active) return;
        for (int i = tracked.Count - 1; i >= 0; i--)
        {
            SpriteRenderer r = tracked[i];
            if (r == null) { tracked.RemoveAt(i); continue; }
            Swap(r);
        }
    }

    void OnDisable() { End(); }
    void OnDestroy() { End(); }
}
