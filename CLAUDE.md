# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

Unity **6000.4.0f1** prototype for an arena wave-survival shooter (working title **Arrow Strike** — see `ARROW_STRIKE_GDD.pdf` at repo root). URP + Input System. Not under git; treat as a scratch/prototype project.

## Build & run

There are no CLI build/test commands — iterate in the Unity Editor:

1. Open `d:\SymmetricStudio\Dummy\Prototype` in Unity Hub (6000.4.0f1).
2. Open `Assets/Scenes/SampleScene.unity`.
3. Press Play. The scene is expected to contain a single empty GameObject with [GameBootstrap](Assets/Scripts/GameBootstrap.cs) attached — everything else (arena, player, camera, HUD, wave spawner) is constructed at runtime in `Awake()`.
4. Controls: WASD / arrows to move; auto-fire at nearest enemy in range; `R` restarts on Game Over.

No tests, no assembly definitions, no custom build scripts. Do not add a test framework or asmdefs without being asked.

## Architecture

Everything runs **procedurally from code** — no prefabs, no authored GameObjects beyond the bootstrap. Materials, meshes (Unity primitives), lights, walls, UI (IMGUI) are all created at runtime. Keep this style when adding features unless explicitly redirected.

Boot sequence ([GameBootstrap.cs:24-33](Assets/Scripts/GameBootstrap.cs#L24-L33)) is load-bearing:

1. `ProjectilePool` singleton — required before any `Shoot()` runs.
2. `GameStats` singleton — resource counters + kill count.
3. Arena (floor + 4 walls + directional light).
4. Player (Capsule + `Rigidbody` + `PlayerController` + `Health` + `PlayerAutoShoot` + `HealthBar`).
5. `TopDownCamera` attached to `Camera.main` (created if missing), targeting the player.
6. `WaveSpawner` + `HUD`.

Cross-cutting patterns to respect:

- **Singletons by `Instance` property**: [ProjectilePool.cs:6](Assets/Scripts/ProjectilePool.cs#L6) and [GameStats.cs:7](Assets/Scripts/GameStats.cs#L7). Always null-check `Instance` from callers — both null-out themselves in `OnDestroy`, and `Projectile.ReturnToPool()` falls back to `Destroy` when the pool is gone.
- **Projectile pooling**: never `Instantiate`/`Destroy` projectiles. Go through `ProjectilePool.Instance.Spawn(...)` / `.Return(...)`. The pool also caches materials by packed RGBA key ([ProjectilePool.cs:74-81](Assets/Scripts/ProjectilePool.cs#L74-L81)) — reuse colors rather than mutating per-shot to avoid cache bloat.
- **Friendly-fire filtering** lives in [Projectile.OnTriggerEnter](Assets/Scripts/Projectile.cs#L36-L48) and keys off `fromPlayer` + component type checks (`PlayerController` / `EnemyBase`). New actor types must slot into that check or they will shoot themselves.
- **Enemy AI** extends [EnemyBase](Assets/Scripts/EnemyBase.cs): base handles kiting toward `preferredDistance` and firing cadence; subclasses implement `Shoot()` only. Three concrete types exist (Straight / Spread / Burst). Wave composition is picked in [WaveSpawner.SpawnOne](Assets/Scripts/WaveSpawner.cs#L49-L105).
- **Component add-order matters on enemies**: [WaveSpawner.cs:95-102](Assets/Scripts/WaveSpawner.cs#L95-L102) adds `Health` **before** `HealthBar` because `HealthBar` has `[RequireComponent(typeof(Health))]` and would otherwise auto-add a second `Health`, leaving `OnDeath` unsubscribed. Preserve this ordering and the comment.
- **Death → loot flow**: `Health.OnDeath` → `WaveSpawner.OnEnemyDeath` → reads the enemy's `Loot` component → `ResourceDrop.Spawn` spawns a cube with magnet + bob + spin that self-collects on player proximity and calls `GameStats.AddResource`.
- **HUD** is IMGUI (`OnGUI`) in [HUD.cs](Assets/Scripts/HUD.cs), not UGUI/UI Toolkit. Game Over is detected by `player == null` (player GameObject is `Destroy`ed on death by `Health`).
- **Input** uses the new Input System package via `Keyboard.current` polling in `Update` ([PlayerController.cs:15-25](Assets/Scripts/PlayerController.cs#L15-L25), [HUD.cs:27-29](Assets/Scripts/HUD.cs#L27-L29)). `Assets/InputSystem_Actions.inputactions` exists but is not currently wired up.
- **URP shader lookup**: runtime material creation looks up `Universal Render Pipeline/Lit` or `.../Unlit` by name with a `Standard` / `Unlit/Color` fallback. If you add new runtime materials, follow the same fallback pattern.

## Known broken state (do not silently "fix")

The `ResourceType` enum has been renamed inconsistently mid-refactor. As of writing, the project **does not compile**:

- [GameStats.cs:3](Assets/Scripts/GameStats.cs#L3) declares `ResourceType { Arrow, Crystal, Shard }` with fields `arrows / crystals / shards`.
- [ResourceDrop.cs:85-91](Assets/Scripts/ResourceDrop.cs#L85-L91) matches the `Arrow / Crystal / Shard` names.
- [WaveSpawner.cs:73-87](Assets/Scripts/WaveSpawner.cs#L73-L87) still uses `ResourceType.Coin / Gem / Energy`.
- [HUD.cs:93-95](Assets/Scripts/HUD.cs#L93-L95) still reads `stats.coins / gems / energy`.

Before making unrelated changes, ask the user which naming is canonical (the GDD is titled *Arrow Strike*, which suggests `Arrow/Crystal/Shard` is the target). Align all four files together in one pass.
