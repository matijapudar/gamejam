using System;

/// <summary>
/// Dogadjaji Dev B kojih nema u GameEvents (zajednicki fajl se ne dira).
/// Isti obrazac kao GameEvents: pretplati se u OnEnable, odjavi u OnDisable.
/// Uglavnom ih slusa SoundBinder. Ko okida koji event pise pored njega.
/// </summary>
public static class WorldEvents
{
    public static event Action BarrelSpawned;             // novo bure se pojavilo (Barrel)
    public static event Action BarrelBurned;              // bure izgorelo u vatri (Fire -> Barrel / GorillaBarrel)
    public static event Action GorillaThrew;              // gorila gurnula ili bacila bure (GorillaController)
    public static event Action<int> RollingCountChanged;  // koliko buradi se sada kotrlja (Barrel)
    public static event Action<int> Healed;               // igrac dobio HP od pecurke (EffectManager)

    public static void RaiseBarrelSpawned() { if (BarrelSpawned != null) BarrelSpawned(); }
    public static void RaiseBarrelBurned() { if (BarrelBurned != null) BarrelBurned(); }
    public static void RaiseGorillaThrew() { if (GorillaThrew != null) GorillaThrew(); }
    public static void RaiseRollingCountChanged(int count) { if (RollingCountChanged != null) RollingCountChanged(count); }
    public static void RaiseHealed(int amount) { if (Healed != null) Healed(amount); }
}
