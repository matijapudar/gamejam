using UnityEngine;
using TMPro;

/// <summary>
/// Hvatanje bureta koje je stalo, strelica koja se njise levo-desno i bacanje.
///  - X kad stojis pored bureta koje miruje (IsResting) -> uhvatis ga
///  - dok ga drzis, strelica se stalno njise (mozes da hodas i da se priblizis gorili)
///  - X ponovo -> bure leti u smeru strelice; steta zavisi od udaljenosti do gorile
///  - u zameni mesta: beskonacno buradi, strelica gleda nadole
///
/// Deca Player objekta:
///  - ThrowPoint: tacka iznad glave odakle bure poleti
///  - ArrowPivot: prazan objekat, dete mu je sprite strelice koji gleda NAGORE (pivot na dnu)
///  - CarriedBarrel: sprite bureta iznad glave (pali se dok nosis)
///  - DamagePreview (opciono): TextMeshPro tekst "STETA 32" iznad igraca
/// </summary>
public class PlayerCarry : MonoBehaviour
{
    [SerializeField] PlayerController controller;
    [SerializeField] ThrownBarrel thrownBarrelPrefab;
    [SerializeField] Transform throwPoint;
    [SerializeField] Transform arrowPivot;
    [SerializeField] GameObject carriedVisual;
    [SerializeField] TMP_Text damagePreview;
    [SerializeField] LayerMask barrelMask;
    [SerializeField] Vector2 pickupOffset = new Vector2(0f, 0.4f);
    [SerializeField] string bossTag = "Boss";
    [Tooltip("Velicina strelice za ciljanje (1 = osnovna).")]
    [SerializeField] float arrowScale = 1.4f;

    public bool IsCarrying { get; private set; }
    public bool InfiniteBarrels { get { return swap; } }

    bool swap;
    bool carryBeforeSwap;
    float aimTime;
    float cooldown;
    Transform boss;

    bool Playing { get { return GameManager.Instance == null || (GameManager.Instance.State == GameState.Playing && !GameManager.IntroHold); } }

    void Awake()
    {
        if (controller == null) controller = GetComponent<PlayerController>();
        if (barrelMask.value == 0)
        {
            int l = LayerMask.NameToLayer("Barrel");
            if (l >= 0) barrelMask = 1 << l;
        }
        EnsureArrowSprite();
        RefreshVisuals();
    }

