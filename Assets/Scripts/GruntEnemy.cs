using UnityEngine;

// Grunt: fast melee rusher. No projectile — damages player on contact.
public class GruntEnemy : EnemyBase
{
    public float contactDamage = 12f;
    public float hitInterval = 0.8f;

    float nextHitTime;

    protected override void Shoot()
    {
        // Grunts don't shoot.
    }

    void OnCollisionStay(Collision collision)
    {
        if (Time.time < nextHitTime) return;
        if (collision.gameObject.GetComponent<PlayerController>() == null) return;

        var hp = collision.gameObject.GetComponent<Health>();
        if (hp != null)
        {
            hp.TakeDamage(contactDamage);
            nextHitTime = Time.time + hitInterval;
        }
    }
}
