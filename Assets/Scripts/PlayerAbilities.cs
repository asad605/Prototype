using System.Collections.Generic;
using UnityEngine;

public class PlayerAbilities : MonoBehaviour
{
    public static PlayerAbilities Instance { get; private set; }

    // Tracked picks (for HUD display)
    public readonly Dictionary<AbilityType, int> owned = new();

    // Computed modifiers
    public float damageMul = 1f;
    public float fireRateMul = 1f;
    public float rangeMul = 1f;
    public int extraArrows = 0;
    public bool piercing = false;
    public float lifeStealPerHit = 0f;
    public float speedMul = 1f;
    public float magnetBonus = 0f;
    public bool slowShot = false;
    public float slowShotFactor = 0.3f;
    public float slowShotDuration = 1.5f;

    PlayerController controller;
    Health health;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        controller = GetComponent<PlayerController>();
        health = GetComponent<Health>();
    }

    public void Grant(AbilityType t)
    {
        owned.TryGetValue(t, out int count);
        owned[t] = count + 1;

        switch (t)
        {
            case AbilityType.DamageUp:   damageMul   *= 1.30f; break;
            case AbilityType.FireRateUp: fireRateMul *= 1.30f; break;
            case AbilityType.RangeUp:    rangeMul    *= 1.40f; break;
            case AbilityType.MultiShot:  extraArrows += 1; break;
            case AbilityType.Piercing:   piercing = true; break;
            case AbilityType.Vampiric:   lifeStealPerHit += 2f; break;
            case AbilityType.SpeedUp:
                speedMul *= 1.25f;
                if (controller != null) controller.speed *= 1.25f;
                break;
            case AbilityType.MaxHP:
                if (health != null) health.IncreaseMaxHP(40f);
                break;
            case AbilityType.SlowShot:   slowShot = true; break;
            case AbilityType.Magnet:     magnetBonus += 0.5f; break;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
