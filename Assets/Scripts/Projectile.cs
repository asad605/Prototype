using System.Collections.Generic;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float speed;
    public float damage;
    public float lifetime = 4f;
    public bool fromPlayer;

    // Optional effects
    public float aoeRadius;
    public float slowFactor;
    public float slowDuration;
    public bool pierce;
    public float healPerHit;
    public Health shooter;

    Renderer rend;
    float age;
    bool returned;
    readonly HashSet<int> hitTargets = new();

    void Awake() { rend = GetComponent<Renderer>(); }

    public void Init(bool fromPlayer, float speed, float damage, Material material)
    {
        this.fromPlayer = fromPlayer;
        this.speed = speed;
        this.damage = damage;
        if (rend != null) rend.sharedMaterial = material;
        age = 0f;
        returned = false;
        aoeRadius = 0f;
        slowFactor = 0f;
        slowDuration = 0f;
        pierce = false;
        healPerHit = 0f;
        shooter = null;
        hitTargets.Clear();
    }

    public Projectile WithAoE(float radius) { aoeRadius = radius; return this; }
    public Projectile WithSlow(float factor, float duration) { slowFactor = factor; slowDuration = duration; return this; }
    public Projectile WithPierce(bool on) { pierce = on; return this; }
    public Projectile WithLifeSteal(Health owner, float heal) { shooter = owner; healPerHit = heal; return this; }

    void Update()
    {
        transform.position += transform.forward * speed * Time.deltaTime;
        age += Time.deltaTime;
        if (age >= lifetime) ReturnToPool();
    }

    void OnTriggerEnter(Collider other)
    {
        if (returned) return;
        if (other.GetComponent<Projectile>() != null) return;
        if (other.GetComponent<ResourceDrop>() != null) return;
        if (other.GetComponent<AbilityCardDrop>() != null) return;
        if (other.GetComponent<SkinDrop>() != null) return;
        if (fromPlayer && other.GetComponent<PlayerController>() != null) return;
        if (!fromPlayer && other.GetComponent<EnemyBase>() != null) return;

        bool keepFlying;
        if (aoeRadius > 0f)
        {
            ApplyAoE(transform.position);
            keepFlying = false;
        }
        else
        {
            keepFlying = ApplyDirectHit(other);
        }

        if (!keepFlying) ReturnToPool();
    }

    bool ApplyDirectHit(Collider other)
    {
        int id = other.gameObject.GetInstanceID();
        if (hitTargets.Contains(id)) return pierce; // already hit, keep flying if piercing

        float dmg = damage;

        var shielder = other.GetComponent<ShielderEnemy>();
        if (fromPlayer && shielder != null)
            dmg *= shielder.IncomingDamageMultiplier(transform.forward);

        var hp = other.GetComponent<Health>();
        if (hp != null)
        {
            hp.TakeDamage(dmg);
            hitTargets.Add(id);

            if (slowFactor > 0f && slowDuration > 0f)
            {
                var enemy = other.GetComponent<EnemyBase>();
                if (enemy != null) enemy.ApplySlow(slowFactor, slowDuration);
            }

            if (fromPlayer && healPerHit > 0f && shooter != null)
                shooter.Heal(healPerHit);

            return pierce;
        }

        // Wall or other non-health collider — always stop.
        return false;
    }

    void ApplyAoE(Vector3 center)
    {
        var hits = Physics.OverlapSphere(center, aoeRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            var c = hits[i];
            if (fromPlayer && c.GetComponent<PlayerController>() != null) continue;
            if (!fromPlayer && c.GetComponent<EnemyBase>() != null) continue;
            if (c.GetComponent<Projectile>() != null) continue;
            if (c.GetComponent<ResourceDrop>() != null) continue;
            if (c.GetComponent<AbilityCardDrop>() != null) continue;
            if (c.GetComponent<SkinDrop>() != null) continue;

            var hp = c.GetComponent<Health>();
            if (hp != null)
            {
                hp.TakeDamage(damage);

                if (slowFactor > 0f && slowDuration > 0f)
                {
                    var enemy = c.GetComponent<EnemyBase>();
                    if (enemy != null) enemy.ApplySlow(slowFactor, slowDuration);
                }

                if (fromPlayer && healPerHit > 0f && shooter != null)
                    shooter.Heal(healPerHit);
            }
        }
    }

    void ReturnToPool()
    {
        if (returned) return;
        returned = true;
        if (ProjectilePool.Instance != null) ProjectilePool.Instance.Return(this);
        else Destroy(gameObject);
    }
}
