using UnityEngine;

// Shielder: frontal shield blocks most of the damage. Must be flanked.
// Also fires a slow spread shot to punish camping.
public class ShielderEnemy : EnemyBase
{
    public int projectilesPerBurst = 3;
    public float spreadAngle = 30f;
    public float projectileSpeed = 12f;
    public float projectileDamage = 8f;
    public float frontBlockDot = -0.3f;   // incoming.forward dot enemy.forward < this == hit from front
    public float frontDamageMultiplier = 0.1f;

    static readonly Color ShotColor = new Color(1f, 0.92f, 0.25f);

    protected override void Shoot()
    {
        var baseDir = player.position - transform.position;
        baseDir.y = 0f;
        if (baseDir.sqrMagnitude < 0.0001f) return;
        baseDir.Normalize();

        int n = Mathf.Max(1, projectilesPerBurst);
        float step = n > 1 ? spreadAngle / (n - 1) : 0f;
        float start = -spreadAngle * 0.5f;

        for (int i = 0; i < n; i++)
        {
            var dir = Quaternion.Euler(0f, start + step * i, 0f) * baseDir;
            ProjectilePool.Instance.Spawn(MuzzlePosition(dir), dir, false,
                projectileSpeed, projectileDamage, ShotColor);
        }
    }

    // Called by Projectile before it applies damage.
    public float IncomingDamageMultiplier(Vector3 projectileForward)
    {
        float d = Vector3.Dot(projectileForward.normalized, transform.forward);
        return d < frontBlockDot ? frontDamageMultiplier : 1f;
    }
}
