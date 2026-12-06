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
    public float aimSwingSpeed = 3f;       // brzina njihanja

    [Header("Steta po gorili: base - udaljenost * perUnit, ograniceno na [min, max]")]
    public float damageBase = 46f;
    public float damagePerUnit = 1.3f;
    public int damageMin = 6;
    public int damageMax = 40;
    [Tooltip("true = svaki sledeci pogodak gorile skida vise: 1. = step, 2. = 2*step, 3. = 3*step... (udaljenost se ne racuna)")]
    public bool escalatingBossDamage = true;
    public int bossDamageStep = 10;
    public Vector2 bossAimOffset = new Vector2(0f, 1.5f); // centar gorile u odnosu na njen pivot

    [Header("Dev B - burad, gorila, efekti")]
    public int barrelDamage = 20;
    public int gorillaThrowDamage = 15;
    public int bossMaxHealth = 150;
    public int bossHealthPerLevel = 50;
    public float flipDuration = 10.4f;
    public float swapDuration = 11.7f;
    public float mirrorDuration = 10.4f;
    public float laddersDuration = 4.3f;
    public float quakeDuration = 23.4f;          // koliko dugo grane ostaju slomljene (ceo efekat)
    public float quakeShakeDuration = 2.8f;    // koliko se trese, pucaju grane i padaju ostaci (pocetak efekta)

    [Header("Dev B - bure")]
    public float barrelSpeedMin = 2f;          // zalet (nasumicno izmedju min i max)
    public float barrelSpeedMax = 4f;
    public float barrelMinRollTime = 1.5f;     // pre ovoga bure ne moze da stane
    public float barrelRestChance = 0.12f;     // sansa po sekundi da stane
    public float barrelRestLifetime = 12f;     // bure koje miruje nestane posle ovoliko s (0 = nikad)
    public bool barrelBreaksOnHit = true;      // bure koje udari igraca se razbije
    public float barrelLadderChance = 0.35f;   // sansa da bure krene niz merdevine kad naidje na njih (0..1)
    public float barrelLadderSpeed = 1.8f;     // brzina spustanja niz merdevine

    [Header("Dev B - gorila")]
    public float gorillaThrowIntervalMin = 1f;
    public float gorillaThrowIntervalMax = 1f;
    public float gorillaThrowSpeedupPerLevel = 0.15f; // interval kraci po nivou
    public float swapGorillaWalkSpeed = 1.5f;
    public float swapGorillaThrowInterval = 1.6f;
    public float swapGorillaArcHeight = 2f;    // koliko iznad vise tacke ide vrh luka gorilinog bureta

    [Header("Dev B - efekti")]
    public int healAmount = 15;
    public float laddersHiddenTime = 1f;       // koliko su merdevine sakrivene pre nego sto se pojave
    public int quakeSegmentsToBreak = 4;
    public int quakeDebrisCount = 6;
    public int debrisDamage = 10;              // 0 = ostaci ne nanose stetu
    public float quakeShakeStrength = 0.15f;

    [Header("Dev B - zvuk")]
    public int strongHitThreshold = 30;        // od ove stete pogodak gorile ima jak zvuk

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
