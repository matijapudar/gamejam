using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Mesto gde merdevine smeju da stoje (za efekat premestanja merdevina, LadderShuffle).
///  - pozicija objekta = DNO merdevina: sredina po X, na povrsini donje grane
///  - height = od povrsine donje do povrsine gornje grane NA TOM MESTU (zbog kosine je svuda drugacije)
///  - floor = indeks donjeg sprata para (0 = najdonji par spratova, 1 = sledeci...)
/// autoMeasure: na startu sam nadje grane zrakom i izmeri height, pa je dovoljno da slot stoji priblizno.
/// U Editoru: desni klik na komponentu -> "Izmeri sada" (spusti slot na granu i upise height).
/// Zeleni okvir u Scene prozoru = merdevine, zuta linija = povrsina gornje grane (crveno u Play = grana slomljena).
/// Za svaki par susednih spratova napravi bar 2-3 slota.
/// </summary>
public class LadderSlot : MonoBehaviour
{
    /// <summary>Svi slotovi u sceni (LadderShuffle bira odavde).</summary>
    public static readonly List<LadderSlot> All = new List<LadderSlot>();

    [Tooltip("Indeks donjeg sprata ovog para (0 = najdonji par). Svaki par dobije bar jedne merdevine.")]
    public int floor;
    [Tooltip("Visina od povrsine donje do povrsine gornje grane.")]
    public float height = 3f;
    [Tooltip("Sirina kolajdera merdevina.")]
    public float width = 0.8f;
    [Tooltip("Na startu sam izmeri height i nadje grane (zrak nadole i nagore).")]
    public bool autoMeasure = true;
    [SerializeField] LayerMask platformMask;   // prazno = layer "Platform"

    [Tooltip("Grane na kojima merdevine pocinju i zavrsavaju (same se nadju ako su prazne).")]
    public PlatformSegment bottomSegment;
    public PlatformSegment topSegment;

    bool measured;

    /// <summary>Slot se ne koristi dok je grana ispod ili iznad slomljena.</summary>
    public bool IsBlocked
    {
        get { return (bottomSegment != null && bottomSegment.IsBroken) || (topSegment != null && topSegment.IsBroken); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { All.Clear(); }

    void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }
    void Start() { EnsureMeasured(); }

    /// <summary>Izmeri jednom. Zove ga i LadderShuffle, da redosled Start-ova ne smeta.</summary>
    public void EnsureMeasured()
    {
        if (measured) return;
        measured = true;
        if (!autoMeasure || !Measure(false)) FindSegments();
    }

    /// <summary>Postavi merdevine na ovaj slot: pozicija, kolajder i visina sprite-a.</summary>
    public void ApplyTo(Climbable ladder)
    {
        if (ladder == null) return;
        Transform t = ladder.transform;
        t.rotation = Quaternion.identity;
        t.position = new Vector3(transform.position.x, transform.position.y, t.position.z);

        float sx = Mathf.Abs(t.lossyScale.x) > 0.0001f ? Mathf.Abs(t.lossyScale.x) : 1f;
        float sy = Mathf.Abs(t.lossyScale.y) > 0.0001f ? Mathf.Abs(t.lossyScale.y) : 1f;
        float total = height + ladder.topExtra;   // kolajder viri topExtra iznad gornje grane (Climbable)

        BoxCollider2D box = ladder.GetComponent<BoxCollider2D>();
        if (box != null)
        {
            box.size = new Vector2(width / sx, total / sy);
            box.offset = new Vector2(0f, total * 0.5f / sy);
        }

        // sprite merdevina prati visinu ako je Draw Mode = Tiled (ili Sliced) i pivot na dnu
        foreach (SpriteRenderer sr in ladder.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.drawMode == SpriteDrawMode.Simple) continue;
            float ry = Mathf.Abs(sr.transform.lossyScale.y) > 0.0001f ? Mathf.Abs(sr.transform.lossyScale.y) : 1f;
            sr.size = new Vector2(sr.size.x, height / ry);
        }
    }

    [ContextMenu("Izmeri sada")]
    void MeasureFromMenu() { Measure(true); }

    bool Measure(bool fromEditor)
    {
        Physics2D.SyncTransforms();
        int mask = WorldUtil.MaskOrLayer(platformMask, "Platform");
        Vector2 p = transform.position;

        // donja grana: zrak nadole malo iznad slota
        RaycastHit2D down = Physics2D.Raycast(p + Vector2.up, Vector2.down, 3f, mask);
        if (down.collider == null)
        {
            Debug.LogWarning("LadderSlot '" + name + "': nema grane ispod slota, ostaju rucne vrednosti.", this);
            return false;
        }
        // gornja grana: zrak nagore do njene donje strane, pa nadole do njene povrsine
        RaycastHit2D up = Physics2D.Raycast(down.point + Vector2.up * 0.05f, Vector2.up, 30f, mask);
        if (up.collider == null)
        {
            Debug.LogWarning("LadderSlot '" + name + "': nema grane iznad slota, ostaju rucne vrednosti.", this);
            return false;
        }
        RaycastHit2D top = Physics2D.Raycast(new Vector2(p.x, up.point.y + 1.5f), Vector2.down, 1.6f, mask);
        if (top.collider == null) top = up;

#if UNITY_EDITOR
        if (fromEditor)
        {
            Undo.RecordObject(this, "Izmeri LadderSlot");
            Undo.RecordObject(transform, "Izmeri LadderSlot");
        }
#endif
        transform.position = new Vector3(p.x, down.point.y, transform.position.z);
        height = top.point.y - down.point.y;
        bottomSegment = down.collider.GetComponentInParent<PlatformSegment>();
        topSegment = top.collider.GetComponentInParent<PlatformSegment>();
#if UNITY_EDITOR
        if (fromEditor) EditorUtility.SetDirty(this);
#endif
        return true;
    }

    void FindSegments()
    {
        int mask = WorldUtil.MaskOrLayer(platformMask, "Platform");
        Vector2 p = transform.position;
        if (bottomSegment == null) bottomSegment = SegmentBelow(p + Vector2.up * 0.3f, mask);
        if (topSegment == null) topSegment = SegmentBelow(p + Vector2.up * (height + 0.3f), mask);
    }

    static PlatformSegment SegmentBelow(Vector2 from, int mask)
    {
        RaycastHit2D hit = Physics2D.Raycast(from, Vector2.down, 1f, mask);
        return hit.collider != null ? hit.collider.GetComponentInParent<PlatformSegment>() : null;
    }

    void OnDrawGizmos()
    {
        Vector3 b = transform.position;
        bool blocked = Application.isPlaying && IsBlocked;
        Gizmos.color = blocked ? new Color(1f, 0.3f, 0.3f, 0.9f) : new Color(0.3f, 1f, 0.45f, 0.9f);
        Gizmos.DrawWireCube(b + Vector3.up * (height * 0.5f), new Vector3(width, height, 0f));
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(b + new Vector3(-width * 0.5f - 0.2f, height), b + new Vector3(width * 0.5f + 0.2f, height));
#if UNITY_EDITOR
        Handles.Label(b + new Vector3(width * 0.5f + 0.1f, height * 0.5f), "slot " + floor);
#endif
    }
}
