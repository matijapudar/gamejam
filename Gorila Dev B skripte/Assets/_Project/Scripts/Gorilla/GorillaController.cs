using System.Collections;
using UnityEngine;

/// <summary>
/// Gorila: iz kucice gura burad levo ili desno, a u efektu zamene mesta hoda dole i gadja igraca u luku.
///
/// Root objekat Gorilla: tag "Boss", layer "Boss", Rigidbody2D Kinematic (Interpolate),
/// Collider2D, GorillaController + GorillaHealth. Pivot KOD STOPALA (PlayerCarry cilja u position + bossAimOffset).
/// Deca: LeftSpawn i RightSpawn (gde se pojavi bure, malo iznad poda kucice), Visual (SpriteRenderer + Animator).
///
/// Normalno: dok je igra u toku, gorila ziva i nije u zameni, na svakih
/// gorillaThrowIntervalMin..Max sekundi (krace na visim nivoima) pusti Throw i gurne bure.
/// Zamena: hoda levo-desno po donjoj grani (kinematic, zrak nadole drzi je na tlu) i
/// na svakih swapGorillaThrowInterval sekundi baci GorillaBarrel tacno u luk do igraca.
/// Gorila i u zameni ima tag Boss, pa je igracevo bure i dalje pogadja.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class GorillaController : MonoBehaviour, ISwapParticipant
{
    [Header("Reference")]
    [SerializeField] Barrel barrelPrefab;
    [SerializeField] GorillaBarrel gorillaBarrelPrefab;
    [SerializeField] Transform leftSpawn;
    [SerializeField] Transform rightSpawn;
    [SerializeField] GorillaHealth health;
    [SerializeField] Animator animator;
    [SerializeField] SpriteRenderer visual;
    [SerializeField] LayerMask groundMask;           // prazno = layer "Platform"

    [Header("Guranje buradi")]
    [Tooltip("Koliko posle starta igre gorila prvi put gurne bure.")]
    [SerializeField] float firstThrowDelay = 2f;
    [Tooltip("Pauza izmedju animacije Throw i pojave bureta (da se poklopi sa animacijom).")]
    [SerializeField] float spawnDelay = 0.25f;
    [Tooltip("Da li sprite gorile gleda udesno (zbog okretanja ka smeru bacanja).")]
    [SerializeField] bool spriteFacesRight = true;

    [Header("Zamena mesta")]
    [Tooltip("Koliko daleko od tacke zamene sme da odseta levo / desno.")]
    [SerializeField] float maxWalkDistance = 5f;
    [Tooltip("Koliko ispred sebe gleda da li ima grane (da ne padne sa ivice).")]
    [SerializeField] float edgeLookAhead = 0.6f;
    [Tooltip("U koju tacku igraca cilja (u odnosu na pivot igraca).")]
    [SerializeField] Vector2 playerAimOffset = new Vector2(0f, 0.5f);

    [Header("Padanje")]
    [Tooltip("Ubrzanje kad nema grane ispod (u zameni) i kad padne posle smrti.")]
    [SerializeField] float fallGravity = 25f;
    [SerializeField] bool fallOnDeath = true;
    [SerializeField] float deathFallDelay = 0.5f;

    // TODO(dogovor): ime Animator parametra (8.10) - za sada dogovoreno Throw
    [Header("Animator parametri")]
    [SerializeField] string throwParam = "Throw";

    Rigidbody2D rb;
    bool okThrow;
    float throwTimer;
    Coroutine throwRoutine;
    bool deathHandled;

    bool inSwap;
    Vector2 homePos, swapAnchor;
    bool homeFlip;
    int walkDir = 1;
    float swapTimer, fallSpeed;

    public bool InSwap { get { return inSwap; } }

    bool Playing { get { return GameManager.Instance == null || GameManager.Instance.State == GameState.Playing; } }
    bool Dead { get { return health != null && health.IsDead; } }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;  // Boss se ne sudara sa Platform, pomeramo ga kodom
        if (health == null) health = GetComponent<GorillaHealth>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        groundMask = WorldUtil.MaskOrLayer(groundMask, "Platform");
        okThrow = WorldUtil.HasParam(animator, throwParam);
        throwTimer = firstThrowDelay;
        homePos = rb.position;

        if (barrelPrefab == null) Debug.LogWarning("GorillaController: nije podesen Barrel Prefab.", this);
    }

    void Update()
    {
        if (Dead)
        {
            if (!deathHandled) HandleDeath();
            return;
        }
        if (!Playing) return;

        if (inSwap) { SwapThrowTick(); return; }

        if (throwRoutine != null) return;
        throwTimer -= Time.deltaTime;
        if (throwTimer <= 0f)
        {
            throwTimer = NextInterval();
            throwRoutine = StartCoroutine(PushBarrel());
        }
    }

    /// <summary>Razmak do sledeceg bureta: nasumicno izmedju min i max, krace na visim nivoima.</summary>
    float NextInterval()
    {
        var c = GameConfig.I;
        float t = Random.Range(c.gorillaThrowIntervalMin, c.gorillaThrowIntervalMax);
        int level = Mathf.Max(1, GameManager.Level);
        return t / (1f + c.gorillaThrowSpeedupPerLevel * (level - 1));
    }

    // ---------------- guranje buradi iz kucice ----------------

    IEnumerator PushBarrel()
    {
        int dir = PickSide();
        Face(dir);
        if (okThrow) animator.SetTrigger(throwParam);
        if (spawnDelay > 0f) yield return new WaitForSeconds(spawnDelay);
        throwRoutine = null;
        if (Dead || inSwap || !Playing || barrelPrefab == null) yield break;

        Barrel b = Instantiate(barrelPrefab, SpawnPoint(dir), Quaternion.identity);
        b.Launch(dir);
        WorldEvents.RaiseGorillaThrew();
    }

    int PickSide()
    {
        if (leftSpawn != null && rightSpawn == null) return -1;
        if (rightSpawn != null && leftSpawn == null) return 1;
        return Random.value < 0.5f ? -1 : 1;
    }

    Vector3 SpawnPoint(int dir)
    {
        Transform t = dir < 0 ? leftSpawn : rightSpawn;
        if (t != null) return t.position;
        return transform.position + new Vector3(dir * 1.2f, 0.5f, 0f); // ako tacke nisu podesene
    }

    // ---------------- zamena mesta (ISwapParticipant) ----------------

    /// <summary>Zove SwapEffect: gorila ide dole na start igraca i odatle gadja igraca.</summary>
    public void EnterSwap(Vector3 position)
    {
        if (inSwap || Dead) return;
        StopThrow();
        homePos = rb.position;
        homeFlip = visual != null && visual.flipX;
        inSwap = true;
        Teleport(position);
        swapAnchor = position;
        walkDir = Random.value < 0.5f ? -1 : 1;
        Face(walkDir);
        fallSpeed = 0f;
        swapTimer = GameConfig.I.swapGorillaThrowInterval * 0.5f; // prvo bacanje malo ranije
    }

    /// <summary>Kraj zamene: gorila se vraca u kucicu i nastavlja da gura burad.</summary>
    public void ExitSwap()
    {
        if (!inSwap) return;
        inSwap = false;
        StopThrow();
        if (Dead) return; // mrtva gorila ostaje tamo gde je pala
        Teleport(homePos);
        if (visual != null) visual.flipX = homeFlip;
        throwTimer = NextInterval();
    }

    void SwapThrowTick()
    {
        swapTimer -= Time.deltaTime;
        if (swapTimer > 0f || throwRoutine != null) return;
        swapTimer = GameConfig.I.swapGorillaThrowInterval;
        throwRoutine = StartCoroutine(ThrowAtPlayer());
    }

    IEnumerator ThrowAtPlayer()
    {
        Transform player = FindPlayer();
        if (player != null) Face(player.position.x >= transform.position.x ? 1 : -1);
        if (okThrow) animator.SetTrigger(throwParam);
        if (spawnDelay > 0f) yield return new WaitForSeconds(spawnDelay);
        throwRoutine = null;
        if (Dead || !inSwap || !Playing || gorillaBarrelPrefab == null || player == null) yield break;

        Vector2 from = (Vector2)transform.position + GameConfig.I.bossAimOffset;
        Vector2 to = (Vector2)player.position + playerAimOffset;   // cilja gde je igrac SADA
        GorillaBarrel gb = Instantiate(gorillaBarrelPrefab, from, Quaternion.identity);
        gb.Launch(BallisticVelocity(from, to, gb.Gravity));
        WorldEvents.RaiseGorillaThrew();
    }

    /// <summary>
    /// Pocetna brzina da bure u luku padne tacno u "to": vrh luka je swapGorillaArcHeight
    /// iznad vise od dve tacke, pa radi i kad je igrac gore i kad je dole.
    /// </summary>
    static Vector2 BallisticVelocity(Vector2 from, Vector2 to, float g)
    {
        if (g < 0.01f) return to - from; // bez gravitacije: pravo, stigne za 1 s
        float apex = Mathf.Max(from.y, to.y) + Mathf.Max(0.1f, GameConfig.I.swapGorillaArcHeight);
        float vy = Mathf.Sqrt(2f * g * (apex - from.y));
        float time = vy / g + Mathf.Sqrt(2f * (apex - to.y) / g);
        return new Vector2((to.x - from.x) / time, vy);
    }

    void FixedUpdate()
    {
        if (!inSwap || Dead) return;
        var c = GameConfig.I;
        float dt = Time.fixedDeltaTime;
        Vector2 pos = rb.position;

        // okreni se na ivici grane ili kad ode predaleko
        float nextX = pos.x + walkDir * c.swapGorillaWalkSpeed * dt;
        float groundY;
        bool tooFar = Mathf.Abs(nextX - swapAnchor.x) > maxWalkDistance;
        bool groundAhead = GroundBelow(new Vector2(nextX + walkDir * edgeLookAhead, pos.y), out groundY);
        if (tooFar || !groundAhead)
        {
            walkDir = -walkDir;
            nextX = pos.x;
            Face(walkDir);
        }

        // ostani na grani (kinematic nema gravitaciju), a ako je nema - padaj
        float y;
        if (GroundBelow(new Vector2(nextX, pos.y), out groundY))
        {
            y = groundY;
            fallSpeed = 0f;
        }
        else
        {
            fallSpeed += fallGravity * dt;
            y = pos.y - fallSpeed * dt;
        }
        rb.MovePosition(new Vector2(nextX, y));
    }

    bool GroundBelow(Vector2 feet, out float y)
    {
        RaycastHit2D hit = Physics2D.Raycast(feet + Vector2.up * 0.5f, Vector2.down, 1.2f, groundMask);
        y = hit.collider != null ? hit.point.y : feet.y;
        return hit.collider != null;
    }

    // ---------------- smrt ----------------

    void HandleDeath()
    {
        deathHandled = true;
        StopThrow();
        // vise ne prima pogotke (i ne daje skor posle smrti)
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
        if (fallOnDeath) StartCoroutine(DeathFall());
    }

    IEnumerator DeathFall()
    {
        if (deathFallDelay > 0f) yield return new WaitForSeconds(deathFallDelay);
        float v = 0f;
        float bottom = WorldUtil.ViewRect(3f).yMin;
        while (rb.position.y > bottom)
        {
            v += fallGravity * Time.deltaTime;
            rb.position += Vector2.down * v * Time.deltaTime;
            yield return null;
        }
    }

    // ---------------- pomocno ----------------

    void StopThrow()
    {
        if (throwRoutine != null) StopCoroutine(throwRoutine);
        throwRoutine = null;
    }

    void Teleport(Vector3 pos)
    {
        rb.position = pos;
        transform.position = pos;
    }

    void Face(int dir)
    {
        if (visual != null) visual.flipX = spriteFacesRight ? dir < 0 : dir > 0;
    }

    static Transform FindPlayer()
    {
        if (PlayerController.Instance != null) return PlayerController.Instance.transform;
        GameObject p = GameObject.FindWithTag("Player");
        return p != null ? p.transform : null;
    }

    [ContextMenu("Test: gurni bure sada")]
    void TestPush()
    {
        if (!Application.isPlaying || Dead || inSwap || throwRoutine != null) return;
        throwRoutine = StartCoroutine(PushBarrel());
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.2f);
        Gizmos.DrawWireSphere((Vector2)transform.position + GameConfig.I.bossAimOffset, 0.25f); // gde igrac cilja
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(SpawnPoint(-1), 0.2f);
        Gizmos.DrawWireSphere(SpawnPoint(1), 0.2f);
    }
}
