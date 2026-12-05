using UnityEngine;

/// <summary>
/// Bure koje gorila baca u luku ka igracu dok traje zamena mesta.
/// Prefab GorillaBarrel (layer "Barrel"):
///  - Rigidbody2D: Dynamic, Gravity Scale 1.5, Interpolate
///  - CircleCollider2D sa Is Trigger: trigger prolazi kroz grane, a i dalje pogadja igraca (trik iz odeljka 5)
///  - sprite bureta
/// Pogodi igraca -> gorillaThrowDamage i nestane. Nestane i kad padne ispod ekrana (ili posle lifetime s).
/// Nije IPickupBarrel, pa ga igrac ne moze uhvatiti.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class GorillaBarrel : MonoBehaviour
{
    [SerializeField] float spinSpeed = 540f;
    [SerializeField] float lifetime = 6f;
    [SerializeField] float offscreenMargin = 2f;
    [SerializeField] GameObject hitEffectPrefab;   // opciono: krhotine kad pogodi igraca

    Rigidbody2D rb;
    bool done;

    /// <summary>Ubrzanje gravitacije ovog bureta (GorillaController po njemu racuna luk).</summary>
    public float Gravity { get { return Mathf.Abs(Physics2D.gravity.y) * rb.gravityScale; } }
    public bool IsFalling { get { return rb.GetVel().y < 0f; } }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.isTrigger = true;
    }

    public void Launch(Vector2 velocity)
    {
        rb.SetVel(velocity);
        rb.angularVelocity = (velocity.x >= 0f ? -1f : 1f) * spinSpeed;
    }

    void Update()
    {
        if (done) return;
        lifetime -= Time.deltaTime;
        if (lifetime <= 0f || WorldUtil.BelowView(transform.position, offscreenMargin))
        {
            done = true;
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (done || !WorldUtil.IsPlayer(other)) return;
        done = true;
        IDamageable target = other.GetComponentInParent<IDamageable>();
        if (target != null) target.TakeDamage(GameConfig.I.gorillaThrowDamage);
        if (hitEffectPrefab != null) Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }

    /// <summary>Vatra ga spali. Vraca false ako je vec nestalo.</summary>
    public bool Burn()
    {
        if (done) return false;
        done = true;
        WorldEvents.RaiseBarrelBurned();
        Destroy(gameObject);
        return true;
    }
}
