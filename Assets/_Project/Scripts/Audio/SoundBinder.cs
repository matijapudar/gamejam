using UnityEngine;

/// <summary>
/// Povezuje zvukove sa dogadjajima iz igre (GameEvents + WorldEvents). Ne pravi zvuk sam.
/// Jedan objekat u sceni ("SoundBinder"); AudioSource-e pravi sam u Awake.
/// Dizajner zvuka samo prevuce AudioClip-ove u slotove. Prazan slot = nista ne svira, bez greske.
///  - muzika i petlje (kotrljanje bureta, tutnjava zemljotresa) sviraju dok traje igra
///  - kotrljanje svira dok se bar jedno bure kotrlja
///  - pogodak gorile: jak zvuk kad je steta >= strongHitThreshold (GameConfig), inace slab
/// </summary>
public class SoundBinder : MonoBehaviour
{
    [Header("Muzika (petlja)")]
    [SerializeField] AudioClip music;
    [Tooltip("Brza muzika kad gorili ostane malo zdravlja.")]
    [SerializeField] AudioClip musicFast;
    [Range(0f, 1f)] [SerializeField] float fastMusicBelow = 0.3f;   // deo zdravlja gorile
    [Tooltip("Kratka melodija kad igra krene (posle nje krece muzika).")]
    [SerializeField] AudioClip startJingle;

    [Header("Igrac")]
    [SerializeField] AudioClip jump;
    [SerializeField] AudioClip climb;
    [SerializeField] AudioClip barrelPick;
    [SerializeField] AudioClip barrelThrow;
    [SerializeField] AudioClip playerHurt;
    [SerializeField] AudioClip mushroomEat;
    [SerializeField] AudioClip heal;

    [Header("Gorila i burad")]
    [SerializeField] AudioClip gorillaThrow;
    [SerializeField] AudioClip bossHitWeak;
    [SerializeField] AudioClip bossHitStrong;
    [SerializeField] AudioClip barrelRollLoop;     // petlja
    [SerializeField] AudioClip barrelBurn;         // bure izgori u vatri

    [Header("Pocetak efekta")]
    [SerializeField] AudioClip effectFlip;
    [SerializeField] AudioClip effectSwap;
    [SerializeField] AudioClip effectMirror;
    [SerializeField] AudioClip effectLadders;
    [SerializeField] AudioClip effectQuake;
    [SerializeField] AudioClip quakeRumbleLoop;    // petlja dok traje zemljotres

    [Header("Kraj igre")]
    [SerializeField] AudioClip playerDeath;    // cim igrac umre (pre ekrana Kraj igre)
    [SerializeField] AudioClip win;
    [SerializeField] AudioClip lose;

    [Header("Jacina")]
    [Range(0f, 1f)] [SerializeField] float musicVolume = 0.5f;
    [Range(0f, 1f)] [SerializeField] float sfxVolume = 1f;
    [Range(0f, 1f)] [SerializeField] float rollVolume = 0.5f;
    [Range(0f, 1f)] [SerializeField] float rumbleVolume = 0.8f;

    AudioSource musicSrc, sfxSrc, rollSrc, rumbleSrc;
    GameState state = GameState.Playing;   // test scena bez GameManager-a = igra u toku
    int rolling;
    bool quakeOn;
    AudioClip currentMusic;
    bool introPlayed;   // uvodna spica je vec pustena u ovoj sceni
    bool bossLow;       // gorili ostalo malo zdravlja
    bool fastEffect;    // traje efekat naopacke (Flip) ili zamena sa gorilom (Swap)
    // gde je koja muzika stala, da nastavi odatle kad se vrati (a ne ispocetka)
    readonly System.Collections.Generic.Dictionary<AudioClip, int> musicPos =
        new System.Collections.Generic.Dictionary<AudioClip, int>();

    void Awake()
    {
        AutoLoadClips();
        currentMusic = music;
        musicSrc = NewSource(true, musicVolume);
        sfxSrc = NewSource(false, sfxVolume);
        rollSrc = NewSource(true, rollVolume);
        rumbleSrc = NewSource(true, rumbleVolume);
    }

