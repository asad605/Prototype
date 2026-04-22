using System.Collections.Generic;
using UnityEngine;

// Idempotent bootstrap — uses whatever scene objects already exist and creates anything missing.
// Run "Arrow Strike > Build Scene" from the menu to pre-populate the Hierarchy (recommended),
// or just add a single GameObject with this component and everything will be spawned at Play time.
public class GameBootstrap : MonoBehaviour
{
    [Header("Arena")]
    public Vector2 arenaSize = new Vector2(50f, 50f);
    public float wallHeight = 3f;

    [Header("Player defaults (applied each run)")]
    public float playerSpeed = 8f;
    public float playerHP = 100f;
    public float playerFireRate = 4f;
    public float playerRange = 16f;
    public float playerProjectileSpeed = 28f;
    public float playerProjectileDamage = 20f;

    [Header("Waves — Raid Arena")]
    public float raidDuration = 120f;

    [Header("Waves — Tower Siege")]
    public int siegeTotalWaves = 5;
    public int siegeBaseEnemiesPerWave = 4;

    void Awake()
    {
        if (GameSession.SelectedMode == GameMode.None)
        {
            EnsureMainMenu();
            return;
        }
        StartGame(GameSession.SelectedMode);
    }

    // ---------- ensure helpers ----------

    static T EnsureSingleton<T>(string name) where T : Component
    {
        var existing = FindFirstObjectByType<T>(FindObjectsInactive.Include);
        if (existing != null) return existing;
        var go = new GameObject(name);
        return go.AddComponent<T>();
    }

    void StartGame(GameMode mode)
    {
        EnsureSingleton<ProjectilePool>("ProjectilePool");
        EnsureSingleton<GameStats>("GameStats");
        EnsureSingleton<PerkChoiceController>("PerkChoiceController");

        EnsureArena();
        var player = EnsurePlayer();
        EnsureCamera(player.transform);
        var spawner = EnsureWaveSpawner(player.transform, mode);

        if (mode == GameMode.TowerSiege)
            EnsureTowerSlots();

        EnsureModeController(mode, player, spawner);
        EnsureHUD(player);
        EnsureJoystick();

        // Any stale MainMenu left in the scene should not be active mid-run.
        var menu = FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
        if (menu != null && GameSession.SelectedMode != GameMode.None)
            menu.gameObject.SetActive(false);
    }

    void EnsureMainMenu()
    {
        var existing = FindFirstObjectByType<MainMenu>(FindObjectsInactive.Include);
        if (existing != null) { existing.gameObject.SetActive(true); return; }
        var go = new GameObject("MainMenu");
        go.AddComponent<MainMenu>();
    }

    // ---------- arena ----------

    void EnsureArena()
    {
        if (GameObject.Find("Arena") != null || FindFirstObjectByType<Light>() != null && GameObject.Find("Floor") != null)
            return;

        var db = PrefabDatabase.Instance;
        float hx = arenaSize.x * 0.5f;
        float hz = arenaSize.y * 0.5f;

        BuildArenaPart(db?.arenaFloor, Vector3.zero, new Vector3(arenaSize.x, 0.5f, arenaSize.y), "Floor",
            new Color(0.18f, 0.19f, 0.22f));
        BuildArenaPart(db?.arenaWall, new Vector3(0f, wallHeight * 0.5f, hz),
            new Vector3(arenaSize.x, wallHeight, 1f), "Wall_N", new Color(0.38f, 0.40f, 0.45f));
        BuildArenaPart(db?.arenaWall, new Vector3(0f, wallHeight * 0.5f, -hz),
            new Vector3(arenaSize.x, wallHeight, 1f), "Wall_S", new Color(0.38f, 0.40f, 0.45f));
        BuildArenaPart(db?.arenaWall, new Vector3(hx, wallHeight * 0.5f, 0f),
            new Vector3(1f, wallHeight, arenaSize.y), "Wall_E", new Color(0.38f, 0.40f, 0.45f));
        BuildArenaPart(db?.arenaWall, new Vector3(-hx, wallHeight * 0.5f, 0f),
            new Vector3(1f, wallHeight, arenaSize.y), "Wall_W", new Color(0.38f, 0.40f, 0.45f));

        if (db != null && db.arenaLight != null)
            Instantiate(db.arenaLight).name = "ArenaLight";
        else
        {
            var lightGO = new GameObject("ArenaLight");
            var l = lightGO.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.1f;
            l.shadows = LightShadows.Soft;
            lightGO.transform.rotation = Quaternion.Euler(55f, 30f, 0f);
        }
    }

