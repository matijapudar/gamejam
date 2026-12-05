using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Meni: Gorila / Napravi merdevine. Izmedju svaka dva susedna sprata postavlja po dve merdevine
/// (ili jednu ako je prostor uzak). Visine spratova meri sam (zrakom na tile-ove), pa radi i na kosim granama.
/// Ladder_1 i Ladder_2 (prizemlje -> prvi sprat) ostaju netaknute. Moze da se pokrene vise puta.
/// </summary>
public static class GorilaLadders
{
    // redosled spratova odozdo ka gore (imena roditelja tile-ova)
    static readonly string[] Floors = { "start", "start (1)", "start (2)", "start (3)", "start (4)", "finish" };

    [MenuItem("Gorila/Napravi merdevine")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Prvo zaustavi Play."); return; }

        int ladderLayer = LayerMask.NameToLayer("Ladder");
        int platformLayer = LayerMask.NameToLayer("Platform");
        if (ladderLayer < 0 || platformLayer < 0) { Debug.LogError("Nedostaje layer Ladder ili Platform."); return; }

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Obstacles/ladder_tile.png");
        if (sprite == null) { Debug.LogError("Nema Assets/Sprites/Obstacles/ladder_tile.png"); return; }

        // stari automatski
        GameObject old = GameObject.Find("AutoLadders");
        if (old != null) Object.DestroyImmediate(old);

        // roditelji spratova
        Transform[] parents = new Transform[Floors.Length];
        Bounds[] bounds = new Bounds[Floors.Length];
        for (int i = 0; i < Floors.Length; i++)
        {
            GameObject go = GameObject.Find(Floors[i]);
            if (go == null) { Debug.LogError("Nema sprata: " + Floors[i]); return; }
            parents[i] = go.transform;
            Collider2D[] cols = go.GetComponentsInChildren<Collider2D>();
            if (cols.Length == 0) { Debug.LogError("Sprat bez collidera: " + Floors[i]); return; }
            Bounds b = cols[0].bounds;
            for (int c = 1; c < cols.Length; c++) b.Encapsulate(cols[c].bounds);
            bounds[i] = b;
        }
        Physics2D.SyncTransforms();

        Transform holder = new GameObject("AutoLadders").transform;
        int made = 0;

        // par 0 (prizemlje -> prvi sprat) vec ima Ladder_1 i Ladder_2
        for (int k = 1; k < Floors.Length - 1; k++)
        {
            Transform low = parents[k], up = parents[k + 1];
            float lo = Mathf.Max(bounds[k].min.x, bounds[k + 1].min.x) + 1.0f;
            float hi = Mathf.Min(bounds[k].max.x, bounds[k + 1].max.x) - 1.0f;
            float w = hi - lo;
            if (w < 0f) { Debug.LogWarning("Spratovi " + low.name + " i " + up.name + " se ne preklapaju dovoljno."); continue; }

            List<float> xs = new List<float>();
            if (w >= 3f) { xs.Add(lo + 0.15f * w); xs.Add(lo + 0.85f * w); }
            else xs.Add(lo + 0.5f * w);

            for (int n = 0; n < xs.Count; n++)
            {
                float x = xs[n];
                float yLow, yUp;
                if (!Surface(x, low, platformLayer, out yLow) || !Surface(x, up, platformLayer, out yUp))
                {
                    Debug.LogWarning("Nema tla na x=" + x + " izmedju " + low.name + " i " + up.name);
                    continue;
                }
                MakeLadder("LadderAuto_" + k + "_" + n, holder, x, yLow, yUp, ladderLayer, sprite);
                made++;
            }
        }

        EditorSceneManager.MarkSceneDirty(holder.gameObject.scene);
        EditorSceneManager.SaveScene(holder.gameObject.scene);
        Debug.Log("Napravljeno merdevina: " + made + ". Scena sacuvana.");
    }

    static bool Surface(float x, Transform floor, int platformLayer, out float y)
    {
        y = 0f;
        RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(x, 20f), Vector2.down, 40f, 1 << platformLayer);
        bool found = false;
        for (int i = 0; i < hits.Length; i++)
        {
            Transform t = hits[i].collider.transform;
            if (t.parent != floor) continue;
            if (!found || hits[i].point.y > y) { y = hits[i].point.y; found = true; }
        }
        return found;
    }

    static void MakeLadder(string name, Transform parent, float x, float yLow, float yUp, int layer, Sprite sprite)
    {
        const float topExtra = 0.3f;
        float bottom = yLow - 0.05f;
        float height = (yUp - yLow) + topExtra + 0.05f;

        GameObject go = new GameObject(name);
        go.layer = layer;
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, bottom + height * 0.5f, 0f);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.6f, height);
        box.offset = Vector2.zero;
        box.isTrigger = true;
        Climbable cl = go.AddComponent<Climbable>();
        cl.topExtra = topExtra;

        // izgled: sprite-ovi jedan iznad drugog (kao kod Ladder_1)
        float first = yLow + 0.12f;
        float last = yUp - 0.35f;
        int count = Mathf.Max(2, Mathf.RoundToInt((last - first) / 0.6f) + 1);
        float step = (last - first) / (count - 1);
        for (int i = 0; i < count; i++)
        {
            GameObject tile = new GameObject("ladder_tile (" + i + ")");
            tile.transform.SetParent(go.transform, false);
            tile.transform.position = new Vector3(x, first + step * i, 0f);
            tile.transform.localScale = new Vector3(0.4331f, 0.3287f, 1f);
            SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = (i == 0) ? -1 : 0;
        }
    }
}
