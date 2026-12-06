using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pokrece nasumican efekat kad igrac pojede pecurku (GameEvents.MushroomEaten).
/// Efekti: Heal (odmah), Flip (naopacke), Mirror (ogledalo), Swap (zamena), Ladders (merdevine), Quake (zemljotres), HeavyFeet (teske noge), Monochrome (jedna boja).
///  - isti efekat nikad dva puta zaredom
///  - samo jedan efekat odjednom: nova pecurka prekida aktivni efekat i pokrece novi
///  - nista se ne pokrece ako je gorila (ili igrac) mrtva
///  - efekat traje u skaliranom vremenu (pauza zaustavlja i efekat)
///  - na BossDied, PlayerDied i kad igra vise nije Playing: odmah End() aktivnog efekta (sve se vrati)
///
/// Objekat Effects u sceni: EffectManager + SwapEffect + LadderShuffle + Earthquake.
/// CameraFX je na Main Camera (ako ga nema, doda se sam).
/// Test u Play modu: desni klik na naslov komponente u Inspectoru -> "Test: ...".
/// </summary>
public class EffectManager : MonoBehaviour
{
    public static EffectManager Instance { get; private set; }

    [SerializeField] SwapEffect swap;
    [SerializeField] LadderShuffle ladders;
    [SerializeField] Earthquake quake;
    MonochromeEffect monochrome;   // dodaje se sam ako ga nema (scena se ne menja)
    HeavyFeetEffect heavyFeet;   // dodaje se sam ako ga nema na objektu (scena se ne menja)

    [Header("Koji efekti mogu da ispadnu")]
    [SerializeField] bool allowHeal = true;
    [SerializeField] bool allowFlip = true;
    [SerializeField] bool allowMirror = true;
    [SerializeField] bool allowSwap = true;
    [SerializeField] bool allowLadders = true;
    [SerializeField] bool allowQuake = true;
    [SerializeField] bool allowHeavyFeet = true;
    [SerializeField] bool allowMonochrome = true;

    enum Choice { Heal, Flip, Mirror, Swap, Ladders, Quake, HeavyFeet, Monochrome }

    bool hasLast;
    Choice last;
    bool running;
    EffectType activeType;
    Coroutine routine;
    GorillaHealth gorilla;

    public bool IsRunning { get { return running; } }
    public EffectType ActiveType { get { return activeType; } }

    bool Playing { get { return GameManager.Instance == null || GameManager.Instance.State == GameState.Playing; } }

    void Awake()
    {
        Instance = this;
        if (swap == null) swap = GetComponent<SwapEffect>();
        if (ladders == null) ladders = GetComponent<LadderShuffle>();
        if (quake == null) quake = GetComponent<Earthquake>();
        heavyFeet = GetComponent<HeavyFeetEffect>();
        if (heavyFeet == null) heavyFeet = gameObject.AddComponent<HeavyFeetEffect>();
        monochrome = GetComponent<MonochromeEffect>();
        if (monochrome == null) monochrome = gameObject.AddComponent<MonochromeEffect>();
    }

    void OnEnable()
    {
        GameEvents.MushroomEaten += OnMushroomEaten;
        GameEvents.GameStateChanged += OnGameState;
        GameEvents.BossDied += StopActive;
        GameEvents.PlayerDied += StopActive;
    }

    void OnDisable()
    {
        GameEvents.MushroomEaten -= OnMushroomEaten;
        GameEvents.GameStateChanged -= OnGameState;
        GameEvents.BossDied -= StopActive;
        GameEvents.PlayerDied -= StopActive;
        // scena se gasi: ostale objekte ne diramo (mozda su vec unisteni), samo staticko ogledalo
        if (running && activeType == EffectType.Mirror) InputReader.InvertX = false;
        running = false;
        if (Instance == this) Instance = null;
    }

    void OnMushroomEaten(Vector3 pos)
    {
        // nova pecurka prekida efekat koji traje i pokrece novi
        StopActive();
        StartRandom();
    }

    void OnGameState(GameState s)
    {
        // pauza ne prekida efekat (vreme ionako stoji)
        if (s != GameState.Playing && s != GameState.Paused) StopActive();
    }

