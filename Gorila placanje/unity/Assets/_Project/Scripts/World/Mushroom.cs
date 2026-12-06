using UnityEngine;

/// <summary>
/// Pecurka: kad igrac dodje do nje, vraca glad i okida GameEvents.MushroomEaten
/// (Dev B-ov EffectManager slusa taj event i pokrece nasumican efekat).
/// Prefab: sprite + (preporuka) Rigidbody2D sa malim kolajderom na layeru "Pickup"
/// koji se sudara samo sa "Platform" - tako padne ako zemljotres odlomi granu ispod nje.
/// </summary>
public class Mushroom : MonoBehaviour
{
    [SerializeField] float lifetime = 25f;
    [SerializeField] float blinkBefore = 3f;
    [SerializeField] SpriteRenderer visual;
    [SerializeField] GameObject eatEffectPrefab; // opciono

    float age;
    PlayerStats player;

    bool Playing { get { return GameManager.Instance == null || GameManager.Instance.State == GameState.Playing; } }

    void Awake()
    {
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
    }

    void Update()
    {
        if (!Playing) return;
        age += Time.deltaTime;

        if (visual != null && lifetime - age < blinkBefore) visual.enabled = Mathf.Repeat(age, 0.2f) > 0.1f;
        if (age >= lifetime || transform.position.y < -50f) { Destroy(gameObject); return; }

        if (player == null && PlayerController.Instance != null) player = PlayerController.Instance.GetComponent<PlayerStats>();
        if (player == null || player.IsDead) return;

        var c = GameConfig.I;
        if (Vector2.Distance(player.transform.position, transform.position) < c.mushroomPickupRadius)
        {
            player.Eat(c.mushroomHunger);
            if (eatEffectPrefab != null) Instantiate(eatEffectPrefab, transform.position, Quaternion.identity);
            GameEvents.RaiseMushroomEaten(transform.position);
            Destroy(gameObject);
        }
    }
}
