using UnityEngine;

/// <summary>
/// Zdravlje i glad igraca. Implementira IDamageable, pa Dev B iz bureta samo zove:
///   other.GetComponentInParent&lt;IDamageable&gt;().TakeDamage(GameConfig.I.barrelDamage);
/// Glad stalno opada; kad je 0, igrac gubi zdravlje. Pecurka zove Eat().
/// </summary>
public class PlayerStats : MonoBehaviour, IDamageable
{
    [SerializeField] SpriteRenderer visual; // trepce dok je igrac neranjiv

    public int Health { get; private set; }
    public float Hunger { get; private set; }
    public bool IsDead { get; private set; }
    public bool IsInvulnerable { get { return invuln > 0f; } }

    float invuln;
    float hungerTimer;
    float starveTimer;

    bool Playing { get { return GameManager.Instance == null || GameManager.Instance.State == GameState.Playing; } }

    void Awake()
    {
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        var c = GameConfig.I;
        Health = c.maxHealth;
        Hunger = c.maxHunger;
    }

    void Start()
    {
        var c = GameConfig.I;
        GameEvents.RaisePlayerHealthChanged(Health, c.maxHealth);
        GameEvents.RaiseHungerChanged(Hunger, c.maxHunger);
    }

    void Update()
    {
        if (IsDead || !Playing) return;
        var c = GameConfig.I;

        // treptanje dok je neranjiv
        if (invuln > 0f)
        {
            invuln -= Time.deltaTime;
            if (visual != null) visual.enabled = invuln <= 0f || Mathf.Repeat(invuln, 0.12f) > 0.06f;
        }
        else if (visual != null && !visual.enabled)
        {
            visual.enabled = true;
        }

        // glad opada
        hungerTimer += Time.deltaTime;
        if (hungerTimer >= c.hungerDrainInterval)
        {
            hungerTimer -= c.hungerDrainInterval;
            SetHunger(Hunger - c.hungerDrainAmount);
        }

        // gladovanje skida zdravlje
        if (Hunger <= 0f)
        {
            starveTimer += Time.deltaTime;
            if (starveTimer >= c.starveInterval)
            {
                starveTimer -= c.starveInterval;
                ApplyDamage(c.starveDamage, false);
            }
        }
        else
        {
            starveTimer = 0f;
        }
    }

    /// <summary>Steta od bureta / gorile. Ne radi dok je igrac neranjiv.</summary>
    public void TakeDamage(int amount)
    {
        if (IsDead || invuln > 0f) return;
        ApplyDamage(amount, true);
    }

    void ApplyDamage(int amount, bool startInvuln)
    {
        if (IsDead || amount <= 0) return;
        var c = GameConfig.I;
        Health = Mathf.Max(0, Health - amount);
        if (startInvuln) invuln = c.invulnTime;
        GameEvents.RaisePlayerHurt(amount);
        GameEvents.RaisePlayerHealthChanged(Health, c.maxHealth);
        if (Health <= 0)
        {
            IsDead = true;
            if (visual != null) visual.enabled = true;
            GameEvents.RaisePlayerDied();
        }
    }

    /// <summary>Respawn posle placenog CONTINUE: puno zdravlje i glad, kratka neranjivost.</summary>
    public void Revive()
    {
        var c = GameConfig.I;
        IsDead = false;
        Health = c.maxHealth;
        Hunger = c.maxHunger;
        hungerTimer = 0f;
        starveTimer = 0f;
        invuln = c.respawnInvulnTime;
        if (visual != null) visual.enabled = true;
        GameEvents.RaisePlayerHealthChanged(Health, c.maxHealth);
        GameEvents.RaiseHungerChanged(Hunger, c.maxHunger);
    }

    /// <summary>Odmah ubij igraca (npr. pao ispod mape).</summary>
    public void Kill()
    {
        if (IsDead) return;
        ApplyDamage(Mathf.Max(1, Health), false);
    }

    public void Heal(int amount)
    {
        if (IsDead) return;
        var c = GameConfig.I;
        Health = Mathf.Min(c.maxHealth, Health + amount);
        GameEvents.RaisePlayerHealthChanged(Health, c.maxHealth);
    }

    public void Eat(float amount)
    {
        SetHunger(Hunger + amount);
    }

    void SetHunger(float value)
    {
        var c = GameConfig.I;
        float old = Hunger;
        Hunger = Mathf.Clamp(value, 0f, c.maxHunger);
        GameEvents.RaiseHungerChanged(Hunger, c.maxHunger);
        if (old > c.hungryWarning && Hunger <= c.hungryWarning) GameEvents.RaiseToast("You are hungry! Eat a mushroom");
    }
}