    /// <summary>Pokreni nasumican efekat (ne isti kao prosli). Ne radi nista ako vec traje neki efekat.</summary>
    public void StartRandom()
    {
        if (!CanStart()) return;

        List<Choice> pool = new List<Choice>();
        if (allowHeal) pool.Add(Choice.Heal);
        if (allowFlip) pool.Add(Choice.Flip);
        if (allowMirror) pool.Add(Choice.Mirror);
        if (allowSwap && swap != null && swap.CanRun) pool.Add(Choice.Swap);
        if (allowLadders && ladders != null && ladders.CanRun) pool.Add(Choice.Ladders);
        // Zemljotres je izbacen iz nasumicnog izbora (ne treba nam). Kod ostaje; za ponovno ukljucivanje vrati sledeci red:
        // if (allowQuake && quake != null) pool.Add(Choice.Quake);
        if (allowHeavyFeet && heavyFeet != null) pool.Add(Choice.HeavyFeet);
        // Monohromija nije zaseban efekat: ukljucuje se sama zajedno sa Flip (naopacke). Test: "Test: Monohromija".
        if (hasLast && pool.Count > 1) pool.Remove(last);
        if (pool.Count == 0) return;

        Run(pool[Random.Range(0, pool.Count)]);
    }

    bool CanStart()
    {
        if (running || !Playing) return false;
        if (GorillaDead()) return false;
        PlayerStats ps = FindPlayerStats();
        return ps == null || !ps.IsDead;
    }

    void Run(Choice choice)
    {
        hasLast = true;
        last = choice;
        if (choice == Choice.Heal) { Heal(); return; }

        EffectType type = ToType(choice);
        float duration = Duration(type);
        running = true;
        activeType = type;
        Begin(type);
        GameEvents.RaiseEffectStarted(type, duration);
        routine = StartCoroutine(EndAfter(duration));
    }

    IEnumerator EndAfter(float duration)
    {
        yield return new WaitForSeconds(duration); // skalirano vreme: pauza zaustavlja i efekat
        routine = null;
        StopActive();
    }

    /// <summary>Odmah zavrsi aktivni efekat i vrati sve kako je bilo (kamera, kontrole, zamena...).</summary>
    public void StopActive()
    {
        if (!running) return;
        running = false;
        if (routine != null) { StopCoroutine(routine); routine = null; }
        End(activeType);
        GameEvents.RaiseEffectEnded(activeType);
    }

    void Begin(EffectType type)
    {
        switch (type)
        {
            case EffectType.Flip:
                CameraFX fx = CameraFX.Get();
                if (fx != null) fx.SetFlipped(true);
                if (monochrome != null) monochrome.Begin(); // naopacke = i sve poplavi
                break;
            case EffectType.Mirror:
                InputReader.InvertX = true;
                CameraFX mfx = CameraFX.Get();
                if (mfx != null) mfx.SetWobble(true);   // halucinacija: ekran se ljulja i drhti
                break;
            case EffectType.Swap:
                swap.Begin();
                break;
            case EffectType.Ladders:
                ladders.Begin();
                break;
            case EffectType.Quake:
                quake.Begin();
                break;
            case EffectType.HeavyFeet:
                heavyFeet.Begin();
                break;
            case EffectType.Monochrome:
                monochrome.Begin();
                break;
        }
    }

    void End(EffectType type)
    {
        switch (type)
        {
            case EffectType.Flip:
                if (CameraFX.Instance != null) CameraFX.Instance.SetFlipped(false);
                if (monochrome != null) monochrome.End();
                break;
            case EffectType.Mirror:
                InputReader.InvertX = false;
                if (CameraFX.Instance != null) CameraFX.Instance.SetWobble(false);
                break;
            case EffectType.Swap:
                if (swap != null) swap.End();
                break;
            case EffectType.Ladders:
                if (ladders != null) ladders.End(); // merdevine ostaju na novom mestu
                break;
            case EffectType.Quake:
                if (quake != null) quake.End();
                break;
            case EffectType.HeavyFeet:
                if (heavyFeet != null) heavyFeet.End();
                break;
            case EffectType.Monochrome:
                if (monochrome != null) monochrome.End();
                break;
        }
    }

