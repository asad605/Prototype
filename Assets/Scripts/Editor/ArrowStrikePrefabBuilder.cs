#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class ArrowStrikePrefabBuilder
{
    const string PrefabFolder    = "Assets/Prefabs";
    const string MaterialsFolder = "Assets/Prefabs/Materials";
    const string ResourcesFolder = "Assets/Resources";

    [MenuItem("Arrow Strike/Build Prefabs")]
    public static void Build()
    {
        EnsureFolder(PrefabFolder);
        EnsureFolder(MaterialsFolder);
        EnsureFolder(ResourcesFolder);

        var db = ScriptableObject.CreateInstance<PrefabDatabase>();

        db.projectile       = BuildProjectile();
        db.player           = BuildPlayer();

        db.enemyGrunt       = BuildEnemyGrunt();
        db.enemyShielder    = BuildEnemyShielder();
        db.enemySniper      = BuildEnemySniper();

        db.bossCyclone      = BuildBossCyclone();
        db.bossStomper      = BuildBossStomper();

        db.towerRanger      = BuildTower(TowerKind.Ranger);
        db.towerFrost       = BuildTower(TowerKind.Frost);
        db.towerFire        = BuildTower(TowerKind.Fire);
        db.towerSlot        = BuildTowerSlot();

        db.resourceDrop     = BuildResourceDrop();
        db.abilityCardDrop  = BuildAbilityCardDrop();
        db.skinDrop         = BuildSkinDrop();

        db.arenaFloor       = BuildArenaFloor();
        db.arenaWall        = BuildArenaWall();
        db.arenaLight       = BuildArenaLight();

        var dbPath = $"{ResourcesFolder}/PrefabDatabase.asset";
        var existing = AssetDatabase.LoadAssetAtPath<PrefabDatabase>(dbPath);
        if (existing != null) AssetDatabase.DeleteAsset(dbPath);
        AssetDatabase.CreateAsset(db, dbPath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        PrefabDatabase.ClearCache();

        Debug.Log($"[Arrow Strike] Prefab build complete — saved database to {dbPath}");
        EditorUtility.FocusProjectWindow();
        Selection.activeObject = db;
    }

    // ---------- helpers ----------

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        var leaf = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    static Material SaveMaterial(string name, Color color, bool unlit = false)
    {
        var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var mat = new Material(shader) { color = color, name = name };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        var path = $"{MaterialsFolder}/{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static GameObject SavePrefab(GameObject go, string name)
    {
        var path = $"{PrefabFolder}/{name}.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) AssetDatabase.DeleteAsset(path);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ---------- core prefabs ----------

    static GameObject BuildProjectile()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Projectile";
        go.transform.localScale = Vector3.one * 0.35f;

        var col = go.GetComponent<Collider>();
        col.isTrigger = true;

        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        go.AddComponent<Projectile>();
        go.GetComponent<Renderer>().sharedMaterial = SaveMaterial("Projectile_Placeholder", Color.white, unlit: true);
        return SavePrefab(go, "Projectile");
    }

    static GameObject BuildPlayer()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Player";
        go.tag = "Player";
        go.transform.localScale = Vector3.one;

        var rb = go.AddComponent<Rigidbody>();
        rb.freezeRotation = true;
        rb.linearDamping = 8f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        go.AddComponent<PlayerController>();
        go.AddComponent<Health>();
        go.AddComponent<PlayerAbilities>();
        go.AddComponent<PlayerAutoShoot>();
        go.AddComponent<PlayerSkin>();
        var bar = go.AddComponent<HealthBar>();
        bar.fillColor = new Color(0.25f, 1f, 0.4f);

        go.GetComponent<Renderer>().sharedMaterial = SaveMaterial("Player_Body", new Color(0.30f, 0.95f, 0.45f));
        return SavePrefab(go, "Player");
    }

    // ---------- enemies ----------

    static GameObject BuildEnemyGrunt()
    {
        var go = BuildEnemyBase("Enemy_Grunt", new Color(0.9f, 0.28f, 0.28f), Vector3.one);
        var grunt = go.AddComponent<GruntEnemy>();
        grunt.speed = 5f; grunt.preferredDistance = 0.3f; grunt.fireRate = 1f;
        return SavePrefab(go, "Enemy_Grunt");
    }

    static GameObject BuildEnemyShielder()
    {
        var go = BuildEnemyBase("Enemy_Shielder", new Color(0.7f, 0.75f, 0.3f), Vector3.one);
        var sh = go.AddComponent<ShielderEnemy>();
        sh.speed = 2.8f; sh.preferredDistance = 9f; sh.fireRate = 0.7f;
        return SavePrefab(go, "Enemy_Shielder");
    }

    static GameObject BuildEnemySniper()
    {
        var go = BuildEnemyBase("Enemy_Sniper", new Color(0.55f, 0.35f, 1f), Vector3.one);
        var sn = go.AddComponent<SniperEnemy>();
        sn.speed = 2.2f; sn.preferredDistance = 15f; sn.fireRate = 0.45f;
        return SavePrefab(go, "Enemy_Sniper");
    }

    static GameObject BuildBossCyclone()
    {
        var go = BuildEnemyBase("Boss_Cyclone", new Color(1f, 0.25f, 0.55f), Vector3.one * 1.9f);
        var cb = go.AddComponent<CycloneBoss>();
        cb.speed = 1.8f; cb.preferredDistance = 13f; cb.fireRate = 0.5f;

        var bar = go.GetComponent<HealthBar>();
        bar.offset = new Vector3(0f, 3.5f, 0f);
        bar.width = 3.2f;
        bar.thickness = 0.4f;
        return SavePrefab(go, "Boss_Cyclone");
    }

    static GameObject BuildBossStomper()
    {
        var go = BuildEnemyBase("Boss_Stomper", new Color(1f, 0.45f, 0.15f), Vector3.one * 1.9f);
        var sb = go.AddComponent<StomperBoss>();
        sb.speed = 2.2f; sb.preferredDistance = 10f; sb.fireRate = 0.4f;

        var bar = go.GetComponent<HealthBar>();
        bar.offset = new Vector3(0f, 3.5f, 0f);
        bar.width = 3.2f;
        bar.thickness = 0.4f;
        return SavePrefab(go, "Boss_Stomper");
    }

    static GameObject BuildEnemyBase(string name, Color color, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = name;
        go.transform.localScale = scale;
        go.AddComponent<Rigidbody>();
        go.AddComponent<Loot>();
        go.AddComponent<Health>();
        var bar = go.AddComponent<HealthBar>();
        bar.fillColor = new Color(1f, 0.3f, 0.3f);
        go.GetComponent<Renderer>().sharedMaterial = SaveMaterial($"{name}_Body", color);
        return go;
    }

    // ---------- towers ----------

    static GameObject BuildTower(TowerKind kind)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = $"Tower_{kind}";
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.localScale = new Vector3(1.1f, 1.2f, 1.1f);
        go.GetComponent<Renderer>().sharedMaterial = SaveMaterial($"Tower_{kind}_Body", Tower.BodyColorFor(kind));
        // Tower component is added + Configured at runtime in TowerSlot.TryUnlock.
        return SavePrefab(go, $"Tower_{kind}");
    }

    static GameObject BuildTowerSlot()
    {
        var go = new GameObject("TowerSlot");
        go.AddComponent<TowerSlot>();

        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "SlotRing";
        ring.transform.SetParent(go.transform, false);
        ring.transform.localScale = new Vector3(2.4f, 0.05f, 2.4f);
        Object.DestroyImmediate(ring.GetComponent<Collider>());
        ring.GetComponent<Renderer>().sharedMaterial =
            SaveMaterial("TowerSlot_Ring", new Color(0.5f, 0.5f, 0.5f), unlit: true);

        return SavePrefab(go, "TowerSlot");
    }

    // ---------- drops ----------

    static GameObject BuildResourceDrop()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "ResourceDrop";
        go.transform.localScale = Vector3.one * 0.35f;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.AddComponent<ResourceDrop>();
        go.GetComponent<Renderer>().sharedMaterial =
            SaveMaterial("ResourceDrop_Placeholder", Color.white, unlit: true);
        return SavePrefab(go, "ResourceDrop");
    }

    static GameObject BuildAbilityCardDrop()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "AbilityCardDrop";
        go.transform.localScale = new Vector3(0.45f, 0.6f, 0.05f);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.AddComponent<AbilityCardDrop>();
        go.GetComponent<Renderer>().sharedMaterial =
            SaveMaterial("AbilityCardDrop_Body", new Color(1f, 0.95f, 0.4f), unlit: true);
        return SavePrefab(go, "AbilityCardDrop");
    }

    static GameObject BuildSkinDrop()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "SkinDrop";
        go.transform.localScale = Vector3.one * 0.55f;
        go.transform.rotation = Quaternion.Euler(35f, 45f, 0f);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.AddComponent<SkinDrop>();
        go.GetComponent<Renderer>().sharedMaterial =
            SaveMaterial("SkinDrop_Body", new Color(1f, 0.35f, 0.95f), unlit: true);
        return SavePrefab(go, "SkinDrop");
    }

    // ---------- arena ----------

    static GameObject BuildArenaFloor()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Arena_Floor";
        go.GetComponent<Renderer>().sharedMaterial =
            SaveMaterial("Arena_Floor_Body", new Color(0.18f, 0.19f, 0.22f));
        return SavePrefab(go, "Arena_Floor");
    }

    static GameObject BuildArenaWall()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Arena_Wall";
        go.GetComponent<Renderer>().sharedMaterial =
            SaveMaterial("Arena_Wall_Body", new Color(0.38f, 0.40f, 0.45f));
        return SavePrefab(go, "Arena_Wall");
    }

    static GameObject BuildArenaLight()
    {
        var go = new GameObject("Arena_Light");
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.shadows = LightShadows.Soft;
        go.transform.rotation = Quaternion.Euler(55f, 30f, 0f);
        return SavePrefab(go, "Arena_Light");
    }
}
#endif
