#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Jedan klik: Gorila -> Podesi scenu.
/// Pravi prefabe (bure, gorilino bure, bacano bure, ostaci, pecurka), podesava gorilu, igraca,
/// pecurke, efekte, vatru, GameManager, SoundBinder i Collision Matrix. Moze da se pokrene vise puta.
/// </summary>
public static class GorilaSetup
{
    const string PrefabDir = "Assets/Prefabs";

    [MenuItem("Gorila/Podesi scenu")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("[Setup] Prvo ugasi Play pa pokreni."); return; }

        int player = L("Player"), platform = L("Platform"), ladder = L("Ladder"), barrel = L("Barrel"),
            thrown = L("ThrownBarrel"), boss = L("Boss"), pickup = L("Pickup");
        if (player < 0 || platform < 0 || ladder < 0 || barrel < 0 || thrown < 0 || boss < 0 || pickup < 0)
        {
            Debug.LogError("[Setup] Nedostaje neki layer (Player, Platform, Ladder, Barrel, ThrownBarrel, Boss, Pickup).");
            return;
        }

        if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets", "Prefabs");

        SetupMatrix(new[] { player, platform, ladder, barrel, thrown, boss, pickup });

        Sprite barrelSpr = LoadSprite("Assets/Sprites/Obstacles/barrel.png");
        Sprite shroomSpr = LoadSprite("Assets/Sprites/Obstacles/shroom.png");
        Sprite grassSpr = LoadSprite("Assets/Sprites/Ground/grass_middle.png");
        Sprite grassCorner = LoadSprite("Assets/Sprites/Ground/grass_corner.png");
        Sprite whiteSpr = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (barrelSpr == null || shroomSpr == null) Debug.LogWarning("[Setup] Nisam nasao barrel.png ili shroom.png u Assets/Sprites/Obstacles.");

        // ---------- prefabi ----------
        GameObject thrownPrefab = MakeThrownBarrel(thrown, barrelSpr);
        GameObject barrelPrefab = MakeBarrel(barrel, barrelSpr);
        GameObject gorBarrelPrefab = MakeGorillaBarrel(barrel, barrelSpr);
        GameObject debris1 = MakeDebris("Debris_A", barrel, grassSpr, 0.35f);
        GameObject debris2 = MakeDebris("Debris_B", barrel, grassCorner != null ? grassCorner : grassSpr, 0.3f);
        GameObject mushroomPrefab = MakeMushroom(pickup, shroomSpr);

        // ---------- scena ----------
        Scene scene = SceneManager.GetActiveScene();
        PlayerController pc = Object.FindFirstObjectByType<PlayerController>();
        if (pc == null) { Debug.LogError("[Setup] Nema PlayerController u sceni (mario)."); return; }

        SetupPlayer(pc.gameObject, thrownPrefab, barrel, barrelSpr);

        GameObject gorilla = SetupGorilla(boss, barrelPrefab, gorBarrelPrefab);

        Transform floor1 = GameObject.Find("start") != null ? GameObject.Find("start").transform : null;
        Bounds floorB = floor1 != null ? ChildBounds(floor1) : new Bounds(new Vector3(0f, -4.75f, 0f), new Vector3(18f, 0.5f, 1f));
        Vector3 playerStart = pc.transform.position;

        GameObject gm = FindOrCreate("GameManager");
        if (gm.GetComponent<GameManager>() == null) gm.AddComponent<GameManager>();

        GameObject oldFire = GameObject.Find("Fire");
        if (oldFire != null) Object.DestroyImmediate(oldFire);   // vatra nam ne treba

        Vector3 gPos = gorilla != null ? gorilla.transform.position : new Vector3(-7.9f, 3f, 0f);
        GameObject house = FindOrCreate("HouseZone");
        house.transform.position = gPos + new Vector3(1.5f, 1.2f, 0f);
        BoxCollider2D hz = GetOrAdd<BoxCollider2D>(house);
        hz.isTrigger = true; hz.size = new Vector2(6f, 3.5f);

        GameObject spawner = FindOrCreate("MushroomSpawner");
        spawner.transform.position = new Vector3(-1.5f, 1.0f, 0f);
        var ms = GetOrAdd<MushroomSpawner>(spawner);
        SetObjArray(ms, "prefabs", new Object[] { mushroomPrefab.GetComponent<Mushroom>() });
        SetVec2(ms, "areaSize", new Vector2(20f, 14f));
        SetLayerMask(ms, "platformMask", 1 << platform);
        SetObjArray(ms, "noSpawnZones", new Object[] { hz });

