using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kretanje igraca: hod po kosim granama, skok, penjanje, Launch (odskok) i zamena mesta.
///
/// Podesavanje (Player objekat, tag "Player", layer "Player"):
///  - Rigidbody2D: Dynamic, Gravity Scale ~3, Freeze Rotation Z, Interpolate, Collision Detection Continuous
///  - CapsuleCollider2D (ili Box) sa Physics Material 2D gde je Friction = 0
///  - dete "GroundCheck" tacno ispod stopala
///  - Ground Mask = layer "Platform"
/// Merdevine/lijane su objekti sa skriptom Climbable (BoxCollider2D trigger).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour, ISwapParticipant
{
    public static PlayerController Instance { get; private set; }

    [Header("Reference")]
    [SerializeField] Transform groundCheck;
    [SerializeField] Vector2 groundCheckSize = new Vector2(0.45f, 0.08f);
    [SerializeField] LayerMask groundMask;
    [SerializeField] SpriteRenderer visual;      // sprite koji se okrece levo/desno
    [SerializeField] PlayerCarry carry;

    [Header("Penjanje")]
    [Tooltip("Ime layera platformi. Dok se penjes, igrac prolazi kroz njih.")]
    [SerializeField] string platformLayerName = "Platform";

    Rigidbody2D rb;
    float baseGravity;
    float jumpLock;            // kratko posle skoka ne proveravamo tlo
    bool wasGrounded;
    int platformLayer = -1;
    Vector2 groundNormal = Vector2.up;

    Collider2D bodyCol;
    Climbable ladder;          // merdevine na kojima smo sada (null = ne penjemo se)

    bool swapMode;

    // skok: glava prolazi kroz sprat iznad, ali na njega ne moze da se doskoci
    // (na gornji sprat se ide samo merdevinama)
    bool jumpPassThrough;
    float jumpFloorY;
    const float JumpLandTolerance = 0.3f;
    Vector3 swapReturnPos;

    public bool IsGrounded { get; private set; }
    public bool IsClimbing { get { return ladder != null; } }
    public bool InSwap { get { return swapMode; } }
    public float MoveX { get; private set; }
    public float ClimbInput { get; private set; }
    public int Facing { get; private set; }

    float Feet { get { return groundCheck != null ? groundCheck.position.y : transform.position.y; } }
    bool CanAct { get { return GameManager.Instance == null || (GameManager.Instance.State == GameState.Playing && !GameManager.IntroHold); } }

    Vector3 spawnPos;   // pocetna tacka (respawn ako je igrac pao sa mape)

    void Awake()
    {
        Instance = this;
        spawnPos = transform.position;
        Facing = 1;
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        baseGravity = rb.gravityScale > 0f ? rb.gravityScale : 3f;
        platformLayer = LayerMask.NameToLayer(platformLayerName);
        if (carry == null) carry = GetComponent<PlayerCarry>();
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        if (groundMask.value == 0 && platformLayer >= 0) groundMask = 1 << platformLayer;
    }

    void OnDestroy()
    {
        SetPlatformCollision(true);
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (!CanAct) { MoveX = 0f; ClimbInput = 0f; return; }

        MoveX = InputReader.MoveX;
        ClimbInput = InputReader.MoveY;
        if (MoveX != 0f && !IsClimbing)
        {
            Facing = MoveX > 0f ? 1 : -1;
            if (visual != null) visual.flipX = Facing < 0;
        }

        if (swapMode) return; // u zameni samo hodas i bacas

        if (IsClimbing)
        {
            if (InputReader.JumpPressed) StopClimb(); // skok = pusti merdevine
            return;
        }

        // pocetak penjanja
        Climbable near = NearestLadder();
        if (near != null)
        {
            if (ClimbInput > 0.5f && Feet < near.TopY - 0.1f) { StartClimb(near); return; }
            if (ClimbInput < -0.5f && IsGrounded && Feet > near.BottomY + 0.15f) { StartClimb(near); return; }
        }

        if (InputReader.JumpPressed && IsGrounded) Jump();
    }

    void FixedUpdate()
    {
        var cfg = GameConfig.I;
        if (jumpLock > 0f) jumpLock -= Time.fixedDeltaTime;

        if (IsClimbing) { ClimbStep(cfg); return; }

        // pao ispod mape (npr. kroz rupu na donjem spratu) -> umire
        if (WorldUtil.BelowView(transform.position, 0.5f))
        {
            PlayerStats ps = GetComponent<PlayerStats>();
            if (ps != null && !ps.IsDead) ps.Kill();
            rb.SetVel(Vector2.zero);
            rb.bodyType = RigidbodyType2D.Kinematic;   // ne pada dalje u beskraj
            return;
        }

        // u padu, kad se spustimo blizu visine odakle smo skocili i telo vise nije
        // u spratu iznad, platforme opet drze igraca (inace bi ga sprat iznad "zakacio")
        if (jumpPassThrough && rb.GetVel().y <= 0f && Feet <= jumpFloorY + JumpLandTolerance)
        {
            if (!BodyInsidePlatform() || Feet <= jumpFloorY - 0.15f) EndJumpPassThrough();
        }

        // stoji iznad rupe od zemljotresa -> propadne na sprat ispod
        if (!jumpPassThrough) TryHoleFall();

        IsGrounded = CheckGround();
        wasGrounded = IsGrounded;


        float input = CanAct ? MoveX : 0f;
        float speed = (carry != null && carry.IsCarrying) ? cfg.carrySpeed : cfg.moveSpeed;

        if (IsGrounded)
        {
            // po kosini idemo duz tangente, bez gravitacije (da ne klizimo nizbrdo)
            rb.gravityScale = 0f;
            Vector2 tangent = new Vector2(groundNormal.y, -groundNormal.x);
            rb.SetVel(tangent * input * speed - groundNormal * 0.5f);
        }
        else
        {
            rb.gravityScale = baseGravity;
            Vector2 v = rb.GetVel();
            v.x = input * speed;
            if (jumpPassThrough) v.y += Physics2D.gravity.y * baseGravity * Time.fixedDeltaTime; // Kinematic nema gravitaciju
            rb.SetVel(v);
        }
    }

    bool CheckGround()
    {
        if (jumpLock > 0f || groundCheck == null) return false;
        if (jumpPassThrough) return false; // u skoku ne stojimo na spratu iznad
        // dok letimo nagore kroz platformu, ne racuna se kao tlo
        if (!wasGrounded && rb.GetVel().y > 0.1f) return false;

        Collider2D hit = Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundMask);
        if (hit == null) return false;

        RaycastHit2D ray = Physics2D.Raycast((Vector2)groundCheck.position + Vector2.up * 0.1f, Vector2.down, 0.4f, groundMask);
        groundNormal = (ray.collider != null && ray.normal.y > 0.5f) ? ray.normal : Vector2.up;
        return true;
    }

    void Jump()
    {
        rb.gravityScale = baseGravity;
        Vector2 v = rb.GetVel();
        v.y = GameConfig.I.jumpVelocity;
        rb.SetVel(v);
        jumpLock = 0.15f;
        IsGrounded = false;
        wasGrounded = false;
        jumpFloorY = Feet;
        jumpPassThrough = true;
        // u skoku je telo Kinematic (kao na merdevinama): grane ga ne mogu zakaciti,
        // a gravitaciju racunamo sami u FixedUpdate
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.SetVel(v);
        GameEvents.RaiseJumped();
    }

    // Rupa (slomljena grana) je jedva sira od igraca, pa bi ga susedne grane zadrzale.
    // Zato kroz rupu pada isto kao u skoku (Kinematic), dok ne stigne na sprat ispod.
    void TryHoleFall()
    {
        float x = rb.position.x;
        float feet = Feet;
        for (int i = 0; i < PlatformSegment.All.Count; i++)
        {
            PlatformSegment s = PlatformSegment.All[i];
            if (s == null || !s.IsBroken) continue;
            Vector2 half = s.HalfSize;
            Vector3 p = s.transform.position;
            if (Mathf.Abs(x - p.x) > half.x * 0.6f) continue;
            float top = p.y + half.y;
            if (feet < top - 0.2f || feet > top + 0.25f) continue;

            RaycastHit2D hit = Physics2D.Raycast(new Vector2(p.x, p.y - half.y - 0.05f), Vector2.down, 20f, groundMask);
            jumpFloorY = hit.collider != null ? hit.point.y : -1000f;   // sprat na koji ce pasti
            jumpPassThrough = true;
            jumpLock = 0.1f;
            IsGrounded = false;
            wasGrounded = false;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = baseGravity;
            rb.position = new Vector2(p.x, rb.position.y);
            rb.SetVel(new Vector2(0f, Mathf.Min(0f, rb.GetVel().y)));
            return;
        }
    }

    /// <summary>Da li se telo igraca (bez stopala) preklapa sa nekom platformom.</summary>
    bool BodyInsidePlatform()
    {
        Collider2D col = bodyCol != null ? bodyCol : (bodyCol = GetComponent<Collider2D>());
        if (col == null) return false;
        Bounds b = col.bounds;
        float bottom = b.min.y + 0.12f; // tlo ispod stopala se ne racuna
        float top = b.max.y + 0.02f;
        if (top <= bottom) return false;
        Vector2 center = new Vector2(b.center.x, (bottom + top) * 0.5f);
        Vector2 size = new Vector2(b.size.x * 0.9f, top - bottom);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, groundMask);
        foreach (Collider2D h in hits)
            if (h != null && !h.isTrigger) return true;
        return false;
    }

    void EndJumpPassThrough()
    {
        if (!jumpPassThrough) return;
        jumpPassThrough = false;
        if (IsClimbing) return;
        Vector2 v = rb.GetVel();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = baseGravity;
        rb.SetVel(v);
    }

    // ---------------- penjanje ----------------

    void StartClimb(Climbable l)
    {
        jumpPassThrough = false; // penjanje samo upravlja sudaranjem sa platformama
        ladder = l;
        IsGrounded = false;
        rb.gravityScale = 0f;
        rb.SetVel(Vector2.zero);
        rb.position = new Vector2(l.CenterX, rb.position.y);
        rb.bodyType = RigidbodyType2D.Kinematic;   // na merdevinama nas grane ne mogu zakociti
        SetPlatformCollision(false);
        GameEvents.RaiseClimbStarted();
    }

    void ClimbStep(GameConfig cfg)
    {
        float input = CanAct ? ClimbInput : 0f;
        rb.gravityScale = 0f;
        // pomeramo direktno po poziciji (ne preko brzine) da nas grane ne mogu zakociti
        rb.SetVel(Vector2.zero);
        // MovePosition (ne rb.position): Kinematic telo se tako glatko interpolira izmedju fizickih koraka
        rb.MovePosition(new Vector2(ladder.CenterX, rb.position.y + input * cfg.climbSpeed * Time.fixedDeltaTime));

        if (input > 0f && Feet >= ladder.TopY + 0.05f)
        {
            StopClimb(); // izasli smo na gornju platformu
        }
        else if (input < 0f && Feet <= ladder.BottomY + 0.02f)
        {
            float lift = ladder.BottomY + 0.02f - Feet;
            rb.position += new Vector2(0f, lift);
            StopClimb(); // sisli smo dole
        }
    }

    void StopClimb()
    {
        if (ladder == null) return;
        ladder = null;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = baseGravity;
        rb.SetVel(Vector2.zero);
        jumpLock = 0.05f;
        SetPlatformCollision(true);
    }

    /// <summary>Zove Climbable kad merdevine nestanu (efekat Dev B).</summary>
    public void NotifyLadderGone(Climbable l)
    {
        if (ladder == l) StopClimb();
    }

    Climbable NearestLadder()
    {
        // ne oslanjamo se na trigger dogadjaje (nepouzdani su kad se menja sudaranje sa platformama),
        // nego svaki put proveravamo da li se igrac preklapa sa zonom merdevina
        Collider2D col = bodyCol != null ? bodyCol : (bodyCol = GetComponent<Collider2D>());
        Bounds pb = col.bounds;
        Climbable best = null;
        float bestDx = float.MaxValue;
        for (int i = 0; i < Climbable.All.Count; i++)
        {
            Climbable l = Climbable.All[i];
            if (l == null || !l.isActiveAndEnabled) continue;
            if (!pb.Intersects(l.ZoneBounds)) continue;
            float dx = Mathf.Abs(l.CenterX - transform.position.x);
            if (dx < bestDx) { bestDx = dx; best = l; }
        }
        return best;
    }

    void SetPlatformCollision(bool on)
    {
        if (platformLayer < 0) return;
        Physics2D.IgnoreLayerCollision(gameObject.layer, platformLayer, !on);
        LayerMask ex = on ? (LayerMask)0 : (LayerMask)(1 << platformLayer);
        rb.excludeLayers = ex;   // vazi za SVE kolajdere na igracu
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.excludeLayers = ex;
    }

    // ---------------- API za ostale (ugovor) ----------------

    /// <summary>Izbaci igraca zadatom brzinom (trampolina, eksplozija...).</summary>
    public void Launch(Vector2 velocity)
    {
        StopClimb();
        rb.gravityScale = baseGravity;
        rb.SetVel(velocity);
        jumpLock = 0.2f;
        IsGrounded = false;
        wasGrounded = false;
        GameEvents.RaiseBounced();
    }

    /// <summary>Zamena mesta (zove SwapEffect, Dev B): igrac ide na gorilino mesto.</summary>
    public void EnterSwap(Vector3 position)
    {
        StopClimb();
        swapReturnPos = transform.position;
        swapMode = true;
        Teleport(position);
        if (carry != null) carry.SetSwapMode(true);
    }

    /// <summary>Kraj zamene: igrac se vraca tamo gde je bio.</summary>
    /// <summary>Zove GameManager pre respawna (CONTINUE?): igrac ostaje gde je pao, ili ide na start ako je pao sa mape.</summary>
    public void PrepareRespawn()
    {
        StopClimb();
        if (swapMode) ExitSwap();
        jumpPassThrough = false;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = baseGravity;
        if (WorldUtil.BelowView(transform.position, 0f)) Teleport(spawnPos);
        else { rb.SetVel(Vector2.zero); jumpLock = 0.05f; }
    }

    public void ExitSwap()
    {
        if (!swapMode) return;
        swapMode = false;
        Teleport(swapReturnPos);
        if (carry != null) carry.SetSwapMode(false);
    }

    void Teleport(Vector3 pos)
    {
        EndJumpPassThrough();
        rb.position = pos;
        transform.position = pos;
        rb.SetVel(Vector2.zero);
        jumpLock = 0.05f;
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
    }
}