    void BuildArenaPart(GameObject prefab, Vector3 pos, Vector3 scale, string name, Color fallbackColor)
    {
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab, pos, Quaternion.identity);
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.position = pos;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", fallbackColor);
            mat.color = fallbackColor;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }
        go.name = name;
        go.transform.localScale = scale;
    }

    // ---------- player + camera ----------

    GameObject EnsurePlayer()
    {
        var existing = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
        GameObject player;
        if (existing != null)
        {
            player = existing.gameObject;
        }
        else
        {
            var db = PrefabDatabase.Instance;
            if (db != null && db.player != null)
            {
                player = Instantiate(db.player, new Vector3(0f, 1.2f, 0f), Quaternion.identity);
                player.name = "Player";
            }
            else
            {
                player = CreateFallbackPlayer();
            }
        }

        ApplyPlayerSettings(player);
        return player;
    }

    void ApplyPlayerSettings(GameObject player)
    {
        var pc = player.GetComponent<PlayerController>();
        if (pc != null) pc.speed = playerSpeed;

        var hp = player.GetComponent<Health>();
        if (hp != null) hp.Init(playerHP);

        var shoot = player.GetComponent<PlayerAutoShoot>();
        if (shoot != null)
        {
            shoot.fireRate = playerFireRate;
            shoot.range = playerRange;
            shoot.projectileSpeed = playerProjectileSpeed;
            shoot.damage = playerProjectileDamage;
        }

        if (player.GetComponent<PlayerAbilities>() == null) player.AddComponent<PlayerAbilities>();
        if (player.GetComponent<PlayerSkin>() == null) player.AddComponent<PlayerSkin>();
        if (player.GetComponent<HealthBar>() == null)
        {
            var bar = player.AddComponent<HealthBar>();
            bar.fillColor = new Color(0.25f, 1f, 0.4f);
        }
    }

    GameObject CreateFallbackPlayer()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Player";
        go.tag = "Player";
        go.transform.position = new Vector3(0f, 1.2f, 0f);
        var rb = go.AddComponent<Rigidbody>();
        rb.freezeRotation = true;
        rb.linearDamping = 8f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        go.AddComponent<PlayerController>();
        go.AddComponent<Health>();
        go.AddComponent<PlayerAutoShoot>();
        return go;
    }

    void EnsureCamera(Transform target)
    {
        GameObject camGO;
        if (Camera.main != null) camGO = Camera.main.gameObject;
        else
        {
            camGO = new GameObject("Main Camera");
            camGO.AddComponent<Camera>();
            camGO.AddComponent<AudioListener>();
            camGO.tag = "MainCamera";
        }
        var follow = camGO.GetComponent<TopDownCamera>();
        if (follow == null) follow = camGO.AddComponent<TopDownCamera>();
        if (follow.target == null) follow.target = target;
    }

    // ---------- gameplay ----------

    WaveSpawner EnsureWaveSpawner(Transform player, GameMode mode)
    {
        var spawner = FindFirstObjectByType<WaveSpawner>(FindObjectsInactive.Include);
        if (spawner == null)
        {
            var go = new GameObject("WaveSpawner");
            spawner = go.AddComponent<WaveSpawner>();
        }
        spawner.arenaSize = arenaSize;
        if (spawner.player == null) spawner.player = player;
        spawner.spawnInterval = 0.4f;
        if (mode == GameMode.RaidArena)
        {
            spawner.finite = false;
            spawner.baseEnemiesPerWave = 3;
            spawner.timeBetweenWaves = 3f;
        }
        else
        {
            spawner.finite = true;
            spawner.totalWaves = siegeTotalWaves;
            spawner.baseEnemiesPerWave = siegeBaseEnemiesPerWave;
            spawner.timeBetweenWaves = 6f;
        }
        return spawner;
    }

    void EnsureTowerSlots()
    {
        var existing = FindObjectsByType<TowerSlot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (existing.Length > 0) return;

        var db = PrefabDatabase.Instance;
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
            GameObject go;
            if (db != null && db.towerSlot != null)
                go = Instantiate(db.towerSlot, positions[i], Quaternion.identity);
            else
            {
                go = new GameObject();
                go.transform.position = positions[i];
                go.AddComponent<TowerSlot>();
            }
            go.name = $"TowerSlot_{kinds[i]}";
            var slot = go.GetComponent<TowerSlot>();
            slot.presetKind = kinds[i];
            slot.unlockCost = costs[i];
            slot.tier2Cost = costs[i] * 2;
            slot.tier3Cost = costs[i] * 4;
        }
    }

    void EnsureModeController(GameMode mode, GameObject player, WaveSpawner spawner)
    {
        if (mode == GameMode.RaidArena)
        {
            var raid = FindFirstObjectByType<RaidArenaController>(FindObjectsInactive.Include);
            if (raid == null)
            {
                var go = new GameObject("RaidArenaController");
                raid = go.AddComponent<RaidArenaController>();
            }
            raid.gameObject.SetActive(true);
            raid.duration = GameSession.RaidDuration > 0f ? GameSession.RaidDuration : raidDuration;
            raid.player = player;
        }
        else
        {
            var siege = FindFirstObjectByType<TowerSiegeController>(FindObjectsInactive.Include);
            if (siege == null)
            {
                var go = new GameObject("TowerSiegeController");
                siege = go.AddComponent<TowerSiegeController>();
            }
            siege.gameObject.SetActive(true);
            siege.spawner = spawner;
            siege.duration = GameSession.SiegeDuration > 0f ? GameSession.SiegeDuration : 360f;

            var panel = FindFirstObjectByType<TowerPanelUI>(FindObjectsInactive.Include);
            if (panel == null)
            {
                var go = new GameObject("TowerPanelUI");
                panel = go.AddComponent<TowerPanelUI>();
            }
            panel.gameObject.SetActive(true);
        }
    }

    // ---------- UI ----------

    void EnsureHUD(GameObject player)
    {
        var hud = FindFirstObjectByType<HUD>(FindObjectsInactive.Include);
        if (hud == null)
        {
            var go = new GameObject("HUD");
            hud = go.AddComponent<HUD>();
        }
        if (hud.player == null) hud.player = player;
    }

    void EnsureJoystick()
    {
        if (FindFirstObjectByType<VirtualJoystick>(FindObjectsInactive.Include) != null) return;
        var go = new GameObject("VirtualJoystick");
        go.AddComponent<VirtualJoystick>();
    }
}
