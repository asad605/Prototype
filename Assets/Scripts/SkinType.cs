using System.Collections.Generic;
using UnityEngine;

public enum SkinType { Ranger, Shadow, Frost, Flame, Storm }

public struct SkinInfo
{
    public SkinType type;
    public string name;
    public Color bodyColor;
    public Color arrowColor;
}

public static class SkinDB
{
    static readonly Dictionary<SkinType, SkinInfo> db = new()
    {
        { SkinType.Ranger, new SkinInfo { type = SkinType.Ranger, name = "Ranger",
            bodyColor  = new Color(0.30f, 0.95f, 0.45f),
            arrowColor = new Color(0.35f, 0.95f, 1.00f) } },

        { SkinType.Shadow, new SkinInfo { type = SkinType.Shadow, name = "Shadow",
            bodyColor  = new Color(0.25f, 0.20f, 0.45f),
            arrowColor = new Color(0.75f, 0.35f, 1.00f) } },

        { SkinType.Frost,  new SkinInfo { type = SkinType.Frost,  name = "Frost",
            bodyColor  = new Color(0.75f, 0.95f, 1.00f),
            arrowColor = new Color(0.55f, 0.85f, 1.00f) } },

        { SkinType.Flame,  new SkinInfo { type = SkinType.Flame,  name = "Flame",
            bodyColor  = new Color(1.00f, 0.50f, 0.18f),
            arrowColor = new Color(1.00f, 0.45f, 0.15f) } },

        { SkinType.Storm,  new SkinInfo { type = SkinType.Storm,  name = "Storm",
            bodyColor  = new Color(1.00f, 0.90f, 0.30f),
            arrowColor = new Color(1.00f, 1.00f, 0.45f) } },
    };

    public static SkinInfo Get(SkinType t) => db[t];

    static readonly SkinType[] All = (SkinType[])System.Enum.GetValues(typeof(SkinType));

    public static SkinType RandomSkin() => All[Random.Range(0, All.Length)];
    public static SkinType RandomSkinExcept(SkinType except)
    {
        if (All.Length <= 1) return except;
        SkinType s;
        do { s = All[Random.Range(0, All.Length)]; } while (s == except);
        return s;
    }
}