        GameObject fx = FindOrCreate("Effects");
        var swap = GetOrAdd<SwapEffect>(fx);
        var lad = GetOrAdd<LadderShuffle>(fx);
        var quake = GetOrAdd<Earthquake>(fx);
        var em = GetOrAdd<EffectManager>(fx);

        GameObject sp = FindOrCreate("SwapPlayerPoint");
        sp.transform.position = gPos + new Vector3(2.4f, 0.1f, 0f);
        GameObject sg = FindOrCreate("SwapGorillaPoint");
        sg.transform.position = playerStart;
        SetRef(swap, "playerPoint", sp.transform);
        SetRef(swap, "gorillaPoint", sg.transform);
        SetObjArray(quake, "debrisPrefabs", new Object[] { debris1.GetComponent<Debris>(), debris2.GetComponent<Debris>() });
        SetRef(em, "swap", swap);
        SetRef(em, "ladders", lad);
        SetRef(em, "quake", quake);
        SetBool(em, "allowLadders", false);   // dok nema LadderSlot-ova

        GameObject snd = FindOrCreate("SoundBinder");
        if (snd.GetComponent<SoundBinder>() == null) snd.AddComponent<SoundBinder>();

        Camera cam = Camera.main;
        if (cam != null && cam.GetComponent<CameraFX>() == null) cam.gameObject.AddComponent<CameraFX>();

        // gorilin pogodak nema smisla bez AimOffset-a
        if (gorilla != null)
        {
            var cfg = Resources.Load<GameConfig>("GameConfig");
            if (cfg != null)
            {
                Bounds gb = ChildBounds(gorilla.transform);
                SerializedObject so = new SerializedObject(cfg);
                SerializedProperty p = so.FindProperty("bossAimOffset");
                if (p != null) { p.vector2Value = new Vector2(0f, gb.center.y - gorilla.transform.position.y); so.ApplyModifiedProperties(); EditorUtility.SetDirty(cfg); }
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Setup] GOTOVO. Scena podesena i sacuvana. Pritisni Play i Enter.");
    }

    // ================= matrica =================

    static void SetupMatrix(int[] ids)
    {
        // ids: Player, Platform, Ladder, Barrel, ThrownBarrel, Boss, Pickup
        int P = ids[0], Pl = ids[1], La = ids[2], Ba = ids[3], Th = ids[4], Bo = ids[5], Pi = ids[6];
        var allowed = new HashSet<long>();
        void Allow(int a, int b) { allowed.Add(Key(a, b)); }
        Allow(P, Pl); Allow(P, La); Allow(P, Ba); Allow(P, Bo);
        Allow(Ba, Pl); Allow(Th, Bo); Allow(Pi, Pl);
        for (int i = 0; i < ids.Length; i++)
            for (int j = i; j < ids.Length; j++)
                Physics2D.IgnoreLayerCollision(ids[i], ids[j], !allowed.Contains(Key(ids[i], ids[j])));
    }

    static long Key(int a, int b) { return a < b ? a * 100L + b : b * 100L + a; }

    // ================= prefabi =================

    static GameObject MakeThrownBarrel(int layer, Sprite spr)
    {
        GameObject go = new GameObject("ThrownBarrel");
        go.layer = layer;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic; rb.gravityScale = 0f;
        CircleCollider2D c = go.AddComponent<CircleCollider2D>(); c.radius = 0.35f; c.isTrigger = true;
        go.AddComponent<ThrownBarrel>();
        AddVisual(go, spr, 0.8f, layer, 6);
        return Save(go);
    }

    static GameObject MakeBarrel(int layer, Sprite spr)
    {
        GameObject go = new GameObject("Barrel");
        go.layer = layer;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic; rb.gravityScale = 2f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        CircleCollider2D c = go.AddComponent<CircleCollider2D>(); c.radius = 0.4f;
        go.AddComponent<Barrel>();
        AddVisual(go, spr, 0.8f, layer, 5);
        return Save(go);
    }

    static GameObject MakeGorillaBarrel(int layer, Sprite spr)
    {
        GameObject go = new GameObject("GorillaBarrel");
        go.layer = layer;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic; rb.gravityScale = 1.5f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        CircleCollider2D c = go.AddComponent<CircleCollider2D>(); c.radius = 0.35f; c.isTrigger = true;
        go.AddComponent<GorillaBarrel>();
        AddVisual(go, spr, 0.7f, layer, 5);
        return Save(go);
    }

