using UnityEngine;

/// <summary>
/// Efekti kamere: tresenje (zemljotres, pogodak gorile) i okretanje naopacke (efekat Flip).
/// Stavi na Main Camera. Ako ga nema, CameraFX.Get() ga sam doda.
///  - Shake(jacina, trajanje): kamera drhti oko pocetne pozicije i na kraju se vrati TACNO na nju (Pixel Perfect Camera)
///  - SetFlipped(true/false): 180 stepeni po Z, sa kratkim prelazom. Kontrole se ne menjaju.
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

    Vector3 basePos;
    Quaternion baseRot;
    float angle, targetAngle;
    float shakeLeft, shakeStrength;
    float seed;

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
    }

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
        transform.localPosition = basePos;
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
        transform.localRotation = baseRot * Quaternion.Euler(0f, 0f, angle);

        if (shakeLeft > 0f)
        {
            shakeLeft -= Time.deltaTime;
            if (shakeLeft <= 0f) { StopShake(); return; }
            float fade = shakeFadeOut > 0f ? Mathf.Clamp01(shakeLeft / shakeFadeOut) : 1f;
            float t = Time.time * shakeFrequency;
            Vector2 off = new Vector2(Mathf.PerlinNoise(seed, t) * 2f - 1f, Mathf.PerlinNoise(seed + 37f, t) * 2f - 1f);
            transform.localPosition = basePos + (Vector3)(off * shakeStrength * fade);
        }
        else
        {
            basePos = transform.localPosition; // ako neko drugi pomeri kameru, pratimo ga
        }
    }
}
