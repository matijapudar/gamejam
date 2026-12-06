using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Efekat Zemljotres:
///  - kamera se trese (quakeShakeStrength, quakeDuration)
///  - quakeSegmentsToBreak nasumicnih grana sa canBreak = true kratko zatrepce pa pukne
///  - quakeDebrisCount ostataka (Debris) padne odozgo, rasporedjeno kroz trajanje
<<<<<<< HEAD
///  - slomljene grane OSTAJU slomljene do kraja nivoa (ne vracaju se); vraca se samo grana koja je jos trepcala kad je efekat prekinut
/// Igrac, burad i pecurke na slomljenoj grani padnu sami (fizika).
/// Stoji na objektu Effects, pokrece ga EffectManager.
/// </summary>
// Odluka: slomljena grana nestaje trajno (nova scena / restart je vraca).
=======
///  - tresenje, pucanje grana i ostaci traju quakeShakeDuration (pocetak efekta)
///  - rupe ostaju do kraja efekta (quakeDuration), pa se grane vrate (Restore)
///  - delovi grane kod merdevina se ne lome (da uvek moze da se stigne do gorile)
/// Igrac, burad i pecurke na slomljenoj grani padnu sami (fizika).
/// Stoji na objektu Effects, pokrece ga EffectManager.
/// </summary>
>>>>>>> 96b3b7b94ac7c34dd7e61d4afb3ae47d65845bfd
public class Earthquake : MonoBehaviour
{
    [Tooltip("Prefabi ostataka (vise = raznovrsnije). Prazno = bez ostataka.")]
    [SerializeField] Debris[] debrisPrefabs;
    [Tooltip("Koliko sekundi grana trepce pre nego sto pukne.")]
    [SerializeField] float crackTime = 0.45f;
    [Tooltip("Grane pucaju u prvom delu zemljotresa (0.5 = u prvoj polovini).")]
    [Range(0f, 1f)] [SerializeField] float breakWindow = 0.5f;
    [Tooltip("Ostaci padaju u ovom delu zemljotresa.")]
    [Range(0f, 1f)] [SerializeField] float debrisWindow = 0.85f;
    [Tooltip("Koliko iznad vrha ekrana se ostaci pojave.")]
    [SerializeField] float debrisSpawnHeight = 1f;
    [Tooltip("Delovi grane ovoliko blizu merdevina (levo-desno) se ne lome.")]
    [SerializeField] float ladderSafeDistance = 0.6f;

    readonly List<PlatformSegment> broken = new List<PlatformSegment>();
    bool active;

    public bool IsActive { get { return active; } }

    public void Begin()
    {
        End(); // za svaki slucaj, ako je prethodni ostao
        var c = GameConfig.I;
        active = true;

        CameraFX fx = CameraFX.Get();
        if (fx != null) fx.Shake(c.quakeShakeStrength, c.quakeShakeDuration);

        // nasumicne grane koje smeju da puknu
        List<PlatformSegment> pool = new List<PlatformSegment>();
        foreach (PlatformSegment s in PlatformSegment.All)
            if (s != null && s.canBreak && !s.IsBroken && !NearLadder(s)) pool.Add(s);

        int n = Mathf.Min(c.quakeSegmentsToBreak, pool.Count);
        float window = Mathf.Max(0f, c.quakeShakeDuration * breakWindow - crackTime);
        for (int i = 0; i < n; i++)
        {
            int k = Random.Range(0, pool.Count);
            PlatformSegment s = pool[k];
            pool.RemoveAt(k);
            s.Crack(Random.Range(0f, window), crackTime);
            broken.Add(s);
        }

        if (debrisPrefabs != null && debrisPrefabs.Length > 0)
            for (int i = 0; i < c.quakeDebrisCount; i++)
                StartCoroutine(SpawnDebris(Random.Range(0f, c.quakeShakeDuration * debrisWindow)));
    }

    public void End()
    {
        StopAllCoroutines();
        // grane koje su vec pukle ostaju pukle; samo one koje jos trepcu (efekat prekinut) se vrate
        foreach (PlatformSegment s in broken) if (s != null && !s.IsBroken) s.Restore();
        broken.Clear();
        if (active && CameraFX.Instance != null) CameraFX.Instance.StopShake();
        active = false;
    }

    // deo grane na kome stoje merdevine (gore ili dole) ne sme da pukne
    bool NearLadder(PlatformSegment s)
    {
        Vector3 p = s.transform.position;
        foreach (Climbable l in Climbable.All)
        {
            if (l == null) continue;
            if (Mathf.Abs(p.x - l.CenterX) > ladderSafeDistance) continue;
            if (Mathf.Abs(p.y - l.TopY) < 0.6f || Mathf.Abs(p.y - l.BottomY) < 0.6f) return true;
        }
        return false;
    }

    IEnumerator SpawnDebris(float delay)
    {
        yield return new WaitForSeconds(delay);
        Rect view = WorldUtil.ViewRect(0f);
        Vector3 pos = new Vector3(Random.Range(view.xMin + 0.5f, view.xMax - 0.5f), view.yMax + debrisSpawnHeight, 0f);
        Debris prefab = debrisPrefabs[Random.Range(0, debrisPrefabs.Length)];
        if (prefab != null) Instantiate(prefab, pos, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
    }
}
