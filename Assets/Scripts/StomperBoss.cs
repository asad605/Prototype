using UnityEngine;

// Boss: fires heavy AoE blast arrows at the player's position.
public class StomperBoss : EnemyBase
{
    public float projectileSpeed = 14f;
    public float projectileDamage = 18f;
    public float aoeRadius = 2.5f;
    static readonly Color ShotColor = new Color(1f, 0.55f, 0.15f);

    protected override void Shoot()
    {
        var dir = player.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();

        ProjectilePool.Instance.Spawn(MuzzlePosition(dir), dir, false,
            projectileSpeed, projectileDamage, ShotColor)
            .WithAoE(aoeRadius);
    }
}
