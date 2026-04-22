using System.Collections.Generic;
using UnityEngine;

public enum AbilityType
{
    DamageUp,
    FireRateUp,
    RangeUp,
    MultiShot,
    Piercing,
    Vampiric,
    SpeedUp,
    MaxHP,
    SlowShot,
    Magnet,
}

public struct AbilityInfo
{
    public AbilityType type;
    public string name;
    public string description;
    public Color color;
}

public static class AbilityDB
{
    static readonly Dictionary<AbilityType, AbilityInfo> Info = new()
    {
        { AbilityType.DamageUp,    new AbilityInfo{ type = AbilityType.DamageUp,    name = "Sharpened Tips",   description = "Arrows deal +30% damage",         color = new Color(1f, 0.45f, 0.2f) } },
        { AbilityType.FireRateUp,  new AbilityInfo{ type = AbilityType.FireRateUp,  name = "Quickdraw",        description = "+30% fire rate",                  color = new Color(1f, 0.85f, 0.2f) } },
        { AbilityType.RangeUp,     new AbilityInfo{ type = AbilityType.RangeUp,     name = "Hawkeye",          description = "+40% targeting range",            color = new Color(0.85f, 1f, 0.55f) } },
        { AbilityType.MultiShot,   new AbilityInfo{ type = AbilityType.MultiShot,   name = "Multi-Shot",       description = "+1 extra arrow per shot",         color = new Color(0.55f, 0.9f, 1f) } },
        { AbilityType.Piercing,    new AbilityInfo{ type = AbilityType.Piercing,    name = "Piercing",         description = "Arrows pass through enemies",     color = new Color(0.9f, 0.9f, 1f) } },
        { AbilityType.Vampiric,    new AbilityInfo{ type = AbilityType.Vampiric,    name = "Vampiric Shot",    description = "Heal 2 HP on hit",                color = new Color(0.95f, 0.25f, 0.35f) } },
        { AbilityType.SpeedUp,     new AbilityInfo{ type = AbilityType.SpeedUp,     name = "Wind Step",        description = "+25% move speed",                 color = new Color(0.6f, 1f, 0.9f) } },
        { AbilityType.MaxHP,       new AbilityInfo{ type = AbilityType.MaxHP,       name = "Iron Heart",       description = "+40 Max HP, fully healed",        color = new Color(0.5f, 1f, 0.5f) } },
        { AbilityType.SlowShot,    new AbilityInfo{ type = AbilityType.SlowShot,    name = "Frost Arrows",     description = "Arrows slow enemies 30% / 1.5s",  color = new Color(0.55f, 0.85f, 1f) } },
        { AbilityType.Magnet,      new AbilityInfo{ type = AbilityType.Magnet,      name = "Loot Magnet",      description = "+50% pickup range",               color = new Color(1f, 0.7f, 1f) } },
    };

    public static AbilityInfo Get(AbilityType t) => Info[t];

    static readonly AbilityType[] All = (AbilityType[])System.Enum.GetValues(typeof(AbilityType));

    public static AbilityType RandomAbility() => All[Random.Range(0, All.Length)];

    public static List<AbilityType> RandomChoices(int count)
    {
        var pool = new List<AbilityType>(All);
        var result = new List<AbilityType>();
        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            int k = Random.Range(0, pool.Count);
            result.Add(pool[k]);
            pool.RemoveAt(k);
        }
        return result;
    }
}