    static GameObject MakeDebris(string name, int layer, Sprite spr, float size)
    {
        GameObject go = new GameObject(name);
        go.layer = layer;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic; rb.gravityScale = 1.5f;
        BoxCollider2D c = go.AddComponent<BoxCollider2D>(); c.size = new Vector2(size, size); c.isTrigger = true;
        go.AddComponent<Debris>();
        AddVisual(go, spr, size, layer, 5);
        return Save(go);
    }

    static GameObject MakeMushroom(int layer, Sprite spr)
    {
        GameObject go = new GameObject("Mushroom");
        go.layer = layer;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic; rb.gravityScale = 2f; rb.freezeRotation = true;
        CircleCollider2D c = go.AddComponent<CircleCollider2D>(); c.radius = 0.22f; c.offset = new Vector2(0f, 0.22f);
        go.AddComponent<Mushroom>();
        GameObject v = AddVisual(go, spr, 0.6f, layer, 4);
        if (v != null && spr != null) v.transform.localPosition = new Vector3(0f, spr.bounds.extents.y * v.transform.localScale.y, 0f);
        return Save(go);
    }

    static GameObject AddVisual(GameObject root, Sprite spr, float targetSize, int layer, int order)
    {
        GameObject v = new GameObject("Visual");
        v.layer = layer;
        v.transform.SetParent(root.transform, false);
        SpriteRenderer sr = v.AddComponent<SpriteRenderer>();
        sr.sprite = spr; sr.sortingOrder = order;
        if (spr != null)
        {
            float s = targetSize / Mathf.Max(spr.bounds.size.x, spr.bounds.size.y);
            v.transform.localScale = new Vector3(s, s, 1f);
        }
        return v;
    }

