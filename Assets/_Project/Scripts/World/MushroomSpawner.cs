using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stvara pecurke na nasumicnim mestima na platformama, bez rucnog postavljanja tacaka:
/// bira nasumicnu tacku u pravougaoniku (areaSize oko ovog objekta), pusti zrak nadole
/// i stavi pecurku na prvu platformu koju pogodi. Radi sa bilo kakvom mapom.
/// Zone u kojima ne sme da se pojavi (npr. gorilina kucica) dodaj u noSpawnZones.
/// </summary>
public class MushroomSpawner : MonoBehaviour
{
    [SerializeField] Mushroom[] prefabs;                  // vise boja = vise prefaba
    [SerializeField] Vector2 areaSize = new Vector2(28f, 16f);
    [SerializeField] LayerMask platformMask;
    [SerializeField] Collider2D[] noSpawnZones;
    [SerializeField] int startCount = 2;
    [SerializeField] int maxAlive = 3;
    [SerializeField] Vector2 spawnInterval = new Vector2(6f, 9f);
    [SerializeField] float minDistFromPlayer = 3f;
    [SerializeField] float minDistBetween = 2.5f;
    [SerializeField] float heightOffset = 0.02f;

    readonly List<Mushroom> alive = new List<Mushroom>();
    float timer;

    bool Playing { get { return GameManager.Instance == null || GameManager.Instance.State == GameState.Playing; } }

    void Awake()
    {
        if (platformMask.value == 0)
        {
            int l = LayerMask.NameToLayer("Platform");
            if (l >= 0) platformMask = 1 << l;
        }
    }

    void Start()
    {
        for (int i = 0; i < startCount; i++) TrySpawn();
        timer = Random.Range(spawnInterval.x, spawnInterval.y);
    }

    void Update()
    {
        if (!Playing) return;
        alive.RemoveAll(m => m == null);
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            if (alive.Count < maxAlive) TrySpawn();
            timer = Random.Range(spawnInterval.x, spawnInterval.y);
        }
    }

    public bool TrySpawn()
    {
        if (prefabs == null || prefabs.Length == 0) return false;
        Vector2 c = transform.position;
        Vector2 half = areaSize * 0.5f;

        for (int attempt = 0; attempt < 30; attempt++)
        {
            float x = c.x + Random.Range(-half.x, half.x);
            float y = c.y + Random.Range(-half.y, half.y);
            RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, y), Vector2.down, areaSize.y, platformMask);
            if (hit.collider == null) continue;

            Vector2 pos = hit.point + Vector2.up * heightOffset;
            if (InNoSpawnZone(pos)) continue;
            if (PlayerController.Instance != null &&
                Vector2.Distance(PlayerController.Instance.transform.position, pos) < minDistFromPlayer) continue;
            if (TooCloseToOthers(pos)) continue;

            Mushroom prefab = prefabs[Random.Range(0, prefabs.Length)];
            alive.Add(Instantiate(prefab, pos, Quaternion.identity));
            return true;
        }
        return false;
    }

    bool InNoSpawnZone(Vector2 p)
    {
        if (noSpawnZones == null) return false;
        foreach (Collider2D z in noSpawnZones)
            if (z != null && z.OverlapPoint(p)) return true;
        return false;
    }

    bool TooCloseToOthers(Vector2 p)
    {
        foreach (Mushroom m in alive)
            if (m != null && Vector2.Distance(m.transform.position, p) < minDistBetween) return true;
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.8f, 0.6f);
        Gizmos.DrawWireCube(transform.position, areaSize);
    }
}
