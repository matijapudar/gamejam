using UnityEngine;

/// <summary>
/// Vatra na dnu mape: bure koje udje u nju izgori (Destroy + WorldEvents.BarrelBurned).
/// Spaljuje i gorilino bure (iz zamene mesta) kad pada u nju.
///
/// Objekat Fire: BoxCollider2D koji pokriva vatru (sam postaje trigger) + sprite / animacija vatre.
/// Layer: Default. NE "Platform": igrac ne sme da stoji na vatri, a pecurke ne smeju da niknu u njoj.
/// Ne zavisi od Collision Matrix-a: svaki fizicki korak proveri sta je sa layera "Barrel" u kolajderu.
/// </summary>
// TODO(dogovor): vatra spaljuje samo burad, igracu ne skida HP (8.9)
[RequireComponent(typeof(BoxCollider2D))]
public class Fire : MonoBehaviour
{
    [SerializeField] LayerMask barrelMask;          // prazno = layer "Barrel"
    [SerializeField] GameObject burnEffectPrefab;   // opciono: plamen / iskre kad bure izgori

    BoxCollider2D box;

    void Awake()
    {
        box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        barrelMask = WorldUtil.MaskOrLayer(barrelMask, "Barrel");
    }

    void FixedUpdate()
    {
        Bounds b = box.bounds;
        Collider2D[] hits = Physics2D.OverlapBoxAll(b.center, b.size, 0f, barrelMask);
        foreach (Collider2D h in hits)
        {
            Barrel barrel = h.GetComponentInParent<Barrel>();
            if (barrel != null)
            {
                if (barrel.Burn()) Flame(h.transform.position);
                continue;
            }
            // gorilino bure samo dok pada (gorila dole moze da stoji pored vatre dok baca nagore)
            GorillaBarrel gb = h.GetComponentInParent<GorillaBarrel>();
            if (gb != null && gb.IsFalling && gb.Burn()) Flame(h.transform.position);
        }
    }

    void Flame(Vector3 pos)
    {
        if (burnEffectPrefab != null) Instantiate(burnEffectPrefab, pos, Quaternion.identity);
    }

    void OnDrawGizmos()
    {
        BoxCollider2D b = box != null ? box : GetComponent<BoxCollider2D>();
        if (b == null) return;
        Gizmos.color = new Color(1f, 0.35f, 0.1f, 0.8f);
        Gizmos.DrawWireCube(b.bounds.center, b.bounds.size);
    }
}
