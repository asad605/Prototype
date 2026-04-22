using UnityEngine;

// Sniper: stays far, fires a slow high-damage single shot.
public class SniperEnemy : EnemyBase
{
    public float projectileSpeed = 9f;
    public float projectileDamage = 18f;
    static readonly Color ShotColor = new Color(0.95f, 0.4f, 0.95f);

    protected override void Shoot()
    {
        var dir = player.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        ProjectilePool.Instance.Spawn(MuzzlePosition(dir), dir, false,
            projectileSpeed, projectileDamage, ShotColor);
    }
}