    /// <summary>
    /// Strelica u sceni nema vidljiv sprite, pa je ovde nacrtamo u kodu:
    /// zuta strelica koja gleda NAGORE, pivot na dnu (tako je njise ArrowPivot).
    /// </summary>
    void EnsureArrowSprite()
    {
        if (arrowPivot == null) return;
        SpriteRenderer sr = arrowPivot.GetComponentInChildren<SpriteRenderer>(true);
        if (sr == null)
        {
            GameObject go = new GameObject("Arrow");
            go.transform.SetParent(arrowPivot, false);
            sr = go.AddComponent<SpriteRenderer>();
            sr.color = new Color(1f, 0.9f, 0.2f, 1f);
            sr.sortingOrder = 10;
        }

        const int w = 15, h = 40, head = 12, shaft = 5;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color clear = new Color(0f, 0f, 0f, 0f);
        int mid = w / 2;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool on;
                if (y < h - head) on = Mathf.Abs(x - mid) <= shaft / 2;          // drska
                else on = Mathf.Abs(x - mid) <= (h - 1 - y) * mid / (head - 1); // vrh (trougao)
                tex.SetPixel(x, y, on ? Color.white : clear);
            }
        }
        tex.Apply();

        sr.sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 32f);
        sr.drawMode = SpriteDrawMode.Simple;
        sr.transform.localPosition = Vector3.zero;
        sr.transform.localRotation = Quaternion.identity;
        sr.transform.localScale = Vector3.one * arrowScale;
    }

    void Update()
    {
        if (!Playing) return;
        if (cooldown > 0f) cooldown -= Time.deltaTime;

        if (IsCarrying)
        {
            aimTime += Time.deltaTime;
            UpdateArrow();
        }

        if (InputReader.ActionPressed)
        {
            if (IsCarrying) TryThrow();
            else TryPickup();
        }
    }

    /// <summary>Trenutni ugao strelice u stepenima (90 = gore, -90 = dole).</summary>
    public float AimAngle
    {
        get
        {
            var c = GameConfig.I;
            float baseAngle = swap ? -90f : 90f;
            return baseAngle + Mathf.Sin(aimTime * c.aimSwingSpeed) * c.aimSwingAngle;
        }
    }

    Vector3 ThrowOrigin { get { return throwPoint != null ? throwPoint.position : transform.position + Vector3.up; } }

    void UpdateArrow()
    {
        if (arrowPivot != null) arrowPivot.rotation = Quaternion.Euler(0f, 0f, AimAngle - 90f);
        if (damagePreview != null) damagePreview.text = "DAMAGE " + ComputeDamage(ThrowOrigin);
    }

    void TryPickup()
    {
        if (controller != null && (controller.IsClimbing || !controller.IsGrounded)) return;
        var c = GameConfig.I;
        Vector2 center = (Vector2)transform.position + pickupOffset;
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, c.pickupRadius, barrelMask);
        foreach (Collider2D h in hits)
        {
            IPickupBarrel b = h.GetComponentInParent<IPickupBarrel>();
            if (b == null || !b.IsResting) continue;
            b.PickUp();
            IsCarrying = true;
            aimTime = Random.Range(0f, 10f); // da strelica ne krece uvek sa iste strane
            cooldown = 0.15f;
            RefreshVisuals();
            UpdateArrow();
            GameEvents.RaiseBarrelPicked();
            return;
        }
    }

    void TryThrow()
    {
        if (cooldown > 0f) return;
        var c = GameConfig.I;
        if (thrownBarrelPrefab == null)
        {
            Debug.LogWarning("PlayerCarry: nije podesen Thrown Barrel Prefab.");
            return;
        }

        Vector3 origin = ThrowOrigin;
        float a = AimAngle * Mathf.Deg2Rad;
        Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        int dmg = ComputeDamage(origin);

        ThrownBarrel tb = Instantiate(thrownBarrelPrefab, origin, Quaternion.identity);
        tb.Launch(dir * c.thrownSpeed, dmg);

        if (!swap)
        {
            IsCarrying = false;
            RefreshVisuals();
        }
        cooldown = swap ? c.swapThrowCooldown : 0.15f;
        GameEvents.RaiseBarrelThrown();
    }

    /// <summary>Steta koju bi bure nanelo bacanjem sa ove pozicije (blize gorili = vise).</summary>
    public int ComputeDamage(Vector3 from)
    {
        var c = GameConfig.I;
        if (boss == null)
        {
            GameObject go = GameObject.FindWithTag(bossTag);
            if (go != null) boss = go.transform;
        }
        if (boss == null) return c.damageMin;
        Vector2 target = (Vector2)boss.position + c.bossAimOffset;
        return c.DamageFromDistance(Vector2.Distance(from, target));
    }

    /// <summary>Zove PlayerController.EnterSwap/ExitSwap.</summary>
    public void SetSwapMode(bool on)
    {
        if (on)
        {
            carryBeforeSwap = IsCarrying;
            swap = true;
            IsCarrying = true;
            aimTime = 0f;
            cooldown = 0.3f;
        }
        else
        {
            swap = false;
            IsCarrying = carryBeforeSwap;
        }
        RefreshVisuals();
        if (IsCarrying) UpdateArrow();
    }

    /// <summary>Ako treba da izgubi bure (npr. novi efekat), pozovi ovo.</summary>
    public void DropCarried()
    {
        if (swap) return;
        IsCarrying = false;
        RefreshVisuals();
    }

    void RefreshVisuals()
    {
        if (carriedVisual != null) carriedVisual.SetActive(IsCarrying);
        if (arrowPivot != null) arrowPivot.gameObject.SetActive(IsCarrying);
        if (damagePreview != null) damagePreview.gameObject.SetActive(IsCarrying);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere((Vector2)transform.position + pickupOffset, GameConfig.I.pickupRadius);
    }
}
