#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ArrowStrikeSceneBuilder
{
    // Names we own. Removed before rebuilding to avoid duplicates.
    static readonly string[] ManagedNames =
    {
        "Arena", "Floor", "Wall_N", "Wall_S", "Wall_E", "Wall_W", "ArenaLight", "PrototypeLight",
        "Systems", "ProjectilePool", "GameStats", "PerkChoiceController",
        "Gameplay", "Player", "WaveSpawner",
        "RaidArenaController", "TowerSiegeController",
        "TowerSlots", "TowerSlot_Ranger", "TowerSlot_Frost", "TowerSlot_Fire",
        "UI", "HUD", "HUDCanvas", "VirtualJoystick", "TowerPanelUI", "MainMenu", "EventSystem",
        "Bootstrap",
    };

    [MenuItem("Arrow Strike/Build Scene")]
    public static void BuildScene()
    {
        var db = PrefabDatabase.Instance;
        if (db == null || db.player == null)
        {
            ArrowStrikePrefabBuilder.Build();
            PrefabDatabase.ClearCache();
            db = PrefabDatabase.Instance;
            if (db == null || db.player == null)
            {
                EditorUtility.DisplayDialog("Arrow Strike",
                    "Failed to load PrefabDatabase after build. Aborting.", "OK");
                return;
            }
        }

        if (!EditorUtility.DisplayDialog("Build Scene",
            "This will remove any existing Arrow Strike objects from the current scene and recreate them. Continue?",
            "Build", "Cancel"))
            return;

        CleanExisting();

        var arena = BuildArena(db);
        var systems = BuildSystems();
        var gameplay = BuildGameplay(db, out var player, out var spawner, out var slotsParent);
        var ui = BuildUI();
        var bootstrap = BuildBootstrap();

        // Make sure Main Camera exists with TopDownCamera looking at the player
        EnsureMainCamera(player.transform);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Arrow Strike] Scene built. Hit Play.");
        Selection.activeGameObject = bootstrap;
    }

    static void CleanExisting()
    {
        foreach (var name in ManagedNames)
        {
            while (true)
            {
                var go = GameObject.Find(name);
                if (go == null) break;
                Object.DestroyImmediate(go);
            }
        }
    }

    static GameObject InstantiateAsChild(GameObject prefab, Transform parent, string name)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        return go;
    }

    static GameObject BuildArena(PrefabDatabase db)
    {
        var arena = new GameObject("Arena");
        var size = new Vector2(50f, 50f);
        float wallH = 3f;
        float hx = size.x * 0.5f;
        float hz = size.y * 0.5f;

        var floor = InstantiateAsChild(db.arenaFloor, arena.transform, "Floor");
        floor.transform.position = Vector3.zero;
        floor.transform.localScale = new Vector3(size.x, 0.5f, size.y);

        PlaceWall(db, arena.transform, "Wall_N", new Vector3(0f, wallH * 0.5f,  hz), new Vector3(size.x, wallH, 1f));
        PlaceWall(db, arena.transform, "Wall_S", new Vector3(0f, wallH * 0.5f, -hz), new Vector3(size.x, wallH, 1f));
        PlaceWall(db, arena.transform, "Wall_E", new Vector3( hx, wallH * 0.5f, 0f), new Vector3(1f, wallH, size.y));
        PlaceWall(db, arena.transform, "Wall_W", new Vector3(-hx, wallH * 0.5f, 0f), new Vector3(1f, wallH, size.y));

        var light = InstantiateAsChild(db.arenaLight, arena.transform, "ArenaLight");
        light.transform.rotation = Quaternion.Euler(55f, 30f, 0f);

        return arena;
    }

    static void PlaceWall(PrefabDatabase db, Transform parent, string name, Vector3 pos, Vector3 scale)
    {
        var w = InstantiateAsChild(db.arenaWall, parent, name);
        w.transform.position = pos;
        w.transform.localScale = scale;
    }

    static GameObject BuildSystems()
    {
        var systems = new GameObject("Systems");
        AddEmpty(systems.transform, "ProjectilePool", typeof(ProjectilePool));
        AddEmpty(systems.transform, "GameStats",      typeof(GameStats));
        AddEmpty(systems.transform, "PerkChoiceController", typeof(PerkChoiceController));
        return systems;
    }

    static GameObject BuildGameplay(PrefabDatabase db, out GameObject player, out WaveSpawner spawner, out Transform slotsParent)
    {
        var gameplay = new GameObject("Gameplay");

        player = (GameObject)PrefabUtility.InstantiatePrefab(db.player, gameplay.transform);
        player.name = "Player";
        player.transform.position = new Vector3(0f, 1.2f, 0f);

        var spawnerGO = AddEmpty(gameplay.transform, "WaveSpawner", typeof(WaveSpawner));
        spawner = spawnerGO.GetComponent<WaveSpawner>();
        spawner.player = player.transform;

        AddEmpty(gameplay.transform, "RaidArenaController", typeof(RaidArenaController));
        AddEmpty(gameplay.transform, "TowerSiegeController", typeof(TowerSiegeController));

        slotsParent = new GameObject("TowerSlots").transform;
        slotsParent.SetParent(gameplay.transform);

        var positions = new[]
        {
            new Vector3(-12f, 0.3f,  12f),
            new Vector3( 12f, 0.3f,  12f),
            new Vector3(  0f, 0.3f, -14f),
        };
        var kinds = new[] { TowerKind.Ranger, TowerKind.Frost, TowerKind.Fire };
        var costs = new[] { 15, 25, 35 };

        for (int i = 0; i < positions.Length; i++)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(db.towerSlot, slotsParent);
            go.name = $"TowerSlot_{kinds[i]}";
            go.transform.position = positions[i];
            var slot = go.GetComponent<TowerSlot>();
            slot.presetKind = kinds[i];
            slot.unlockCost = costs[i];
            slot.tier2Cost = costs[i] * 2;
            slot.tier3Cost = costs[i] * 4;
        }

        return gameplay;
    }

    static GameObject BuildUI()
    {
        var ui = new GameObject("UI");

        var hudGO = AddEmpty(ui.transform, "HUD", typeof(HUD));
        var hud = hudGO.GetComponent<HUD>();
        hud.BuildCanvasHierarchy();
        EditorUtility.SetDirty(hud);

        var evtGO = new GameObject("EventSystem",
            typeof(UnityEngine.EventSystems.EventSystem),
            typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        evtGO.transform.SetParent(ui.transform, false);

        AddEmpty(ui.transform, "VirtualJoystick", typeof(VirtualJoystick));
        AddEmpty(ui.transform, "TowerPanelUI",    typeof(TowerPanelUI));
        AddEmpty(ui.transform, "MainMenu",        typeof(MainMenu));
        return ui;
    }

    [MenuItem("Arrow Strike/Build HUD Canvas")]
    public static void BuildHUDCanvas()
    {
        var hud = Object.FindFirstObjectByType<HUD>(FindObjectsInactive.Include);
        GameObject hudGO;
        if (hud == null)
        {
            hudGO = GameObject.Find("HUD");
            if (hudGO == null)
            {
                hudGO = new GameObject("HUD");
                var uiParent = GameObject.Find("UI");
                if (uiParent != null) hudGO.transform.SetParent(uiParent.transform, false);
            }
            hud = hudGO.GetComponent<HUD>();
            if (hud == null) hud = hudGO.AddComponent<HUD>();
        }
        else hudGO = hud.gameObject;

        // Destroy any existing child Canvas so we rebuild cleanly.
        var existing = hudGO.transform.Find("HUDCanvas");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        // Clear serialized refs so the builder populates fresh ones.
        hud.canvas = null;
        hud.statsPanel = null;
        hud.abilitiesPanel = null;
        hud.bossBannerText = null;
        hud.resultsOverlay = null;

        hud.BuildCanvasHierarchy();

        // Ensure an EventSystem exists in the scene so Button clicks work.
        if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include) == null)
        {
            var evtGO = new GameObject("EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            var uiParent = GameObject.Find("UI");
            if (uiParent != null) evtGO.transform.SetParent(uiParent.transform, false);
        }

        EditorUtility.SetDirty(hud);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Arrow Strike] HUD Canvas built under " + hudGO.name);
        Selection.activeGameObject = hudGO;
    }

    static GameObject BuildBootstrap()
    {
        var go = new GameObject("Bootstrap");
        go.AddComponent<GameBootstrap>();
        return go;
    }

    static void EnsureMainCamera(Transform player)
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            cam = go.GetComponent<Camera>();
        }
        var follow = cam.GetComponent<TopDownCamera>();
        if (follow == null) follow = cam.gameObject.AddComponent<TopDownCamera>();
        follow.target = player;
    }

    static GameObject AddEmpty(Transform parent, string name, params System.Type[] components)
    {
        var go = new GameObject(name, components);
        go.transform.SetParent(parent, false);
        return go;
    }
}
#endif
