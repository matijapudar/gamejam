using UnityEngine;

/// <summary>
/// Ostatak koji pada tokom zemljotresa (kamen, parce grane).
/// Prefab Debris (layer "Barrel"):
///  - Rigidbody2D: Dynamic, Gravity Scale 1.5
///  - mali kolajder sa Is Trigger: pada kroz sve grane, a i dalje pogadja igraca (trik iz odeljka 5)
///  - sprite
/// Udari igraca za debrisDamage (0 = bez stete) i nestane. Nestane i ispod ekrana.
/// Nije IPickupBarrel, pa ga igrac ne moze uhvatiti.
/// </summary>
// TODO(dogovor): ostaci nanose malu stetu (8.7) - debrisDamage u GameConfig, 0 = bez stete
[RequireComponent(typeof(Rigidbody2D))]
public class Debris : MonoBehaviour
{
    [Tooltip("Nasumicna brzina u stranu na pocetku (min, max).")]
    [SerializeField] Vector2 sideSpeed = new Vector2(-1f, 1f);
    [SerializeField] float maxSpin = 300f;
    [SerializeField] float lifetime = 8f;
    [SerializeField] float offscreenMargin = 1.5f;
    [SerializeField] GameObject hitEffectPrefab;   // opciono: prasina kad udari igraca

    Rigidbody2D rb;
    bool done;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.isTrigger = true;
    }

    void Start()
    {
        rb.SetVel(new Vector2(Random.Range(sideSpeed.x, sideSpeed.y), rb.GetVel().y));
        rb.angularVelocity = Random.Range(-maxSpin, maxSpin);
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
        int dmg = GameConfig.I.debrisDamage;
        if (dmg > 0)
        {
            IDamageable target = other.GetComponentInParent<IDamageable>();
            if (target != null) target.TakeDamage(dmg);
        }
        if (hitEffectPrefab != null) Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
