using UnityEngine;

/// <summary>
/// HP gorile. Implementira IDamageable: ThrownBarrel (Dev A) SAM zove TakeDamage, pa tek onda RaiseBossHit.
/// Zato ovde NEMA pretplate na GameEvents.BossHit (bila bi dupla steta).
///  - HP = bossMaxHealth + (Level - 1) * bossHealthPerLevel
///  - u Start i posle svakog udarca: GameEvents.RaiseBossHealthChanged(hp, max)
///  - na udarac trepce crveno i pusti Animator "Hit" (+ malo tresenje kamere)
///  - na 0 HP: Animator "Dead" i JEDNOM GameEvents.RaiseBossDied(); GorillaController prestaje da baca
/// Na root objektu gorile, zajedno sa GorillaController.
/// </summary>
public class GorillaHealth : MonoBehaviour, IDamageable
{
    [SerializeField] Animator animator;
    [SerializeField] SpriteRenderer[] renderers;      // prazno = svi sprite-ovi u deci
    [SerializeField] Color hitColor = new Color(1f, 0.35f, 0.35f);
    [SerializeField] float hitFlashTime = 0.3f;

    [Header("Tresenje kamere (0 = bez)")]
    [SerializeField] float hitShake = 0.06f;
    [SerializeField] float deathShake = 0.25f;

    // TODO(dogovor): imena Animator parametara (8.10) - za sada dogovorena Hit / Dead
    [Header("Animator parametri")]
    [SerializeField] string hitParam = "Hit";
    [SerializeField] string deadParam = "Dead";

    public int Health { get; private set; }
    public int MaxHealth { get; private set; }
    public bool IsDead { get; private set; }

    Color[] baseColors;
    float flash;
    bool okHit, okDead;

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<SpriteRenderer>();
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i] != null ? renderers[i].color : Color.white;
        okHit = WorldUtil.HasParam(animator, hitParam);
        okDead = WorldUtil.HasParam(animator, deadParam);

        var c = GameConfig.I;
        int level = Mathf.Max(1, GameManager.Level); // u test sceni bez GameManager-a Level je 0
        MaxHealth = Mathf.Max(1, c.bossMaxHealth + (level - 1) * c.bossHealthPerLevel);
        Health = MaxHealth;
    }

    void Start()
    {
        GameEvents.RaiseBossHealthChanged(Health, MaxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (IsDead || amount <= 0) return;
        Health = Mathf.Max(0, Health - amount);
        flash = hitFlashTime;
        if (okHit) animator.SetTrigger(hitParam);
        GameEvents.RaiseBossHealthChanged(Health, MaxHealth);

        if (Health <= 0) Die();
        else Shake(hitShake, 0.15f);
    }

    void Die()
    {
        IsDead = true;
        flash = 0f;
        Tint(false);
        if (okDead) animator.SetBool(deadParam, true);
        // TODO(dogovor): princeza (8.2) - sada GameManager proglasava pobedu 1.8 s posle BossDied
        GameEvents.RaiseBossDied();  // prvo event (EffectManager prekine efekat), pa tresenje
        Shake(deathShake, 0.5f);
    }

    void Update()
    {
        if (flash <= 0f) return;
        flash -= Time.deltaTime;
        Tint(flash > 0f && Mathf.Repeat(flash, 0.1f) > 0.05f);
    }

    void Tint(bool on)
    {
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].color = on ? hitColor : baseColors[i];
    }

    void Shake(float strength, float duration)
    {
        if (strength <= 0f) return;
        CameraFX fx = CameraFX.Get();
        if (fx != null) fx.Shake(strength, duration);
    }

    [ContextMenu("Test: -25 HP")]
    void TestHit() { TakeDamage(25); }

    [ContextMenu("Test: ubij gorilu")]
    void TestKill() { TakeDamage(Health); }
}