    static GameObject Save(GameObject go)
    {
        string path = PrefabDir + "/" + go.name + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ================= igrac =================

    static void SetupPlayer(GameObject mario, GameObject thrownPrefab, int barrelLayer, Sprite barrelSpr)
    {
        var pc = mario.GetComponent<PlayerController>();
        var stats = GetOrAdd<PlayerStats>(mario);
        var carry = GetOrAdd<PlayerCarry>(mario);
        var anim = GetOrAdd<PlayerAnimation>(mario);

        SpriteRenderer sr = mario.GetComponent<SpriteRenderer>();
        if (sr == null) sr = mario.GetComponentInChildren<SpriteRenderer>();
        Animator an = mario.GetComponent<Animator>();
        if (an == null) an = mario.GetComponentInChildren<Animator>();

        Transform tp = ChildOrCreate(mario.transform, "ThrowPoint", new Vector3(0f, 1.0f, 0f));
        Transform ap = ChildOrCreate(mario.transform, "ArrowPivot", new Vector3(0f, 1.0f, 0f));
        if (ap.Find("Arrow") == null)
        {
            GameObject a = new GameObject("Arrow");
            a.transform.SetParent(ap, false);
            a.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            a.transform.localScale = new Vector3(0.08f, 0.8f, 1f);
            SpriteRenderer asr = a.AddComponent<SpriteRenderer>();
            asr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            asr.color = new Color(1f, 0.9f, 0.2f); asr.sortingOrder = 10;
        }
        Transform cb = mario.transform.Find("CarriedBarrel");
        if (cb == null)
        {
            GameObject c = new GameObject("CarriedBarrel");
            c.transform.SetParent(mario.transform, false);
            c.transform.localPosition = new Vector3(0f, 1.0f, 0f);
            SpriteRenderer csr = c.AddComponent<SpriteRenderer>();
            csr.sprite = barrelSpr; csr.sortingOrder = 8;
            if (barrelSpr != null) { float s = 0.6f / Mathf.Max(barrelSpr.bounds.size.x, barrelSpr.bounds.size.y); c.transform.localScale = new Vector3(s, s, 1f); }
            c.SetActive(false);
            cb = c.transform;
        }

        SetRef(carry, "controller", pc);
        SetRef(carry, "thrownBarrelPrefab", thrownPrefab.GetComponent<ThrownBarrel>());
        SetRef(carry, "throwPoint", tp);
        SetRef(carry, "arrowPivot", ap);
        SetRef(carry, "carriedVisual", cb.gameObject);
        SetLayerMask(carry, "barrelMask", 1 << barrelLayer);
        SetRef(stats, "visual", sr);
        SetRef(anim, "animator", an);
        SetRef(anim, "controller", pc);
        SetRef(anim, "carry", carry);
    }

    // ================= gorila =================

    static GameObject SetupGorilla(int bossLayer, GameObject barrelPrefab, GameObject gorBarrelPrefab)
    {
        GameObject existing = GameObject.Find("Gorilla");
        GameObject kong = GameObject.Find("kong");
        GameObject root = existing;

        if (root == null)
        {
            if (kong == null) { Debug.LogWarning("[Setup] Nema objekta 'kong' u sceni - gorila preskocena."); return null; }
            SpriteRenderer ksr = kong.GetComponent<SpriteRenderer>();
            Bounds kb = ksr != null ? ksr.bounds : new Bounds(kong.transform.position, Vector3.one);
            root = new GameObject("Gorilla");
            root.transform.position = new Vector3(kb.center.x, kb.min.y, 0f);
            kong.name = "Visual";
            kong.transform.SetParent(root.transform, true);
        }

        root.tag = "Boss";
        root.layer = bossLayer;

        Rigidbody2D rb = GetOrAdd<Rigidbody2D>(root);
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        Bounds b = ChildBounds(root.transform);
        BoxCollider2D col = GetOrAdd<BoxCollider2D>(root);
        col.isTrigger = false;
        col.size = new Vector2(Mathf.Max(0.5f, b.size.x * 0.8f), Mathf.Max(0.5f, b.size.y));
        col.offset = new Vector2(b.center.x - root.transform.position.x, b.center.y - root.transform.position.y);

        var health = GetOrAdd<GorillaHealth>(root);
        var ctrl = GetOrAdd<GorillaController>(root);

        Transform ls = ChildOrCreate(root.transform, "LeftSpawn", new Vector3(-1.2f, 0.5f, 0f));
        Transform rs = ChildOrCreate(root.transform, "RightSpawn", new Vector3(1.2f, 0.5f, 0f));
        Animator an = root.GetComponentInChildren<Animator>();
        SpriteRenderer sr = root.GetComponentInChildren<SpriteRenderer>();

        SetRef(ctrl, "barrelPrefab", barrelPrefab.GetComponent<Barrel>());
        SetRef(ctrl, "gorillaBarrelPrefab", gorBarrelPrefab.GetComponent<GorillaBarrel>());
        SetRef(ctrl, "leftSpawn", ls);
        SetRef(ctrl, "rightSpawn", rs);
        SetRef(ctrl, "health", health);
        SetRef(ctrl, "animator", an);
        SetRef(ctrl, "visual", sr);
        SetRef(health, "animator", an);
        return root;
    }

    // ================= pomocne =================

    static int L(string n) { return LayerMask.NameToLayer(n); }

    static Sprite LoadSprite(string path)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite s) return s;
        return null;
    }

    static GameObject FindOrCreate(string name)
    {
        GameObject g = GameObject.Find(name);
        return g != null ? g : new GameObject(name);
    }

    static T GetOrAdd<T>(GameObject g) where T : Component
    {
        T c = g.GetComponent<T>();
        return c != null ? c : g.AddComponent<T>();
    }

    static Transform ChildOrCreate(Transform parent, string name, Vector3 localPos)
    {
        Transform t = parent.Find(name);
        if (t != null) return t;
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        return g.transform;
    }

    static Bounds ChildBounds(Transform root)
    {
        SpriteRenderer[] rs = root.GetComponentsInChildren<SpriteRenderer>();
        if (rs.Length == 0) return new Bounds(root.position, Vector3.one);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    static SerializedProperty Prop(Object target, string field, out SerializedObject so)
    {
        so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) Debug.LogWarning("[Setup] Nema polja '" + field + "' na " + target.GetType().Name);
        return p;
    }

    static void SetRef(Object target, string field, Object value)
    {
        SerializedObject so; SerializedProperty p = Prop(target, field, out so);
        if (p == null) return;
        p.objectReferenceValue = value; so.ApplyModifiedProperties();
    }

    static void SetObjArray(Object target, string field, Object[] values)
    {
        SerializedObject so; SerializedProperty p = Prop(target, field, out so);
        if (p == null) return;
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedProperties();
    }

    static void SetBool(Object target, string field, bool v)
    {
        SerializedObject so; SerializedProperty p = Prop(target, field, out so);
        if (p == null) return;
        p.boolValue = v; so.ApplyModifiedProperties();
    }

    static void SetVec2(Object target, string field, Vector2 v)
    {
        SerializedObject so; SerializedProperty p = Prop(target, field, out so);
        if (p == null) return;
        p.vector2Value = v; so.ApplyModifiedProperties();
    }

    static void SetLayerMask(Object target, string field, int mask)
    {
        SerializedObject so; SerializedProperty p = Prop(target, field, out so);
        if (p == null) return;
        p.intValue = mask; so.ApplyModifiedProperties();
    }
}
#endif
