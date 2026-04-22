using UnityEngine;

public enum TowerKind { Ranger, Frost, Fire }

public class Tower : MonoBehaviour
{
    public TowerKind kind;
    public int tier = 1;

    // Base stats — set on spawn
    public float baseRange = 12f;
    public float baseFireRate = 2f;
    public float baseDamage = 10f;
    public float projectileSpeed = 25f;

    // Kind-specific
    public float aoeRadius;        // Fire only
    public float slowFactor;       // Frost only
    public float slowDuration;     // Frost only

    public Color shotColor = Color.white;

    float nextShotTime;
    int shotCounter;

    public float Range    => baseRange    * RangeMul;
    public float FireRate => baseFireRate * FireRateMul;
    public float Damage   => baseDamage   * DamageMul;

    float DamageMul   => tier switch { 2 => 1.30f, 3 => 1.60f, _ => 1.00f };
    float FireRateMul => tier switch { 2 => 1.10f, 3 => 1.25f, _ => 1.00f };
    float RangeMul    => 1f;

    public void Upgrade() { if (tier < 3) tier++; }

    void Update()
    {
        if (Time.time < nextShotTime) return;

        var target = FindNearestEnemy();
        if (target == null) return;

        Fire(target);
        nextShotTime = Time.time + 1f / Mathf.Max(0.01f, FireRate);
    }

    Transform FindNearestEnemy()
    {
        var enemies = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
        float bestSqr = Range * Range;
        Transform best = null;
        var p = transform.position;
        for (int i = 0; i < enemies.Length; i++)
        {
            var d = (enemies[i].transform.position - p).sqrMagnitude;
            if (d < bestSqr) { bestSqr = d; best = enemies[i].transform; }
        }
        return best;
    }

    void Fire(Transform target)
    {
        var dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();

        shotCounter++;
        var origin = transform.position + Vector3.up * 1.6f + dir * 0.6f;

        switch (kind)
        {
            case TowerKind.Ranger:
                ProjectilePool.Instance.Spawn(origin, dir, true, projectileSpeed, Damage, shotColor);
                break;

            case TowerKind.Frost:
                // Tier 3 special: every 5th shot, huge slow AoE ("Blizzard Arrow")
                if (tier >= 3 && shotCounter % 5 == 0)
                {
                    ProjectilePool.Instance.Spawn(origin, dir, true, projectileSpeed * 0.8f, Damage, shotColor)
                        .WithAoE(3f).WithSlow(0.9f, 1.5f);
                }
                else
                {
                    ProjectilePool.Instance.Spawn(origin, dir, true, projectileSpeed, Damage, shotColor)
                        .WithSlow(slowFactor, slowDuration);
                }
                break;

            case TowerKind.Fire:
                float radius = tier >= 3 ? aoeRadius * 1.6f : aoeRadius;
                ProjectilePool.Instance.Spawn(origin, dir, true, projectileSpeed, Damage, shotColor)
                    .WithAoE(radius);
                break;
        }
    }

    public static Tower Configure(GameObject go, TowerKind kind)
    {
        var t = go.AddComponent<Tower>();
        t.kind = kind;
        t.shotColor = ShotColorFor(kind);
        switch (kind)
        {
            case TowerKind.Ranger:
                t.baseRange = 13f; t.baseFireRate = 3f;  t.baseDamage = 10f;
                t.projectileSpeed = 28f;
                break;
            case TowerKind.Frost:
                t.baseRange = 11f; t.baseFireRate = 1.5f; t.baseDamage = 8f;
                t.projectileSpeed = 22f;
                t.slowFactor = 0.35f; t.slowDuration = 2f;
                break;
            case TowerKind.Fire:
                t.baseRange = 11f; t.baseFireRate = 1.2f; t.baseDamage = 14f;
                t.projectileSpeed = 20f;
                t.aoeRadius = 1.8f;
                break;
        }
        return t;
    }

    public static Color ShotColorFor(TowerKind k) => k switch
    {
        TowerKind.Ranger => new Color(0.4f,  1f,    0.6f),
        TowerKind.Frost  => new Color(0.55f, 0.85f, 1f),
        TowerKind.Fire   => new Color(1f,    0.45f, 0.15f),
        _ => Color.white,
    };

    public static Color BodyColorFor(TowerKind k) => k switch
    {
        TowerKind.Ranger => new Color(0.35f, 0.75f, 0.4f),
        TowerKind.Frost  => new Color(0.4f,  0.65f, 0.95f),
        TowerKind.Fire   => new Color(0.9f,  0.35f, 0.15f),
        _ => Color.gray,
    };

    public static string NameFor(TowerKind k) => k switch
    {
        TowerKind.Ranger => "Ranger",
        TowerKind.Frost  => "Frost",
        TowerKind.Fire   => "Fire",
        _ => "Tower",
    };
}