    // TODO(dogovor): heal i baner (8.1) - heal je trenutan, ide preko Toast-a, EffectType se ne dira
    void Heal()
    {
        int amount = GameConfig.I.healAmount;
        PlayerStats ps = FindPlayerStats();
        if (ps != null) ps.Heal(amount);
        WorldEvents.RaiseHealed(amount);
        GameEvents.RaiseToast("+" + amount + " HP");
    }

    static EffectType ToType(Choice c)
    {
        switch (c)
        {
            case Choice.Flip: return EffectType.Flip;
            case Choice.Mirror: return EffectType.Mirror;
            case Choice.Swap: return EffectType.Swap;
            case Choice.Ladders: return EffectType.Ladders;
            case Choice.HeavyFeet: return EffectType.HeavyFeet;
            case Choice.Monochrome: return EffectType.Monochrome;
            default: return EffectType.Quake;
        }
    }

    float Duration(EffectType t)
    {
        var c = GameConfig.I;
        switch (t)
        {
            case EffectType.HeavyFeet: return heavyFeet != null ? heavyFeet.Duration : 10.4f;
            case EffectType.Monochrome: return monochrome != null ? monochrome.Duration : 10.4f;
            case EffectType.Flip: return c.flipDuration;
            case EffectType.Mirror: return c.mirrorDuration;
            case EffectType.Swap: return c.swapDuration;
            case EffectType.Ladders: return c.laddersDuration;
            default: return c.quakeDuration;
        }
    }

    bool GorillaDead()
    {
        if (gorilla == null)
        {
            GameObject g = GameObject.FindWithTag("Boss");
            if (g != null) gorilla = g.GetComponent<GorillaHealth>();
        }
        return gorilla != null && gorilla.IsDead;
    }

    static PlayerStats FindPlayerStats()
    {
        if (PlayerController.Instance != null) return PlayerController.Instance.GetComponent<PlayerStats>();
        GameObject p = GameObject.FindWithTag("Player");
        return p != null ? p.GetComponent<PlayerStats>() : null;
    }

    // ---------------- test iz Inspectora (Play mode) ----------------

    [ContextMenu("Test: nasumican efekat")] void TestRandom() { if (Application.isPlaying) StartRandom(); }
    [ContextMenu("Test: Heal")] void TestHeal() { TestRun(Choice.Heal); }
    [ContextMenu("Test: Flip (naopacke)")] void TestFlip() { TestRun(Choice.Flip); }
    [ContextMenu("Test: Mirror (ogledalo)")] void TestMirror() { TestRun(Choice.Mirror); }
    [ContextMenu("Test: Swap (zamena)")] void TestSwap() { TestRun(Choice.Swap); }
    [ContextMenu("Test: Ladders (merdevine)")] void TestLadders() { TestRun(Choice.Ladders); }
    [ContextMenu("Test: Quake (zemljotres)")] void TestQuake() { TestRun(Choice.Quake); }
    [ContextMenu("Test: Teske noge")] void TestHeavyFeet() { TestRun(Choice.HeavyFeet); }
    [ContextMenu("Test: Monohromija")] void TestMonochrome() { TestRun(Choice.Monochrome); }
    [ContextMenu("Test: prekini efekat")] void TestStop() { StopActive(); }

    void TestRun(Choice c)
    {
        if (!Application.isPlaying) return;
        StopActive();
        if (c == Choice.Swap && (swap == null || !swap.CanRun)) { Debug.LogWarning("EffectManager: Swap ne moze (nema SwapEffect, igraca ili gorile)."); return; }
        if (c == Choice.Ladders && (ladders == null || !ladders.CanRun)) { Debug.LogWarning("EffectManager: Ladders ne moze (nema LadderShuffle, merdevina ili slotova)."); return; }
        if (c == Choice.Quake && quake == null) { Debug.LogWarning("EffectManager: nema Earthquake komponente."); return; }
        Run(c);
    }
}
