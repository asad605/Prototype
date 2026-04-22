using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public float maxHP = 100f;
    public float HP { get; private set; }

    public event Action<Health> OnDeath;
    public event Action<float, float> OnHPChanged;

    bool dead;

    void Awake() { HP = maxHP; }

    public void Init(float maxHP)
    {
        this.maxHP = maxHP;
        HP = maxHP;
        dead = false;
        OnHPChanged?.Invoke(HP, maxHP);
    }

    public void Heal(float amount)
    {
        if (dead || amount <= 0f) return;
        HP = Mathf.Min(maxHP, HP + amount);
        OnHPChanged?.Invoke(HP, maxHP);
    }

    public void IncreaseMaxHP(float delta)
    {
        if (dead || delta <= 0f) return;
        maxHP += delta;
        HP = Mathf.Min(maxHP, HP + delta);
        OnHPChanged?.Invoke(HP, maxHP);
    }

    public void TakeDamage(float amount)
    {
        if (dead) return;
        HP -= amount;
        OnHPChanged?.Invoke(HP, maxHP);
        if (HP <= 0f)
        {
            dead = true;
            OnDeath?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
