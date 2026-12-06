using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Bure koje je igrac bacio. Prefab:
///  - layer "ThrownBarrel" (u Collision Matrix-u sudara se SAMO sa "Boss", prolazi kroz platforme)
///  - Rigidbody2D: Dynamic
///  - CircleCollider2D sa Is Trigger = true
///  - sprite bureta
/// Kad pogodi objekat sa tagom "Boss" koji ima IDamageable, nanese stetu i okine GameEvents.BossHit.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class ThrownBarrel : MonoBehaviour
{
    [SerializeField] float spinSpeed = 720f;
    [SerializeField] GameObject hitEffectPrefab;   // opciono: cestice / eksplozija drveta
    [SerializeField] string bossTag = "Boss";

    Rigidbody2D rb;
    int damage;
    float life = 3f;
    bool done;

    public int Damage { get { return damage; } }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Launch(Vector2 velocity, int dmg)
    {
        var c = GameConfig.I;
        damage = dmg;
        life = c.thrownLifetime;
        rb.gravityScale = c.thrownGravityScale;
        rb.SetVel(velocity);
        rb.angularVelocity = (velocity.x >= 0f ? -1f : 1f) * spinSpeed;
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }

    // ---- rastuca steta: 1. pogodak = 10, 2. = 20, 3. = 30 ... (broji se od pocetka nivoa) ----
    static int bossHits;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetHits()
    {
        bossHits = 0;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m) { bossHits = 0; }   // novi nivo / restart

    void OnTriggerEnter2D(Collider2D other)
    {
        if (done) return;
        bool isBoss = other.CompareTag(bossTag) ||
                      (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(bossTag));
        if (!isBoss) return;

        IDamageable target = other.GetComponentInParent<IDamageable>();
        if (target == null) return;

        done = true;
        var c = GameConfig.I;
        if (c.escalatingBossDamage)
        {
            bossHits++;
            damage = c.bossDamageStep * bossHits;   // 10, 20, 30, 40, 50...
        }
        target.TakeDamage(damage);
        GameEvents.RaiseBossHit(damage, transform.position);
        if (hitEffectPrefab != null) Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
