using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Bure koje gorila gura. Kotrlja se niz kose grane, pada na nize spratove i ponekad stane i uspravi se.
///  - kotrlja se: povredi igraca (barrelDamage) i razbije se (barrelBreaksOnHit)
///  - miruje (IsResting): ne povredjuje, igrac ga hvata (PlayerCarry -> PickUp)
///  - bure koje miruje nestane posle barrelRestLifetime sekundi (0 = nikad), pred kraj trepce
///  - vatra (Fire) ga spali
///
/// Kretanje: fizika (gravitacija, padanje, sudari), a dok je na grani skripta drzi brzinu bureta
/// i smer NIZ kosinu (kao u Donkey Kongu: padne na nizu granu i okrene se nizbrdo).
/// Na ravnoj grani (kucica) zadrzava smer koji mu je dala gorila.
///
/// Prefab Barrel (layer "Barrel"):
///  - Rigidbody2D: Dynamic, Gravity Scale 2, Interpolate, Collision Detection Continuous
///  - CircleCollider2D (NIJE trigger). Ako nema Physics Material, skripta stavi svoj bez trenja.
///  - Barrel (ova skripta) na root-u
///  - dete Visual: SpriteRenderer + Animator (parametri Rolling, Resting)
/// Merdevine ignorise: u Collision Matrix-u se Barrel ne sudara sa Ladder.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Barrel : MonoBehaviour, IPickupBarrel
{
    /// <summary>Koliko buradi se trenutno kotrlja (za petlju zvuka). Vraca se na 0 pri ucitavanju scene.</summary>
    public static int RollingCount { get; private set; }

    [Header("Reference")]
    [SerializeField] Animator animator;
    [SerializeField] LayerMask groundMask;            // prazno = layer "Platform"
    [SerializeField] GameObject breakEffectPrefab;    // opciono: krhotine kad udari igraca

    [Header("Kotrljanje")]
    [Tooltip("Ispod ovog nagiba (stepeni) bure zadrzava smer, iznad ide nizbrdo.")]
    [SerializeField] float slopeMinAngle = 0.5f;
    [Tooltip("Koliko brzo bure dostigne svoju brzinu i okrene se kad padne na granu.")]
    [SerializeField] float rollAccel = 18f;
    [Tooltip("Koliko sekundi traje usporavanje pre nego sto stane.")]
    [SerializeField] float stopTime = 0.4f;
    [Tooltip("Ako se zaglavi i skoro ne mrda ovoliko sekundi, samo stane.")]
    [SerializeField] float stuckTime = 1f;
    [Tooltip("Bure koje padne ovoliko ispod ekrana nestaje.")]
    [SerializeField] float offscreenMargin = 3f;

    [Header("Kad miruje")]
    [Tooltip("false = igrac prolazi kroz bure koje miruje (ne zapinje, lakse ga uhvati).")]
    [SerializeField] bool restingBlocksPlayer = false;
    [Tooltip("Koliko sekundi pred nestanak bure trepce.")]
    [SerializeField] float blinkBefore = 2f;

    [Header("Test")]
    [Tooltip("Bure postavljeno rucno u scenu odmah miruje (za test hvatanja u Test_B).")]
    [SerializeField] bool startResting = false;

    // TODO(dogovor): imena Animator parametara (8.10) - za sada dogovorena Rolling / Resting
    [Header("Animator parametri")]
    [SerializeField] string rollingParam = "Rolling";
    [SerializeField] string restingParam = "Resting";

    static PhysicsMaterial2D noFriction;

    Rigidbody2D rb;
    Collider2D col;
    SpriteRenderer[] renderers;
    bool okRolling, okResting;

    bool launched, resting, stopping, gone, counted;

    // spustanje niz merdevine (kao u Donkey Kongu)
    Climbable ladderDown;                       // merdevine niz koje se sada spusta (null = ne)
    readonly System.Collections.Generic.HashSet<Climbable> ladderDecided =
        new System.Collections.Generic.HashSet<Climbable>();
    float prevX;
    bool hasPrevX;

    // propadanje kroz rupu koju je napravio zemljotres
    bool holeDrop;
    float holeTargetY;      // centar bureta kad stigne na granu ispod (NaN = nema grane, pada van ekrana)
    float holeVy;
    int dir = 1;
    float speed, targetSpeed;
    float rollTime, stopTimer, stuckTimer, restTime;

    public bool IsResting { get { return resting && !gone; } }
    public bool IsRolling { get { return launched && !resting && !gone; } }

    float Radius { get { return col != null ? Mathf.Max(0.05f, col.bounds.extents.y) : 0.5f; } }

    // ---- staticki brojac se resetuje pri svakom ucitavanju scene (restart / sledeci nivo) ----

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void InitStatics()
    {
        RollingCount = 0;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        RollingCount = 0;
        WorldEvents.RaiseRollingCountChanged(0);
    }

    // ---------------- zivot bureta ----------------

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        renderers = GetComponentsInChildren<SpriteRenderer>();
        groundMask = WorldUtil.MaskOrLayer(groundMask, "Platform");
        okRolling = WorldUtil.HasParam(animator, rollingParam);
        okResting = WorldUtil.HasParam(animator, restingParam);

        // bez trenja: brzinu drzi skripta, trenje bi samo pravilo trzaje na spojevima grana
        if (col != null && col.sharedMaterial == null && rb.sharedMaterial == null)
        {
            if (noFriction == null) noFriction = new PhysicsMaterial2D("BarrelNoFriction") { friction = 0f, bounciness = 0f };
            col.sharedMaterial = noFriction;
        }
    }

    void Start()
    {
        WorldEvents.RaiseBarrelSpawned();
        if (launched || resting) return;   // gorila je vec pozvala Launch
        if (startResting) Rest();
        else Launch(Random.value < 0.5f ? -1 : 1);
    }

    /// <summary>Gorila gurne bure: direction = -1 levo, 1 desno. Brzina je nasumicna (barrelSpeedMin..Max).</summary>
    public void Launch(int direction)
    {
        var c = GameConfig.I;
        launched = true;
        resting = false;
        stopping = false;
        dir = direction < 0 ? -1 : 1;
        speed = Random.Range(c.barrelSpeedMin, c.barrelSpeedMax);
        targetSpeed = speed;
        rollTime = 0f;
        stuckTimer = 0f;
        rb.constraints = RigidbodyConstraints2D.None;
        rb.SetVel(new Vector2(dir * speed, 0f));
        IgnorePlayer(false);
        SetCounted(true);
        UpdateAnimator();
    }

    void FixedUpdate()
    {
        if (!IsRolling) return;
        var c = GameConfig.I;
        float dt = Time.fixedDeltaTime;
        rollTime += dt;

        if (ladderDown != null) { LadderStep(c, dt); return; }
        if (holeDrop) { HoleStep(dt); return; }
        if (!stopping && TryHoleDrop()) return;

        Vector2 normal;
        bool grounded = CheckGround(out normal);

        // posle barrelMinRollTime ima sansu barrelRestChance po sekundi da uspori i stane (samo na grani)
        if (!stopping && grounded && rollTime >= c.barrelMinRollTime && Random.value < c.barrelRestChance * dt)
        {
            stopping = true;
            stopTimer = 0f;
        }

        if (stopping)
        {
            stopTimer += dt;
            targetSpeed = stopTime > 0f ? Mathf.Lerp(speed, 0f, stopTimer / stopTime) : 0f;
            if (stopTimer >= stopTime && grounded) { Rest(); return; }
        }

        if (!grounded) { hasPrevX = false; return; } // u vazduhu radi samo gravitacija

        // naislo na vrh merdevina? ponekad krene niz njih
        if (!stopping && TryStartLadder(c)) return;

        // na kosini uvek nizbrdo: normala nagnuta udesno = grana se spusta udesno
        if (Vector2.Angle(normal, Vector2.up) > slopeMinAngle) dir = normal.x > 0f ? 1 : -1;

        // menjamo samo brzinu duz grane, ostalo (gravitacija, sudari) radi fizika
        Vector2 tangent = new Vector2(normal.y, -normal.x);
        Vector2 v = rb.GetVel();
        float along = Vector2.Dot(v, tangent);
        float newAlong = Mathf.MoveTowards(along, dir * targetSpeed, rollAccel * dt);
        rb.SetVel(v + tangent * (newAlong - along));
        rb.angularVelocity = -newAlong / Radius * Mathf.Rad2Deg;

        // zaglavilo se (npr. udubljenje izmedju dve kosine) -> samo stane
        if (!stopping && Mathf.Abs(along) < 0.2f)
        {
            stuckTimer += dt;
            if (stuckTimer >= stuckTime) Rest();
        }
        else
        {
            stuckTimer = 0f;
        }
    }

    // ---------------- merdevine ----------------

    bool TryStartLadder(GameConfig c)
    {
        float x = rb.position.x;
        float px = hasPrevX ? prevX : x;
        prevX = x;
        hasPrevX = true;

        float bottom = col != null ? col.bounds.min.y : rb.position.y;
        for (int i = 0; i < Climbable.All.Count; i++)
        {
            Climbable l = Climbable.All[i];
            if (l == null || !l.isActiveAndEnabled || ladderDecided.Contains(l)) continue;
            if (Mathf.Abs(bottom - l.TopY) > 0.4f) continue;           // nije vrh ovih merdevina
            float lx = l.CenterX;
            bool crossed = (px - lx) * (x - lx) <= 0f || Mathf.Abs(x - lx) < 0.05f;
            if (!crossed) continue;

            ladderDecided.Add(l);                                       // svake merdevine samo jednom
            if (Random.value >= c.barrelLadderChance) continue;

            ladderDown = l;
            rb.SetVel(Vector2.zero);
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;                    // prolazi kroz granu ispod sebe
            rb.position = new Vector2(lx, rb.position.y);
            return true;
        }
        return false;
    }

    void LadderStep(GameConfig c, float dt)
    {
        Climbable l = ladderDown;
        if (l == null || !l.isActiveAndEnabled) { EndLadder(); return; } // merdevine nestale -> padne

        float target = l.BottomY + Radius + 0.02f;                      // centar bureta na donjoj grani
        float y = Mathf.MoveTowards(rb.position.y, target, c.barrelLadderSpeed * dt);
        rb.MovePosition(new Vector2(l.CenterX, y));
        if (y <= target + 0.001f) EndLadder();
    }

    void EndLadder()
    {
        ladderDown = null;
        hasPrevX = false;
        rb.bodyType = RigidbodyType2D.Dynamic;
        dir = -dir;                                                     // dole krene na drugu stranu
        rb.SetVel(new Vector2(dir * targetSpeed, 0f));
    }

    // ---------------- rupe od zemljotresa ----------------

    // bure je iznad slomljene grane -> propadne kroz rupu (rupa je uza od bureta, pa ga pustamo kroz susedne grane)
    bool TryHoleDrop()
    {
        if (col == null) return false;
        float x = rb.position.x;
        float bottom = col.bounds.min.y;
        for (int i = 0; i < PlatformSegment.All.Count; i++)
        {
            PlatformSegment s = PlatformSegment.All[i];
            if (s == null || !s.IsBroken) continue;
            Vector2 half = s.HalfSize;
            Vector3 p = s.transform.position;
            if (Mathf.Abs(x - p.x) > half.x * 0.7f) continue;
            float top = p.y + half.y;
            if (bottom < top - 0.15f || bottom > top + 0.35f) continue;

            // nadji granu ispod rupe
            RaycastHit2D hit = Physics2D.Raycast(new Vector2(p.x, p.y - half.y - 0.05f), Vector2.down, 20f, groundMask);
            holeTargetY = hit.collider != null ? hit.point.y + Radius : float.NaN;
            holeDrop = true;
            holeVy = Mathf.Min(0f, rb.GetVel().y);
            rb.angularVelocity = 0f;
            rb.SetVel(Vector2.zero);
            rb.bodyType = RigidbodyType2D.Kinematic;        // prolazi kroz ivice susednih grana
            rb.position = new Vector2(p.x, rb.position.y);
            return true;
        }
        return false;
    }

    void HoleStep(float dt)
    {
        holeVy += Physics2D.gravity.y * rb.gravityScale * dt;
        float y = rb.position.y + holeVy * dt;
        bool landed = !float.IsNaN(holeTargetY) && y <= holeTargetY;
        if (landed) y = holeTargetY;
        rb.MovePosition(new Vector2(rb.position.x, y));
        if (landed) EndHoleDrop(true); // bez grane ispod: pada dalje, Update ga skloni kad izadje iz ekrana
    }

    void EndHoleDrop(bool landed)
    {
        holeDrop = false;
        hasPrevX = false;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.SetVel(new Vector2(dir * targetSpeed, landed ? 0f : holeVy));
    }

    bool CheckGround(out Vector2 normal)
    {
        normal = Vector2.up;
        if (col == null) return false;
        RaycastHit2D hit = Physics2D.Raycast(col.bounds.center, Vector2.down, Radius + 0.15f, groundMask);
        if (hit.collider == null || hit.normal.y < 0.5f) return false;
        normal = hit.normal;
        return true;
    }

    /// <summary>Bure stane i uspravi se.</summary>
    void Rest()
    {
        if (resting || gone) return;
        if (ladderDown != null) EndLadder();
        if (holeDrop) EndHoleDrop(true);
        resting = true;
        stopping = false;
        restTime = 0f;
        rb.SetVel(Vector2.zero);
        rb.angularVelocity = 0f;
        rb.rotation = 0f;
        transform.rotation = Quaternion.identity;
        // stoji uspravno i ne klizi niz kosinu; ako se grana ispod slomi, padne pravo dole
        rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
        if (!restingBlocksPlayer) IgnorePlayer(true);
        SetCounted(false);
        UpdateAnimator();
    }

    void Update()
    {
        if (gone) return;
        if (resting) TickRestLifetime();
        if (!gone && WorldUtil.BelowView(transform.position, offscreenMargin)) Vanish();
    }

    void TickRestLifetime()
    {
        float life = GameConfig.I.barrelRestLifetime;
        if (life <= 0f) return; // 0 = nikad ne nestaje
        restTime += Time.deltaTime;
        float left = life - restTime;
        if (left <= 0f) { Vanish(); return; }
        SetVisible(left > blinkBefore || Mathf.Repeat(left, 0.2f) > 0.1f);
    }

    // ---------------- udarac u igraca ----------------

    void OnCollisionEnter2D(Collision2D c) { TryHitPlayer(c.collider); }
    void OnCollisionStay2D(Collision2D c) { TryHitPlayer(c.collider); }

    void TryHitPlayer(Collider2D other)
    {
        if (!IsRolling || !WorldUtil.IsPlayer(other)) return; // bure koje miruje ne nanosi stetu
        var c = GameConfig.I;
        IDamageable target = other.GetComponentInParent<IDamageable>();
        if (target != null) target.TakeDamage(c.barrelDamage); // PlayerStats sam ignorise dok je igrac neranjiv

        // TODO(dogovor): bure koje udari igraca se razbije (8.8) - iskljucuje se preko barrelBreaksOnHit
        if (c.barrelBreaksOnHit)
        {
            if (breakEffectPrefab != null) Instantiate(breakEffectPrefab, transform.position, Quaternion.identity);
            Vanish();
        }
    }

    // ---------------- API ----------------

    /// <summary>Igrac uhvatio bure (PlayerCarry): bure nestaje iz sveta.</summary>
    public void PickUp()
    {
        if (gone) return;
        Vanish();
    }

    /// <summary>Vatra spali bure. Vraca false ako je bure vec nestalo.</summary>
    public bool Burn()
    {
        if (gone) return false;
        Vanish();
        WorldEvents.RaiseBarrelBurned();
        return true;
    }

    void Vanish()
    {
        gone = true;
        SetCounted(false);
        Destroy(gameObject);
    }

    void OnDisable()
    {
        SetCounted(false);
    }

    // ---------------- pomocno ----------------

    void SetCounted(bool on)
    {
        if (counted == on) return;
        counted = on;
        RollingCount = Mathf.Max(0, RollingCount + (on ? 1 : -1));
        WorldEvents.RaiseRollingCountChanged(RollingCount);
    }

    void IgnorePlayer(bool ignore)
    {
        if (col == null || PlayerController.Instance == null) return;
        foreach (Collider2D pc in PlayerController.Instance.GetComponentsInChildren<Collider2D>())
            Physics2D.IgnoreCollision(col, pc, ignore);
    }

    void UpdateAnimator()
    {
        if (okRolling) animator.SetBool(rollingParam, IsRolling);
        if (okResting) animator.SetBool(restingParam, IsResting);
    }

    void SetVisible(bool on)
    {
        foreach (SpriteRenderer r in renderers) if (r != null) r.enabled = on;
    }
}
