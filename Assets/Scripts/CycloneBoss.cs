using System.Collections;
using UnityEngine;

// Boss: fires a 360-degree ring of arrows on a timer, plus aimed shots between.
public class CycloneBoss : EnemyBase
{
    public int ringArrows = 16;
    public float ringInterval = 4f;
    public float ringProjectileSpeed = 12f;
    public float ringProjectileDamage = 10f;

    public float aimedProjectileSpeed = 14f;
    public float aimedProjectileDamage = 14f;

    static readonly Color AimedColor = new Color(1f, 0.3f, 0.5f);
    static readonly Color RingColor = new Color(1f, 0.6f, 0.9f);

    protected override void Start()
    {
        base.Start();
        StartCoroutine(RingLoop());
    }

    IEnumerator RingLoop()
    {
        yield return new WaitForSeconds(3f);
        while (true)
        {
            if (player != null) FireRing();
            yield return new WaitForSeconds(ringInterval);
        }
    }

    void FireRing()
    {
        var origin = transform.position + Vector3.up * 1.2f;
        for (int i = 0; i < ringArrows; i++)
        {
            float angle = i * 360f / ringArrows;
            var dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            ProjectilePool.Instance.Spawn(origin + dir * 1.2f, dir, false,
                ringProjectileSpeed, ringProjectileDamage, RingColor);
        }
    }

    protected override void Shoot()
    {
        var dir = player.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        ProjectilePool.Instance.Spawn(MuzzlePosition(dir), dir, false,
            aimedProjectileSpeed, aimedProjectileDamage, AimedColor);
    }
}
