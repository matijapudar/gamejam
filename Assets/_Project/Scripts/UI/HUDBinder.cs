using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Povezuje UI koji je napravio UI dizajner sa dogadjajima iz igre. Ne crta nista sam.
/// Sve reference su opcione - sta nije prevuceno u Inspector, preskace se.
/// Trake su Image sa Image Type = Filled (menja se fillAmount).
/// Napomena za font: TMP font mora da ima slova č ć š ž đ (Latin Extended), inace ce biti kvadratici.
/// </summary>
public class HUDBinder : MonoBehaviour
{
    [Header("Trake (Image Type = Filled)")]
    [SerializeField] Image healthFill;
    [SerializeField] Image hungerFill;
    [SerializeField] Image bossFill;

    [Header("Tekstovi")]
    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text highScoreText;
    [SerializeField] TMP_Text levelText;

    [Header("Upozorenja (treptanje trake)")]
    [SerializeField] float lowHealthPercent = 0.3f;
    [SerializeField] float lowHungerPercent = 0.25f;
    [SerializeField] Color blinkColor = Color.white;

    [Header("Baner efekta")]
    [SerializeField] GameObject effectBanner;
    [SerializeField] TMP_Text effectText;
    [SerializeField] Image effectTimerFill;

    [Header("Kratke poruke")]
    [SerializeField] GameObject toastRoot;
    [SerializeField] TMP_Text toastText;
    [SerializeField] float toastDuration = 2f;

    [Header("Brojevi stete")]
    [SerializeField] DamagePopup damagePopupPrefab;
    [SerializeField] RectTransform popupParent;
    [SerializeField] int bigHitThreshold = 30;

    float effectDuration, effectTime;
    bool effectActive;
    float toastTime;
    float healthPct = 1f, hungerPct = 1f;
    Color healthBase, hungerBase;
    Camera cam;

    void Awake()
    {
        cam = Camera.main;
        if (healthFill != null) healthBase = healthFill.color;
        if (hungerFill != null) hungerBase = hungerFill.color;
        if (effectBanner != null) effectBanner.SetActive(false);
        if (toastRoot != null) toastRoot.SetActive(false);
    }

    void OnEnable()
    {
        GameEvents.PlayerHealthChanged += OnHealth;
        GameEvents.HungerChanged += OnHunger;
        GameEvents.BossHealthChanged += OnBossHealth;
        GameEvents.ScoreChanged += OnScore;
        GameEvents.LevelChanged += OnLevel;
        GameEvents.EffectStarted += OnEffectStarted;
        GameEvents.EffectEnded += OnEffectEnded;
        GameEvents.Toast += OnToast;
        GameEvents.BossHit += OnBossHit;
    }

    void OnDisable()
    {
        GameEvents.PlayerHealthChanged -= OnHealth;
        GameEvents.HungerChanged -= OnHunger;
        GameEvents.BossHealthChanged -= OnBossHealth;
        GameEvents.ScoreChanged -= OnScore;
        GameEvents.LevelChanged -= OnLevel;
        GameEvents.EffectStarted -= OnEffectStarted;
        GameEvents.EffectEnded -= OnEffectEnded;
        GameEvents.Toast -= OnToast;
        GameEvents.BossHit -= OnBossHit;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        bool blink = Mathf.Repeat(Time.unscaledTime, 0.5f) < 0.25f;

        // malo zdravlja / gladi: traka trepce (providna u svakom drugom trenutku)
        if (healthFill != null) healthFill.color = (healthPct <= lowHealthPercent && blink) ? Faded(healthBase) : healthBase;
        if (hungerFill != null) hungerFill.color = (hungerPct <= lowHungerPercent && blink) ? Faded(hungerBase) : hungerBase;

        if (effectActive)
        {
            effectTime += Time.deltaTime;
            if (effectTimerFill != null && effectDuration > 0f)
                effectTimerFill.fillAmount = Mathf.Clamp01(1f - effectTime / effectDuration);
        }

        if (toastTime > 0f)
        {
            toastTime -= dt;
            if (toastTime <= 0f && toastRoot != null) toastRoot.SetActive(false);
        }
    }

    static Color Faded(Color c) { return new Color(c.r, c.g, c.b, c.a * 0.3f); }

    /// <summary>Ponovo procitaj osnovne boje traka (zove HudSkin kad postavi nove sprite-ove).</summary>
    public void RefreshBaseColors()
    {
        if (healthFill != null) healthBase = healthFill.color;
        if (hungerFill != null) hungerBase = hungerFill.color;
    }

    void OnHealth(int cur, int max)
    {
        healthPct = max > 0 ? (float)cur / max : 0f;
        if (healthFill != null) healthFill.fillAmount = healthPct;
    }

    void OnHunger(float cur, float max)
    {
        hungerPct = max > 0f ? cur / max : 0f;
        if (hungerFill != null) hungerFill.fillAmount = hungerPct;
    }

    void OnBossHealth(int cur, int max)
    {
        if (bossFill != null) bossFill.fillAmount = max > 0 ? (float)cur / max : 0f;
    }

    void OnScore(int score, int high)
    {
        if (scoreText != null) scoreText.text = score.ToString("000000");
        if (highScoreText != null) highScoreText.text = high.ToString("000000");
    }

    void OnLevel(int level)
    {
        if (levelText != null) levelText.text = "NIVO " + level;
    }

    void OnEffectStarted(EffectType type, float duration)
    {
        effectActive = true;
        effectDuration = duration;
        effectTime = 0f;
        if (effectBanner != null) effectBanner.SetActive(true);
        if (effectText != null) effectText.text = EffectName(type);
        if (effectTimerFill != null) effectTimerFill.fillAmount = 1f;
    }

    void OnEffectEnded(EffectType type)
    {
        effectActive = false;
        if (effectBanner != null) effectBanner.SetActive(false);
    }

    void OnToast(string msg)
    {
        if (toastText != null) toastText.text = msg;
        if (toastRoot != null) toastRoot.SetActive(true);
        toastTime = toastDuration;
    }

    void OnBossHit(int dmg, Vector3 worldPos)
    {
        if (damagePopupPrefab == null || popupParent == null) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Canvas canvas = popupParent.GetComponentInParent<Canvas>();
        Camera uiCam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null;
        Vector2 screen = cam.WorldToScreenPoint(worldPos);
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(popupParent, screen, uiCam, out local)) return;

        DamagePopup p = Instantiate(damagePopupPrefab, popupParent);
        RectTransform rt = p.transform as RectTransform;
        if (rt != null) rt.anchoredPosition = local;
        p.Show("-" + dmg, dmg >= bigHitThreshold);
    }

    public static string EffectName(EffectType t)
    {
        switch (t)
        {
            case EffectType.Flip: return "SVET NAOPAČKE!";
            case EffectType.Swap: return "ZAMENA MESTA! Gađaj odozgo";
            case EffectType.Mirror: return "OGLEDALO! Komande obrnute";
            case EffectType.Ladders: return "MERDEVINE NESTAJU...";
            case EffectType.Quake: return "ZEMLJOTRES!";
            case EffectType.HeavyFeet: return "TEŠKE NOGE! Sporije i niže";
            case EffectType.Monochrome: return "MONOHROMIJA! Sve je u jednoj boji";
        }
        return t.ToString();
    }
}
