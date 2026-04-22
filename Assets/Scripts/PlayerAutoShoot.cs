using UnityEngine;

public class PlayerAutoShoot : MonoBehaviour
{
    public float fireRate = 4f;
    public float range = 16f;
    public float projectileSpeed = 28f;
    public float damage = 20f;

    public Color arrowColor = new Color(0.35f, 0.95f, 1f);

    float nextShotTime;
    PlayerAbilities abilities;
    Health self;

    void Awake()
    {
        abilities = GetComponent<PlayerAbilities>();
        self = GetComponent<Health>();
    }

    float EffDamage   => damage   * (abilities != null ? abilities.damageMul   : 1f);
    float EffFireRate => fireRate * (abilities != null ? abilities.fireRateMul : 1f);
    float EffRange    => range    * (abilities != null ? abilities.rangeMul    : 1f);

    void Update()
    {
        if (Time.time < nextShotTime) return;

        var target = FindNearestEnemy();
        if (target == null) return;

        var dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();

        FireSpread(dir);

        nextShotTime = Time.time + 1f / Mathf.Max(0.01f, EffFireRate);
    }

    void FireSpread(Vector3 baseDir)
    {
        int extra = abilities != null ? abilities.extraArrows : 0;
        int totalArrows = 1 + extra;
        float spreadAngle = totalArrows > 1 ? Mathf.Min(30f, totalArrows * 8f) : 0f;
        float step = totalArrows > 1 ? spreadAngle / (totalArrows - 1) : 0f;
        float start = -spreadAngle * 0.5f;

        var origin = transform.position + Vector3.up * 0.4f + baseDir * 0.8f;

        for (int i = 0; i < totalArrows; i++)
        {
            var dir = totalArrows > 1
                ? Quaternion.Euler(0f, start + step * i, 0f) * baseDir
                : baseDir;

            var p = ProjectilePool.Instance.Spawn(origin, dir, fromPlayer: true,
                projectileSpeed, EffDamage, arrowColor);

            if (abilities != null)
            {
                if (abilities.piercing) p.WithPierce(true);
                if (abilities.lifeStealPerHit > 0f && self != null)
                    p.WithLifeSteal(self, abilities.lifeStealPerHit);
                if (abilities.slowShot)
                    p.WithSlow(abilities.slowShotFactor, abilities.slowShotDuration);
            }
        }
    }

    Transform FindNearestEnemy()
    {
        var enemies = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
        float r = EffRange;
        float bestSqr = r * r;
        Transform best = null;
        var p = transform.position;
        for (int i = 0; i < enemies.Length; i++)
        {
            var d = (enemies[i].transform.position - p).sqrMagnitude;
            if (d < bestSqr) { bestSqr = d; best = enemies[i].transform; }
        }
        return best;
    }
}
