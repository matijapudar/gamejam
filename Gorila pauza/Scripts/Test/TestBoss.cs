using UnityEngine;

/// <summary>
/// SAMO ZA TESTIRANJE (Dev A) dok Dev B ne zavrsi pravu gorilu.
/// Stavi na objekat sa tagom "Boss", layerom "Boss" i Collider2D (moze trigger).
/// Prima stetu od bacenog bureta, salje BossHealthChanged / BossDied kao prava gorila.
/// Obrisi kad stigne Dev B-ov GorillaHealth.
/// </summary>
public class TestBoss : MonoBehaviour, IDamageable
{
    [SerializeField] SpriteRenderer visual;
    int hp, max;
    float flash;

    void Start()
    {
        var c = GameConfig.I;
        max = c.bossMaxHealth + (GameManager.Level - 1) * c.bossHealthPerLevel;
        hp = max;
        GameEvents.RaiseBossHealthChanged(hp, max);
    }

    public void TakeDamage(int amount)
    {
        if (hp <= 0) return;
        hp = Mathf.Max(0, hp - amount);
        flash = 0.25f;
        Debug.Log("TestBoss: -" + amount + " (ostalo " + hp + ")");
        GameEvents.RaiseBossHealthChanged(hp, max);
        if (hp <= 0) GameEvents.RaiseBossDied();
    }

    void Update()
    {
        if (visual == null) return;
        if (flash > 0f) { flash -= Time.deltaTime; visual.color = Mathf.Repeat(flash, 0.1f) > 0.05f ? Color.white : Color.red; }
        else visual.color = Color.white;
    }
}
