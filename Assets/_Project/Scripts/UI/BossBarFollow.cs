using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Traka zdravlja gorile (objekat "GorilaBar" u HUD-u) stoji iznad glave gorile i prati je
/// (i kad se gorila pomera u zameni mesta ili kad se kamera trese).
///
/// NISTA NE TREBA PODESAVATI U SCENI: skripta sama napravi sebe u svakoj sceni sa GameManager-om
/// i sama nadje traku po imenu i gorilu po tagu "Boss".
/// </summary>
[DefaultExecutionOrder(1000)]   // posle kamere
public class BossBarFollow : MonoBehaviour
{
    const string BarName = "GorilaBar";

    [Tooltip("Koliko iznad glave gorile (u jedinicama sveta).")]
    [SerializeField] float headGap = 0.18f;

    RectTransform bar;
    Collider2D bossCol;
    Transform boss;
    Canvas canvas;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureExists();
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode mode) { EnsureExists(); }

    static void EnsureExists()
    {
        if (Object.FindAnyObjectByType<GameManager>() == null) return;
        if (Object.FindAnyObjectByType<BossBarFollow>() != null) return;
        new GameObject("BossBarFollow").AddComponent<BossBarFollow>();
    }

    void Start()
    {
        foreach (RectTransform rt in WorldUtil.FindAll<RectTransform>(true))
            if (rt.name == BarName) { bar = rt; break; }
        if (bar == null) { Debug.LogWarning("BossBarFollow: nema objekta " + BarName); enabled = false; return; }

        canvas = bar.GetComponentInParent<Canvas>(true);
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0.5f);
        bar.pivot = new Vector2(0.5f, 0f);   // donja ivica trake je odmah iznad glave
        FindBoss();
    }

    void FindBoss()
    {
        GameObject g = GameObject.FindWithTag("Boss");
        if (g == null) return;
        boss = g.transform;
        bossCol = g.GetComponent<Collider2D>();
    }

    void LateUpdate()
    {
        if (bar == null) return;
        if (boss == null) FindBoss();
        Camera cam = Camera.main;
        if (boss == null || cam == null) return;

        float top = bossCol != null ? bossCol.bounds.max.y : boss.position.y + 1.6f;
        float x = bossCol != null ? bossCol.bounds.center.x : boss.position.x;
        Vector3 screen = cam.WorldToScreenPoint(new Vector3(x, top + headGap, boss.position.z));

        RectTransform parent = bar.parent as RectTransform;
        Camera uiCam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null;
        Vector3 world;
        if (parent != null && RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, screen, uiCam, out world))
            bar.position = world;
        bar.rotation = Quaternion.identity;
    }
}
