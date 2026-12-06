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

    readonly List<Climbable> laddersInRange = new List<Climbable>();
    Climbable ladder;          // merdevine na kojima smo sada (null = ne penjemo se)

    bool swapMode;
    Vector3 swapReturnPos;
    Vector3 spawnPos;

    [Header("Respawn")]
    [Tooltip("Ako je igrac pao ispod ove visine, respawn ga vraca na start.")]
    [SerializeField] float killY = -20f;

    public bool IsGrounded { get; private set; }
    public bool IsClimbing { get { return ladder != null; } }
    public bool InSwap { get { return swapMode; } }
    public float MoveX { get; private set; }
    public float ClimbInput { get; private set; }
    public int Facing { get; private set; }

    float Feet { get { return groundCheck != null ? groundCheck.position.y : transform.position.y; } }
    bool CanAct { get { return GameManager.Instance == null || GameManager.Instance.State == GameState.Playing; } }

    void Awake()
    {
        Instance = this;
        Facing = 1;
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        baseGravity = rb.gravityScale > 0f ? rb.gravityScale : 3f;
        platformLayer = LayerMask.NameToLayer(platformLayerName);
        if (carry == null) carry = GetComponent<PlayerCarry>();
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        if (groundMask.value == 0 && platformLayer >= 0) groundMask = 1 << platformLayer;
        spawnPos = transform.position;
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
            rb.SetVel(v);
        }
    }

    bool CheckGround()
    {
        if (jumpLock > 0f || groundCheck == null) return false;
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
        GameEvents.RaiseJumped();
    }

    // ---------------- penjanje ----------------

    void StartClimb(Climbable l)
    {
        ladder = l;
        IsGrounded = false;
        rb.gravityScale = 0f;
        rb.SetVel(Vector2.zero);
        rb.position = new Vector2(l.CenterX, rb.position.y);
        SetPlatformCollision(false);
        GameEvents.RaiseClimbStarted();
    }

    void ClimbStep(GameConfig cfg)
    {
        float input = CanAct ? ClimbInput : 0f;
        rb.gravityScale = 0f;
        rb.position = new Vector2(ladder.CenterX, rb.position.y);
        rb.SetVel(new Vector2(0f, input * cfg.climbSpeed));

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
        rb.gravityScale = baseGravity;
        rb.SetVel(Vector2.zero);
        jumpLock = 0.05f;
        SetPlatformCollision(true);
    }

    /// <summary>Zove Climbable kad merdevine nestanu (efekat Dev B).</summary>
    public void NotifyLadderGone(Climbable l)
    {
        laddersInRange.Remove(l);
        if (ladder == l) StopClimb();
    }

    Climbable NearestLadder()
    {
        Climbable best = null;
        float bestDx = float.MaxValue;
        for (int i = laddersInRange.Count - 1; i >= 0; i--)
        {
            Climbable l = laddersInRange[i];
            if (l == null || !l.isActiveAndEnabled) { laddersInRange.RemoveAt(i); continue; }
            float dx = Mathf.Abs(l.CenterX - transform.position.x);
            if (dx < bestDx) { bestDx = dx; best = l; }
        }
        return best;
    }

    void SetPlatformCollision(bool on)
    {
        if (platformLayer < 0) return;
        Physics2D.IgnoreLayerCollision(gameObject.layer, platformLayer, !on);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        Climbable c = other.GetComponent<Climbable>();
        if (c != null && !laddersInRange.Contains(c)) laddersInRange.Add(c);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        Climbable c = other.GetComponent<Climbable>();
        if (c == null) return;
        laddersInRange.Remove(c);
        if (ladder == c) StopClimb();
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
    public void ExitSwap()
    {
        if (!swapMode) return;
        swapMode = false;
        Teleport(swapReturnPos);
        if (carry != null) carry.SetSwapMode(false);
    }

    /// <summary>Zove GameManager pre respawna: igrac ostaje gde je pao (ili ide na start ako je pao sa mape).</summary>
    public void PrepareRespawn()
    {
        StopClimb();
        if (swapMode) ExitSwap();
        if (transform.position.y < killY) Teleport(spawnPos);
        else { rb.SetVel(Vector2.zero); jumpLock = 0.05f; }
    }

    void Teleport(Vector3 pos)
    {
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
