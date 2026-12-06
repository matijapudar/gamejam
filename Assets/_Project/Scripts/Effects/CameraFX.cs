using UnityEngine;

/// <summary>
/// Efekti kamere: tresenje (zemljotres, pogodak gorile) i okretanje naopacke (efekat Flip).
/// Stavi na Main Camera. Ako ga nema, CameraFX.Get() ga sam doda.
///  - Shake(jacina, trajanje): kamera drhti oko pocetne pozicije i na kraju se vrati TACNO na nju (Pixel Perfect Camera)
///  - SetFlipped(true/false): 180 stepeni po Z, sa kratkim prelazom. Kontrole se ne menjaju.
///  - SetWobble(true/false): "halucinacija" (efekat Ogledalo) - kamera se polako ljulja, dise (zum)
///    i blago drhti; postepeno pocne i postepeno se smiri.
/// </summary>
public class CameraFX : MonoBehaviour
{
    public static CameraFX Instance { get; private set; }

    [Tooltip("Trajanje okretanja naopacke (s). 0 = odmah. Ako Pixel Perfect Camera trza u prelazu, stavi 0.")]
    [SerializeField] float flipTime = 0.35f;
    [Tooltip("Koliko brzo kamera drhti (veci broj = sitnije drhtanje).")]
    [SerializeField] float shakeFrequency = 22f;
    [Tooltip("Poslednjih toliko sekundi tresenje se smiruje.")]
    [SerializeField] float shakeFadeOut = 0.4f;

    [Header("Halucinacija (efekat Ogledalo)")]
    [Tooltip("Koliko sekundi treba da se ljuljanje pojaci do kraja (i da se smiri).")]
    [SerializeField] float wobbleRamp = 1.5f;
    [Tooltip("Najveci nagib kamere levo-desno (stepeni).")]
    [SerializeField] float wobbleAngle = 4f;
    [Tooltip("Koliko se kamera polako pomera (jedinice sveta).")]
    [SerializeField] float wobbleMove = 0.15f;
    [Tooltip("Koliko kamera 'dise' - zum unutra-napolje (0.04 = 4%).")]
    [SerializeField] float wobbleZoom = 0.04f;
    [Tooltip("Sitno drhtanje preko ljuljanja (jedinice sveta).")]
    [SerializeField] float wobbleTremor = 0.025f;
    [Tooltip("Brzina ljuljanja (veci broj = brze).")]
    [SerializeField] float wobbleSpeed = 1f;

    Vector3 basePos;
    Quaternion baseRot;
    float angle, targetAngle;
    float shakeLeft, shakeStrength;
    float seed;
    float wobble, wobbleTarget;   // 0 = mirno, 1 = puna halucinacija
    float wobbleTime;
    Vector3 appliedWobble;
    float baseSize;
    Camera cam;

    public bool IsFlipped { get { return targetAngle > 90f; } }
    public bool IsShaking { get { return shakeLeft > 0f; } }

    /// <summary>CameraFX na glavnoj kameri (doda ga ako ga nema). Vraca null ako nema Main Camera.</summary>
    public static CameraFX Get()
    {
        if (Instance != null) return Instance;
        Camera cam = Camera.main;
        if (cam == null) return null;
        CameraFX fx = cam.GetComponent<CameraFX>();
        if (fx == null) fx = cam.gameObject.AddComponent<CameraFX>();
        return fx;
    }

    void Awake()
    {
        Instance = this;
        basePos = transform.localPosition;
        baseRot = transform.localRotation;
        seed = Random.Range(0f, 100f);
        cam = GetComponent<Camera>();
        if (cam != null) baseSize = cam.orthographicSize;
    }

    /// <summary>Ukljuci / iskljuci halucinaciju (postepeno).</summary>
    public void SetWobble(bool on) { wobbleTarget = on ? 1f : 0f; }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Tresi kameru. Jace tresenje zameni slabije, a slabije samo produzi trajanje.</summary>
    public void Shake(float strength, float duration)
    {
        if (strength <= 0f || duration <= 0f) return;
        if (shakeLeft > 0f && strength < shakeStrength)
        {
            shakeLeft = Mathf.Max(shakeLeft, duration);
            return;
        }
        shakeStrength = strength;
        shakeLeft = duration;
    }

    /// <summary>Odmah prekini tresenje i vrati kameru na mesto.</summary>
    public void StopShake()
    {
        shakeLeft = 0f;
        transform.localPosition = basePos + appliedWobble;
    }

    public void SetFlipped(bool flipped)
    {
        targetAngle = flipped ? 180f : 0f;
        if (flipTime <= 0f) angle = targetAngle;
    }

    void LateUpdate()
    {
        // okretanje ide u realnom vremenu, da se kamera vrati i kad igra stane (pobeda / poraz)
        if (angle != targetAngle)
            angle = Mathf.MoveTowards(angle, targetAngle, 180f / Mathf.Max(0.01f, flipTime) * Time.unscaledDeltaTime);
        // halucinacija: postepeno pojacavanje / smirivanje (realno vreme, da se smiri i kad igra stane)
        if (wobble != wobbleTarget)
            wobble = Mathf.MoveTowards(wobble, wobbleTarget, Time.unscaledDeltaTime / Mathf.Max(0.01f, wobbleRamp));
        float w = Mathf.SmoothStep(0f, 1f, wobble);
        Vector3 wob = Vector3.zero;
        float wobRot = 0f;
        if (w > 0f)
        {
            wobbleTime += Time.unscaledDeltaTime * wobbleSpeed;
            float t = wobbleTime;
            wobRot = wobbleAngle * w * (Mathf.Sin(t * 0.9f) * 0.7f + Mathf.Sin(t * 2.3f + 1f) * 0.3f);
            wob = new Vector3(Mathf.Sin(t * 1.3f), Mathf.Sin(t * 1.7f + 2f), 0f) * wobbleMove * w;
            float tr = t * 18f;
            wob += new Vector3(Mathf.PerlinNoise(seed + 11f, tr) * 2f - 1f, Mathf.PerlinNoise(seed + 53f, tr) * 2f - 1f, 0f) * wobbleTremor * w;
            if (cam != null && baseSize > 0f) cam.orthographicSize = baseSize * (1f + wobbleZoom * w * Mathf.Sin(t * 1.1f));
        }
        else if (cam != null && baseSize > 0f && cam.orthographicSize != baseSize)
        {
            cam.orthographicSize = baseSize;
            wobbleTime = 0f;
        }

        transform.localRotation = baseRot * Quaternion.Euler(0f, 0f, angle + wobRot);

        if (shakeLeft > 0f)
        {
            shakeLeft -= Time.deltaTime;
            if (shakeLeft <= 0f) { appliedWobble = wob; StopShake(); return; }
            float fade = shakeFadeOut > 0f ? Mathf.Clamp01(shakeLeft / shakeFadeOut) : 1f;
            float t = Time.time * shakeFrequency;
            Vector2 off = new Vector2(Mathf.PerlinNoise(seed, t) * 2f - 1f, Mathf.PerlinNoise(seed + 37f, t) * 2f - 1f);
            transform.localPosition = basePos + (Vector3)(off * shakeStrength * fade) + wob;
        }
        else
        {
            basePos = transform.localPosition - appliedWobble; // ako neko drugi pomeri kameru, pratimo ga
            transform.localPosition = basePos + wob;
        }
        appliedWobble = wob;
    }
}
