using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Animirana pozadina iza celog nivoa (vodopad i oblaci).
/// Slika: Assets/_Project/Resources/Background/pozadina_vodopad.png
///   = 16 slicica od 320x180 poredjanih jedna do druge (traka 5120x180).
/// Pozadina uvek pokriva ceo ekran: prati kameru (i kad se trese ili okrece naopacke).
/// Animacija stoji u pauzi i na naslovnom ekranu (ide u igrinom vremenu).
///
/// NISTA NE TREBA PODESAVATI U SCENI: skripta sama napravi sebe u svakoj sceni sa GameManager-om.
/// </summary>
[DefaultExecutionOrder(1000)]   // posle CameraFX, da prati vec pomerenu kameru
public class BackgroundAnimator : MonoBehaviour
{
    const string ImagePath = "Background/pozadina_vodopad";
    const string TealPath = "Background/pozadina_vodopad_teal";   // ista slika u bojama efekta Monohromija
    const int FrameWidth = 320;
    const int FrameHeight = 180;

    [SerializeField] float framesPerSecond = 8f;
    [Tooltip("Malo veca od ekrana, da se ivice ne vide dok se kamera trese.")]
    [SerializeField] float overscan = 1.06f;
    [Tooltip("1 = originalne boje, manje = tamnije (da se spratovi bolje vide).")]
    [Range(0.3f, 1f)] [SerializeField] float brightness = 1f;

    SpriteRenderer sr;
    Sprite[] frames;
    Sprite[] tealFrames;          // koriste se dok traje Monohromija (naopacke)
    bool wasTeal;
    float timer;
    int frame;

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
        if (Object.FindAnyObjectByType<BackgroundAnimator>() != null) return;
        new GameObject("Background").AddComponent<BackgroundAnimator>();
    }

    // ---------------- zivot ----------------

    void Awake()
    {
        frames = Slice(ImagePath);
        if (frames == null)
        {
            Debug.LogWarning("BackgroundAnimator: nema slike Resources/" + ImagePath);
            enabled = false;
            return;
        }
        tealFrames = Slice(TealPath);   // moze da fali: onda pozadina ostaje u bojama

        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingOrder = -1000;   // iza svega
        sr.color = new Color(brightness, brightness, brightness, 1f);
    }

    static Sprite[] Slice(string path)
    {
        Texture2D tex = Resources.Load<Texture2D>(path);
        if (tex == null) return null;
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        int count = Mathf.Max(1, tex.width / FrameWidth);
        Sprite[] s = new Sprite[count];
        for (int i = 0; i < count; i++)
            s[i] = Sprite.Create(tex, new Rect(i * FrameWidth, 0, FrameWidth, Mathf.Min(FrameHeight, tex.height)),
                                 new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        return s;
    }

    void Update()
    {
        if (frames == null) return;
        bool teal = MonochromeEffect.AnyActive && tealFrames != null && tealFrames.Length > 0;
        if (MonochromeEffect.AnyActive != wasTeal)
        {
            wasTeal = MonochromeEffect.AnyActive;
            if (wasTeal) Debug.Log("Pozadina: Monohromija " + (teal ? "- plava pozadina (" + tealFrames.Length + " slicica)" : "- NEMA plave slike " + TealPath));
        }
        if (frames.Length < 2) { sr.sprite = teal ? tealFrames[0] : frames[0]; return; }
        timer += Time.deltaTime;
        float step = 1f / Mathf.Max(0.1f, framesPerSecond);
        while (timer >= step)
        {
            timer -= step;
            frame = (frame + 1) % frames.Length;
        }
        sr.sprite = teal ? tealFrames[frame % tealFrames.Length] : frames[frame];
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null || sr == null) return;

        // pozicija: centar kamere, malo ispred dalje ravni
        Vector3 cp = cam.transform.position;
        transform.position = new Vector3(cp.x, cp.y, cp.z + Mathf.Min(cam.farClipPlane * 0.5f, 50f));
        transform.rotation = Quaternion.identity;

        // velicina: pokrije ceo vidljivi deo, i dok se kamera okrece (naopacke)
        float h = cam.orthographic ? cam.orthographicSize * 2f : 10f;
        float w = h * cam.aspect;
        float a = cam.transform.eulerAngles.z * Mathf.Deg2Rad;
        float cos = Mathf.Abs(Mathf.Cos(a)), sin = Mathf.Abs(Mathf.Sin(a));
        float needW = w * cos + h * sin;
        float needH = w * sin + h * cos;
        float scale = Mathf.Max(needW / FrameWidth, needH / FrameHeight) * overscan;
        transform.localScale = new Vector3(scale, scale, 1f);
    }
}
