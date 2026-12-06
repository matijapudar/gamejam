using System;
using UnityEngine;

// Zajednicki enum-i za ceo tim.
public enum GameState { Title, Playing, Win, GameOver, Paused, Continue }
public enum EffectType { Flip, Swap, Mirror, Ladders, Quake, HeavyFeet, Monochrome }

/// <summary>
/// Centralno mesto za sve dogadjaje u igri (UGOVOR izmedju Dev A i Dev B).
/// Pravilo: pretplati se u OnEnable, odjavi u OnDisable.
/// Ko okida koji event je napisano pored njega.
/// </summary>
public static class GameEvents
{
    // ---- Igrac (okida Dev A) ----
    public static event Action<int, int> PlayerHealthChanged;   // (trenutno, max)
    public static event Action<float, float> HungerChanged;     // (trenutno, max)
    public static event Action<int> PlayerHurt;                 // koliko je izgubio
    public static event Action PlayerDied;
    public static event Action Jumped;
    public static event Action Bounced;
    public static event Action ClimbStarted;
    public static event Action BarrelPicked;
    public static event Action BarrelThrown;
    public static event Action<Vector3> MushroomEaten;          // pozicija pecurke -> Dev B pokrece nasumican efekat

    // ---- Gorila (BossHit okida Dev A iz ThrownBarrel, ostalo Dev B) ----
    public static event Action<int, Vector3> BossHit;           // (steta, pozicija pogotka)
    public static event Action<int, int> BossHealthChanged;     // (trenutno, max)  -> Dev B
    public static event Action BossDied;                        //                  -> Dev B

    // ---- Efekti (okida Dev B) ----
    public static event Action<EffectType, float> EffectStarted; // (tip, trajanje u sekundama)
    public static event Action<EffectType> EffectEnded;

    // ---- Igra i UI (okida Dev A, Toast moze bilo ko) ----
    public static event Action<GameState> GameStateChanged;
    public static event Action<int, int> ScoreChanged;          // (skor, rekord)
    public static event Action<int> LevelChanged;
    public static event Action<string> Toast;

    // ---- Placanje i respawn ----
    public static event Action<int> GemsChanged;                // novo stanje novcanika
    public static event Action PurchaseStarted;                 // igrac je otisao na Payten stranu
    public static event Action<int> PurchaseCompleted;          // koliko je gemova stiglo
    public static event Action<string> PurchaseFailed;          // poruka za igraca
    public static event Action<Vector3> PlayerRespawned;        // igrac je nastavio posle CONTINUE?

    public static void RaiseGemsChanged(int gems) { if (GemsChanged != null) GemsChanged(gems); }
    public static void RaisePurchaseStarted() { if (PurchaseStarted != null) PurchaseStarted(); }
    public static void RaisePurchaseCompleted(int gems) { if (PurchaseCompleted != null) PurchaseCompleted(gems); }
    public static void RaisePurchaseFailed(string msg) { if (PurchaseFailed != null) PurchaseFailed(msg); }
    public static void RaisePlayerRespawned(Vector3 pos) { if (PlayerRespawned != null) PlayerRespawned(pos); }                   // kratka poruka na sredini ekrana

    public static void RaisePlayerHealthChanged(int cur, int max) { if (PlayerHealthChanged != null) PlayerHealthChanged(cur, max); }
    public static void RaiseHungerChanged(float cur, float max) { if (HungerChanged != null) HungerChanged(cur, max); }
    public static void RaisePlayerHurt(int amount) { if (PlayerHurt != null) PlayerHurt(amount); }
    public static void RaisePlayerDied() { if (PlayerDied != null) PlayerDied(); }
    public static void RaiseJumped() { if (Jumped != null) Jumped(); }
    public static void RaiseBounced() { if (Bounced != null) Bounced(); }
    public static void RaiseClimbStarted() { if (ClimbStarted != null) ClimbStarted(); }
    public static void RaiseBarrelPicked() { if (BarrelPicked != null) BarrelPicked(); }
    public static void RaiseBarrelThrown() { if (BarrelThrown != null) BarrelThrown(); }
    public static void RaiseMushroomEaten(Vector3 pos) { if (MushroomEaten != null) MushroomEaten(pos); }

    public static void RaiseBossHit(int damage, Vector3 pos) { if (BossHit != null) BossHit(damage, pos); }
    public static void RaiseBossHealthChanged(int cur, int max) { if (BossHealthChanged != null) BossHealthChanged(cur, max); }
    public static void RaiseBossDied() { if (BossDied != null) BossDied(); }

    public static void RaiseEffectStarted(EffectType type, float duration) { if (EffectStarted != null) EffectStarted(type, duration); }
    public static void RaiseEffectEnded(EffectType type) { if (EffectEnded != null) EffectEnded(type); }

    public static void RaiseGameStateChanged(GameState s) { if (GameStateChanged != null) GameStateChanged(s); }
    public static void RaiseScoreChanged(int score, int high) { if (ScoreChanged != null) ScoreChanged(score, high); }
    public static void RaiseLevelChanged(int level) { if (LevelChanged != null) LevelChanged(level); }
    public static void RaiseToast(string msg) { if (Toast != null) Toast(msg); }
}
