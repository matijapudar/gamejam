using System;
using UnityEngine;

/// <summary>
/// Trajni ID igraca na ovom racunaru (cuva se u PlayerPrefs).
/// Backend po njemu vodi novcanik gemova. Na hakatonu nema logina - ovo je dovoljno.
/// </summary>
public static class PlayerIdentity
{
    const string Key = "player_id";
    static string cached;

    public static string Id
    {
        get
        {
            if (!string.IsNullOrEmpty(cached)) return cached;
            cached = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(cached))
            {
                cached = "p-" + Guid.NewGuid().ToString("N").Substring(0, 12);
                PlayerPrefs.SetString(Key, cached);
                PlayerPrefs.Save();
            }
            return cached;
        }
    }
}
