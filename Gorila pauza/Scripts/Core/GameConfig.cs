using UnityEngine;

/// <summary>
/// Svi brojevi u igri na jednom mestu. Napravi asset:
///   desni klik u Project -> Create -> Gorila -> Game Config
///   i sacuvaj ga kao  Assets/_Project/Resources/GameConfig.asset
/// Skripte ga same ucitaju preko GameConfig.I, nista ne treba prevlaciti u Inspector.
/// </summary>
[CreateAssetMenu(fileName = "GameConfig", menuName = "Gorila/Game Config")]
public class GameConfig : ScriptableObject
{
    static GameConfig instance;

    public static GameConfig I
    {
        get
        {
            if (instance == null)
            {
                instance = Resources.Load<GameConfig>("GameConfig");
                if (instance == null)
                {
                    Debug.LogWarning("GameConfig nije nadjen u Resources/GameConfig.asset - koristim podrazumevane vrednosti.");
                    instance = CreateInstance<GameConfig>();
                }
            }
            return instance;
        }
    }

    [Header("Igrac - kretanje")]
    public float moveSpeed = 3f;
    public float carrySpeed = 2.2f;        // sporiji dok nosi bure
    public float jumpVelocity = 7f;
    public float climbSpeed = 2.5f;

    [Header("Igrac - zdravlje i glad")]
    public int maxHealth = 100;
    public float invulnTime = 1f;          // neranjivost posle udarca (s)
    public float maxHunger = 100f;
    public float hungerDrainAmount = 5f;   // koliko gladi padne...
    public float hungerDrainInterval = 2f; // ...na svakih toliko sekundi
    public int starveDamage = 3;           // steta kad je glad 0...
    public float starveInterval = 1f;      // ...na svakih toliko sekundi
    public float hungryWarning = 25f;      // ispod ovoga poruka "Gladan si!"

    [Header("Pecurke")]
    public float mushroomHunger = 45f;
    public float mushroomPickupRadius = 0.6f;

    [Header("Bure - hvatanje i bacanje")]
    public float pickupRadius = 0.7f;
    public float thrownSpeed = 12f;
    public float thrownGravityScale = 0.6f;
    public float thrownLifetime = 3f;
    public float swapThrowCooldown = 0.3f; // u zameni mesta: razmak izmedju bacanja

    [Header("Ciljanje (strelica)")]
    public float aimSwingAngle = 77f;      // stepeni levo/desno od vertikale
    public float aimSwingSpeed = 5f;       // brzina njihanja

    [Header("Steta po gorili: base - udaljenost * perUnit, ograniceno na [min, max]")]
    public float damageBase = 46f;
    public float damagePerUnit = 1.3f;
    public int damageMin = 6;
    public int damageMax = 40;
    public Vector2 bossAimOffset = new Vector2(0f, 1.5f); // centar gorile u odnosu na njen pivot

    [Header("Dev B - burad, gorila, efekti")]
    public int barrelDamage = 20;
    public int gorillaThrowDamage = 15;
    public int bossMaxHealth = 150;
    public int bossHealthPerLevel = 50;
    public float flipDuration = 8f;
    public float swapDuration = 9f;
    public float mirrorDuration = 8f;
    public float laddersDuration = 3.3f;
    public float quakeDuration = 2.8f;

    [Header("Placanje i respawn (backend)")]
    [Tooltip("Adresa backend servera (bez / na kraju). Lokalno: http://localhost:3000")]
    public string backendUrl = "http://localhost:3000";
    public int respawnCostGems = 100;        // samo za prikaz dok ne stigne cena sa servera
    public float continueSeconds = 10f;      // odbrojavanje na CONTINUE? ekranu
    public float respawnInvulnTime = 2.5f;   // neranjivost posle respawna
    public float purchasePollInterval = 2f;  // koliko cesto igra pita da li je placeno
    public float purchaseTimeout = 300f;     // posle ovoliko sekundi prestaje da ceka

    [Header("Skor")]
    public int scorePerDamage = 10;
    public int scoreMushroom = 50;
    public int scoreBossKill = 2000;
    public int scorePerHpOnWin = 20;

    /// <summary>Steta po gorili u zavisnosti od udaljenosti bacanja (blize = vise).</summary>
    public int DamageFromDistance(float distance)
    {
        return Mathf.Clamp(Mathf.RoundToInt(damageBase - distance * damagePerUnit), damageMin, damageMax);
    }
}
