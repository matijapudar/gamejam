using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Stanja igre (Title, Playing, Win, GameOver), nivoi, skor i rekord.
/// Jedan objekat u sceni. Enter = start / ponovo / sledeci nivo (ili dugmici iz MenuBinder-a).
/// Sledeci nivo i restart ponovo ucitaju istu scenu; nivo i skor se cuvaju u static poljima,
/// pa Dev B moze da cita GameManager.Level (npr. HP gorile = bossMaxHealth + (Level-1)*bossHealthPerLevel).
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public static int Level { get; private set; }

    static int carriedScore;
    static bool skipTitle;

    [SerializeField] float winDelay = 1.8f;      // vreme da gorila padne pre ekrana pobede
    [SerializeField] float gameOverDelay = 1.0f;

    public GameState State { get; private set; }

    /// <summary>Dok svira uvodna spica igra stoji (nista se ne pomera, igrac ne moze da igra).</summary>
    public static bool IntroHold { get; private set; }
    public int Score { get; private set; }
    public int HighScore { get; private set; }

    int lastPlayerHp;
    bool ending;
    int stateFrame = -1;   // frejm u kom se stanje promenilo (da Esc ne okine dvaput)

    [Tooltip("Posle smrti ponudi CONTINUE? ekran (respawn za gemove).")]
    [SerializeField] bool allowContinue = true;
    float continueTimer;

    /// <summary>Koliko je ostalo na CONTINUE? odbrojavanju (sekunde).</summary>
    public float ContinueTimeLeft { get { return Mathf.Max(0f, continueTimer); } }
    /// <summary>Ceka se odgovor servera za respawn.</summary>
    public bool ContinueBusy { get; private set; }
    /// <summary>Odbrojavanje stoji dok je prodavnica otvorena ili se ceka placanje.</summary>
    public bool ContinuePaused
    {
        get { return ShopBinder.IsOpen || ContinueBusy || (PaymentService.HasInstance && PaymentService.I.PurchaseInProgress); }
    }

    void Awake()
    {
        Instance = this;
        IntroHold = false;
        if (Level < 1) Level = 1;
        Score = carriedScore;
        HighScore = PlayerPrefs.GetInt("highscore", 0);
        lastPlayerHp = GameConfig.I.maxHealth;
    }

    void OnEnable()
    {
        GameEvents.BossHit += OnBossHit;
        GameEvents.MushroomEaten += OnMushroom;
        GameEvents.BossDied += OnBossDied;
        GameEvents.PlayerDied += OnPlayerDied;
        GameEvents.PlayerHealthChanged += OnPlayerHealth;
    }

    void OnDisable()
    {
        GameEvents.BossHit -= OnBossHit;
        GameEvents.MushroomEaten -= OnMushroom;
        GameEvents.BossDied -= OnBossDied;
        GameEvents.PlayerDied -= OnPlayerDied;
        GameEvents.PlayerHealthChanged -= OnPlayerHealth;
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        InputReader.InvertX = false;
        SetState(skipTitle ? GameState.Playing : GameState.Title);
        skipTitle = false;
        GameEvents.RaiseLevelChanged(Level);
        GameEvents.RaiseScoreChanged(Score, HighScore);
    }

    void Update()
    {
        if (Time.frameCount == stateFrame) return;
        if (State == GameState.Playing && !IntroHold && InputReader.PausePressed) { Pause(); return; }
        if (State == GameState.Paused)
        {
            // Esc u pauzi: ako postoji PauseMenuBinder, on odlucuje (npr. prvo zatvori Kontrole)
            if (InputReader.PausePressed && !PauseMenuBinder.HandlesInput) Resume();
            return;
        }

        if (State == GameState.Continue)
        {
            if (!ContinuePaused) continueTimer -= Time.unscaledDeltaTime;
            if (continueTimer <= 0f) { GiveUp(); return; }
            if (InputReader.StartPressed && !ShopBinder.IsOpen) ContinueWithGems();
            return;
        }

        if (!InputReader.StartPressed) return;
        if (State == GameState.Title) StartGame();
        else if (State == GameState.GameOver) Restart();
        else if (State == GameState.Win) NextLevel();
    }

    /// <summary>Zaustavi igru na 'seconds' sekundi (zove SoundBinder dok svira uvodna spica).</summary>
    public void HoldForIntro(float seconds)
    {
        if (seconds <= 0f || State != GameState.Playing) return;
        StopCoroutine("IntroRoutine");
        StartCoroutine("IntroRoutine", seconds);
    }

    IEnumerator IntroRoutine(float seconds)
    {
        IntroHold = true;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(seconds);
        IntroHold = false;
        if (State == GameState.Playing) Time.timeScale = 1f;
    }

    // ---- PAUZA ----

    public void Pause()
    {
        if (State != GameState.Playing || IntroHold || ending) return;
        SetState(GameState.Paused);
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        SetState(GameState.Playing);
    }

    /// <summary>Ponovo isti nivo, sa skorom sa pocetka nivoa.</summary>
    public void RestartLevel()
    {
        skipTitle = true;
        Reload();
    }

    // ---- CONTINUE? (respawn za gemove) ----

    /// <summary>Plati respawn gemovima (server proverava i skida gemove), pa nastavi.</summary>
    public void ContinueWithGems()
    {
        if (State != GameState.Continue || ContinueBusy) return;
        ContinueBusy = true;
        PaymentService.I.SpendForRespawn(ok =>
        {
            ContinueBusy = false;
            if (ok && State == GameState.Continue) Revive();
        });
    }

    /// <summary>Odustani od nastavka -> KRAJ IGRE.</summary>
    public void GiveUp()
    {
        if (State != GameState.Continue) return;
        SetState(GameState.GameOver);
        PlayerPrefs.Save();
    }

    void Revive()
    {
        PlayerController pc = PlayerController.Instance;
        PlayerStats stats = pc != null ? pc.GetComponent<PlayerStats>() : null;
        if (pc != null) pc.PrepareRespawn();
        if (stats != null) stats.Revive();
        ending = false;
        SetState(GameState.Playing);
        if (pc != null) GameEvents.RaisePlayerRespawned(pc.transform.position);
        GameEvents.RaiseToast("Back in the game!");
    }

    // ---- dugmici / Enter ----
    public void StartGame() { if (State == GameState.Title) SetState(GameState.Playing); }

    public void Restart()
    {
        Level = 1;
        carriedScore = 0;
        skipTitle = true;
        Reload();
    }

    public void NextLevel()
    {
        Level++;
        carriedScore = Score;
        skipTitle = true;
        Reload();
    }

    public void BackToTitle()
    {
        Level = 1;
        carriedScore = 0;
        skipTitle = false;
        Reload();
    }

    void Reload()
    {
        Time.timeScale = 1f;
        InputReader.InvertX = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void SetState(GameState s)
    {
        State = s;
        stateFrame = Time.frameCount;
        Time.timeScale = s == GameState.Playing ? 1f : 0f;
        GameEvents.RaiseGameStateChanged(s);
    }

    public void AddScore(int amount)
    {
        if (amount <= 0) return;
        Score += amount;
        if (Score > HighScore)
        {
            HighScore = Score;
            PlayerPrefs.SetInt("highscore", HighScore);
        }
        GameEvents.RaiseScoreChanged(Score, HighScore);
    }

    // ---- dogadjaji ----
    void OnBossHit(int dmg, Vector3 pos) { AddScore(dmg * GameConfig.I.scorePerDamage); }
    void OnMushroom(Vector3 pos) { AddScore(GameConfig.I.scoreMushroom); }
    void OnPlayerHealth(int cur, int max) { lastPlayerHp = cur; }

    void OnBossDied()
    {
        if (ending || State != GameState.Playing) return;
        ending = true;
        AddScore(GameConfig.I.scoreBossKill);
        StartCoroutine(EndAfter(winDelay, true));
    }

    void OnPlayerDied()
    {
        if (ending || State != GameState.Playing) return;
        ending = true;
        StartCoroutine(EndAfter(gameOverDelay, false));
    }

    IEnumerator EndAfter(float delay, bool win)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (win)
        {
            AddScore(lastPlayerHp * GameConfig.I.scorePerHpOnWin);
            SetState(GameState.Win);
        }
        else if (allowContinue)
        {
            continueTimer = GameConfig.I.continueSeconds;
            ContinueBusy = false;
            PaymentService.I.RefreshWallet();
            SetState(GameState.Continue);
        }
        else
        {
            SetState(GameState.GameOver);
        }
        PlayerPrefs.Save();
    }
}
