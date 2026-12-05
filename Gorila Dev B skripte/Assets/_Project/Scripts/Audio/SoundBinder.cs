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

    void Awake()
    {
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

        WorldEvents.GorillaThrew -= OnGorillaThrew;
        WorldEvents.BarrelBurned -= OnBurned;
        WorldEvents.RollingCountChanged -= OnRolling;
        WorldEvents.Healed -= OnHealed;
    }

    void Start()
    {
        if (GameManager.Instance != null) state = GameManager.Instance.State;
        rolling = Barrel.RollingCount;
        if (state != GameState.Win && state != GameState.GameOver) StartMusic();
        RefreshLoops();
    }

    // ---------------- dogadjaji ----------------

    void OnState(GameState s)
    {
        state = s;
        if (s == GameState.Win) { musicSrc.Stop(); Play(win); }
        else if (s == GameState.GameOver) { musicSrc.Stop(); Play(lose); }
        else StartMusic();
        RefreshLoops();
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

    void StartMusic()
    {
        if (music == null || musicSrc == null) return;
        musicSrc.volume = musicVolume;
        if (musicSrc.clip != music) musicSrc.clip = music;
        if (!musicSrc.isPlaying) musicSrc.Play();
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