    AudioSource NewSource(bool loop, float volume)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.volume = volume;
        s.spatialBlend = 0f;
        return s;
    }

    void OnEnable()
    {
        GameEvents.GameStateChanged += OnState;
        GameEvents.Jumped += OnJumped;
        GameEvents.ClimbStarted += OnClimb;
        GameEvents.BarrelPicked += OnPicked;
        GameEvents.BarrelThrown += OnThrown;
        GameEvents.PlayerHurt += OnPlayerHurt;
        GameEvents.MushroomEaten += OnMushroom;
        GameEvents.BossHit += OnBossHit;
        GameEvents.EffectStarted += OnEffectStarted;
        GameEvents.EffectEnded += OnEffectEnded;

        GameEvents.PlayerDied += OnPlayerDied;
        GameEvents.BossHealthChanged += OnBossHealth;
        WorldEvents.GorillaThrew += OnGorillaThrew;
        WorldEvents.BarrelBurned += OnBurned;
        WorldEvents.RollingCountChanged += OnRolling;
        WorldEvents.Healed += OnHealed;
    }

    void OnDisable()
    {
        GameEvents.GameStateChanged -= OnState;
        GameEvents.Jumped -= OnJumped;
        GameEvents.ClimbStarted -= OnClimb;
        GameEvents.BarrelPicked -= OnPicked;
        GameEvents.BarrelThrown -= OnThrown;
        GameEvents.PlayerHurt -= OnPlayerHurt;
        GameEvents.MushroomEaten -= OnMushroom;
        GameEvents.BossHit -= OnBossHit;
        GameEvents.EffectStarted -= OnEffectStarted;
        GameEvents.EffectEnded -= OnEffectEnded;

        GameEvents.PlayerDied -= OnPlayerDied;
        GameEvents.BossHealthChanged -= OnBossHealth;
        WorldEvents.GorillaThrew -= OnGorillaThrew;
        WorldEvents.BarrelBurned -= OnBurned;
        WorldEvents.RollingCountChanged -= OnRolling;
        WorldEvents.Healed -= OnHealed;
    }

    void Start()
    {
        if (GameManager.Instance != null) state = GameManager.Instance.State;
        rolling = Barrel.RollingCount;
        if (state == GameState.Playing && !introPlayed) PlayIntro();       // sledeci nivo / ponovo
        else if (state != GameState.Win && state != GameState.GameOver && !introPlayed) StartMusic();
        RefreshLoops();
    }

    // ---------------- dogadjaji ----------------

    void OnState(GameState s)
    {
        GameState prev = state;
        state = s;
        if (s == GameState.Paused) { musicSrc.Pause(); RefreshLoops(); return; }
        if (s == GameState.Playing && prev == GameState.Paused) { musicSrc.UnPause(); RefreshLoops(); return; }
        if (s == GameState.Continue) { musicSrc.Stop(); RefreshLoops(); return; }   // tisina dok ceka CONTINUE?
        if (s == GameState.Win) { musicSrc.Stop(); PlayJingle(win); }
        else if (s == GameState.GameOver) { musicSrc.Stop(); PlayJingle(lose); }
        else if (s == GameState.Playing && !introPlayed) PlayIntro();
        else StartMusic();
        RefreshLoops();
    }

    void OnPlayerDied()
    {
        if (musicSrc != null) musicSrc.Stop();
        PlayJingle(playerDeath);
    }

    // igra krece: prvo uvodna spica (igra stoji dok ona svira), pa muzika
    void PlayIntro()
    {
        introPlayed = true;
        if (startJingle == null) { StartMusic(); return; }
        musicSrc.Stop();
        PlayJingle(startJingle);
        if (GameManager.Instance != null) GameManager.Instance.HoldForIntro(startJingle.length);
        if (currentMusic != null)
        {
            musicSrc.clip = currentMusic;
            musicSrc.volume = musicVolume;
            musicSrc.PlayDelayed(startJingle.length);
        }
    }

    // kad gorili ostane malo zdravlja, prebaci na brzu muziku
    void OnBossHealth(int cur, int max)
    {
        if (max <= 0) return;
        bossLow = cur > 0 && cur <= max * fastMusicBelow;
        UpdateMusic();
    }

    // brza muzika: malo zdravlja gorile, ili efekat naopacke / zamena sa gorilom
    void UpdateMusic()
    {
        if (musicFast == null) return;
        AudioClip want = (bossLow || fastEffect) ? musicFast : music;
        if (want == null || want == currentMusic) return;

        // zapamti gde je trenutna muzika stala
        if (musicSrc != null && currentMusic != null && musicSrc.clip == currentMusic && musicSrc.isPlaying)
            musicPos[currentMusic] = musicSrc.timeSamples;

        currentMusic = want;
        if (state == GameState.Playing && musicSrc != null)
        {
            musicSrc.Stop();
            musicSrc.clip = currentMusic;
            int pos;
            musicSrc.timeSamples = musicPos.TryGetValue(currentMusic, out pos) && pos < currentMusic.samples ? pos : 0;
            musicSrc.volume = musicVolume;
            musicSrc.Play();
        }
    }

    void OnJumped() { Play(jump); }
    void OnClimb() { Play(climb); }
    void OnPicked() { Play(barrelPick); }
    void OnThrown() { Play(barrelThrow); }
    void OnPlayerHurt(int amount) { Play(playerHurt); }
    void OnMushroom(Vector3 pos) { Play(mushroomEat); }
    void OnHealed(int amount) { Play(heal); }
    void OnGorillaThrew() { Play(gorillaThrow); }
    void OnBurned() { Play(barrelBurn); }

    void OnBossHit(int dmg, Vector3 pos)
    {
        Play(dmg >= GameConfig.I.strongHitThreshold ? bossHitStrong : bossHitWeak);
    }

    void OnEffectStarted(EffectType type, float duration)
    {
        fastEffect = type == EffectType.Flip || type == EffectType.Swap;
        UpdateMusic();
        switch (type)
        {
            case EffectType.Flip: Play(effectFlip); break;
            case EffectType.Swap: Play(effectSwap); break;
            case EffectType.Mirror: Play(effectMirror); break;
            case EffectType.Ladders: Play(effectLadders); break;
            case EffectType.Quake: Play(effectQuake); quakeOn = true; RefreshLoops(); break;
        }
    }

    void OnEffectEnded(EffectType type)
    {
        if (type == EffectType.Flip || type == EffectType.Swap)
        {
            fastEffect = false;
            UpdateMusic();
        }
        if (type != EffectType.Quake) return;
        quakeOn = false;
        RefreshLoops();
    }

    void OnRolling(int count)
    {
        rolling = count;
        RefreshLoops();
    }

    // ---------------- pomocno ----------------

    void Play(AudioClip clip)
    {
        if (clip == null || sfxSrc == null) return;
        sfxSrc.volume = sfxVolume;
        sfxSrc.PlayOneShot(clip);
    }

    // spice (start, pobeda, poraz, smrt) su muzika, pa sviraju jacinom muzike, ne efekata
    void PlayJingle(AudioClip clip)
    {
        if (clip == null || sfxSrc == null) return;
        sfxSrc.volume = sfxVolume;
        sfxSrc.PlayOneShot(clip, sfxVolume > 0.001f ? musicVolume / sfxVolume : 0f);
    }

    void StartMusic()
    {
        if (currentMusic == null || musicSrc == null) return;
        musicSrc.volume = musicVolume;
        if (musicSrc.clip != currentMusic) musicSrc.clip = currentMusic;
        if (!musicSrc.isPlaying) musicSrc.Play();
    }

    // Prazni slotovi se sami popune zvukovima iz Assets/_Project/Resources/Audio (po imenu fajla).
    // Ako prevuces drugi zvuk u slot u Inspectoru, on ima prednost.
    void AutoLoadClips()
    {
        music          = Load(music, "main_theme");
        musicFast      = Load(musicFast, "speed");
        startJingle    = Load(startJingle, "start");
        jump           = Load(jump, "skok");
        barrelThrow    = Load(barrelThrow, "bacanje_bureta");
        playerHurt     = Load(playerHurt, "kong_pogodi_igraca");
        mushroomEat    = Load(mushroomEat, "jede_gljivu_njam");
        bossHitWeak    = Load(bossHitWeak, "igrac_pogodi_konga");
        bossHitStrong  = Load(bossHitStrong, "igrac_pogodi_konga");
        win            = Load(win, "level_clear");
        lose           = Load(lose, "game_over");
        playerDeath    = Load(playerDeath, "rip");
    }

    static AudioClip Load(AudioClip current, string fileName)
    {
        return current != null ? current : Resources.Load<AudioClip>("Audio/" + fileName);
    }

    // petlje sviraju samo dok traje igra (AudioSource ne staje sam kad je Time.timeScale = 0)
    void RefreshLoops()
    {
        bool playing = state == GameState.Playing;
        SetLoop(rollSrc, barrelRollLoop, rollVolume, playing && rolling > 0);
        SetLoop(rumbleSrc, quakeRumbleLoop, rumbleVolume, playing && quakeOn);
    }

    static void SetLoop(AudioSource src, AudioClip clip, float volume, bool on)
    {
        if (src == null) return;
        if (!on || clip == null)
        {
            if (src.isPlaying) src.Stop();
            return;
        }
        src.volume = volume;
        if (src.clip != clip) src.clip = clip;
        if (!src.isPlaying) src.Play();
    }
}
