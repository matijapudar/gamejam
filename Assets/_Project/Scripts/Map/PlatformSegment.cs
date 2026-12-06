using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Deo grane (sprata). Prefab: sprite + BoxCollider2D na layeru "Platform". Sme da bude rotiran (kosina).
/// One-way: igrac prolazi kroz granu odozdo (PlatformEffector2D se doda i podesi sam ako ga nema).
/// Zemljotres zove Crack / Break, a na kraju efekta Restore.
/// canBreak = false za kucicu, most i najdonju granu.
///
/// Segmenti jedne grane: isti ugao, krajevi se malo preklapaju (0.05 - 0.1),
/// i sledeci segment niz kosinu ne sme da bude visi od prethodnog (inace bure poskakuje na spoju).
/// Narandzast okvir u Scene prozoru = moze da pukne, sivi = ne moze.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class PlatformSegment : MonoBehaviour
{
    /// <summary>Svi segmenti u sceni (zemljotres bira odavde).</summary>
    public static readonly List<PlatformSegment> All = new List<PlatformSegment>();

    [Tooltip("Moze li zemljotres da ga slomi. Kucica, most i najdonja grana = false.")]
    public bool canBreak = true;

    // TODO(dogovor): prolazak kroz grane odozdo preko PlatformEffector2D (8.4) - potvrdi s Dev A
    [Tooltip("Igrac prolazi kroz granu odozdo (PlatformEffector2D).")]
    [SerializeField] bool oneWay = true;

    [SerializeField] Color crackColor = new Color(1f, 0.5f, 0.35f);   // boja dok grana trepce pre pucanja
    [SerializeField] GameObject breakEffectPrefab;                     // opciono: iverje / prasina kad pukne

    Collider2D[] colliders;
    SpriteRenderer[] renderers;
    Color[] baseColors;
    Coroutine crackRoutine;

    public bool IsBroken { get; private set; }

    /// <summary>Pola sirine i visine grane u svetu (radi i kad je kolajder ugasen).</summary>
    public Vector2 HalfSize
    {
        get
        {
            BoxCollider2D box = GetComponent<BoxCollider2D>();
            Vector3 sc = transform.lossyScale;
            return box != null ? new Vector2(box.size.x * Mathf.Abs(sc.x), box.size.y * Mathf.Abs(sc.y)) * 0.5f : Vector2.one * 0.25f;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { All.Clear(); }

    // zove ga Editor kad se skripta doda na objekat
    void Reset() { SetupOneWay(); }

    void Awake()
    {
        colliders = GetComponents<Collider2D>();
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].color;
        SetupOneWay();
    }

    void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void SetupOneWay()
    {
        if (!oneWay) return;
        if (GetComponent<PlatformEffector2D>() == null)
        {
            PlatformEffector2D eff = gameObject.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.useSideFriction = false;
            eff.useSideBounce = false;
        }
        foreach (Collider2D c in GetComponents<Collider2D>()) c.usedByEffector = true;
    }

    /// <summary>Posle delay sekundi grana trepce crackTime sekundi, pa pukne.</summary>
    public void Crack(float delay, float crackTime)
    {
        if (IsBroken) return;
        if (crackRoutine != null) StopCoroutine(crackRoutine);
        crackRoutine = StartCoroutine(CrackRoutine(delay, crackTime));
    }

    IEnumerator CrackRoutine(float delay, float crackTime)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        float t = 0f;
        while (t < crackTime)
        {
            t += Time.deltaTime;
            Tint(Mathf.Repeat(t, 0.12f) < 0.06f);
            yield return null;
        }
        crackRoutine = null;
        Break();
    }

    /// <summary>Ugasi kolajder i sprite: sve sto stoji na grani padne.</summary>
    public void Break()
    {
        if (IsBroken) return;
        StopCrack();
        IsBroken = true;
        SetSolid(false);
        if (breakEffectPrefab != null) Instantiate(breakEffectPrefab, transform.position, transform.rotation);
    }

    /// <summary>Vrati granu (kraj zemljotresa). Prekida i treptanje ako grana jos nije pukla.</summary>
    public void Restore()
    {
        StopCrack();
        if (!IsBroken) return;
        IsBroken = false;
        SetSolid(true);
    }

    void StopCrack()
    {
        if (crackRoutine != null) { StopCoroutine(crackRoutine); crackRoutine = null; }
        Tint(false);
    }

    void SetSolid(bool on)
    {
        foreach (Collider2D c in colliders) if (c != null) c.enabled = on;
        foreach (SpriteRenderer r in renderers) if (r != null) r.enabled = on;
    }

    void Tint(bool on)
    {
        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].color = on ? crackColor : baseColors[i];
    }

    void OnDrawGizmos()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box == null) return;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = canBreak ? new Color(1f, 0.6f, 0.2f, 0.4f) : new Color(0.75f, 0.75f, 0.75f, 0.4f);
        Gizmos.DrawWireCube(box.offset, box.size);
        Gizmos.matrix = Matrix4x4.identity;
    }
}
