using UnityEngine;

/// <summary>
/// Sitne pomocne funkcije koje koristi vise Dev B skripti (da se isti kod ne kopira).
/// </summary>
public static class WorldUtil
{
    /// <summary>Da li je kolajder igrac (tag "Player" na kolajderu ili na njegovom Rigidbody2D).</summary>
    public static bool IsPlayer(Collider2D c)
    {
        if (c == null) return false;
        if (c.CompareTag("Player")) return true;
        return c.attachedRigidbody != null && c.attachedRigidbody.CompareTag("Player");
    }

    /// <summary>Ako maska nije podesena u Inspectoru, napravi je od layera sa datim imenom.</summary>
    public static LayerMask MaskOrLayer(LayerMask mask, string layerName)
    {
        if (mask.value != 0) return mask;
        int l = LayerMask.NameToLayer(layerName);
        if (l < 0) return mask;
        LayerMask m = 1 << l;
        return m;
    }

    /// <summary>Da li Animator ima parametar sa tim imenom (test bez animacija ne sme da baca greske).</summary>
    public static bool HasParam(Animator a, string name)
    {
        if (a == null || a.runtimeAnimatorController == null || string.IsNullOrEmpty(name)) return false;
        foreach (AnimatorControllerParameter p in a.parameters)
            if (p.name == name) return true;
        return false;
    }

    /// <summary>Pravougaonik koji glavna kamera vidi (koordinate sveta), prosiren za margin sa svake strane.</summary>
    public static Rect ViewRect(float margin)
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) return new Rect(-1000f, -1000f, 2000f, 2000f);
        float h = cam.orthographicSize + margin;
        float w = cam.orthographicSize * cam.aspect + margin;
        Vector3 c = cam.transform.position;
        return new Rect(c.x - w, c.y - h, w * 2f, h * 2f);
    }

    /// <summary>
    /// Da li je tacka ispod donje ivice ekrana (+ margin). Gleda se samo dno: sve sto izleti
    /// u stranu ili nagore ionako posle padne, a test scena ne mora da ima kameru preko cele mape.
    /// </summary>
    public static bool BelowView(Vector3 pos, float margin)
    {
        return pos.y < ViewRect(margin).yMin;
    }

    /// <summary>Svi objekti tipa T u sceni (radi i u Unity 2021/2022 i u Unity 6).</summary>
    public static T[] FindAll<T>(bool includeInactive) where T : Object
    {
#if UNITY_2023_1_OR_NEWER
#pragma warning disable 0618 // Unity 6.x: verzija sa FindObjectsSortMode je zastarela, ali radi svuda od 2023.1
        return Object.FindObjectsByType<T>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude, FindObjectsSortMode.None);
#pragma warning restore 0618
#else
        return Object.FindObjectsOfType<T>(includeInactive);
#endif
    }
}
