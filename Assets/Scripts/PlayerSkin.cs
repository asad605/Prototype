using UnityEngine;

public class PlayerSkin : MonoBehaviour
{
    public static PlayerSkin Instance { get; private set; }

    public SkinType current = SkinType.Ranger;

    Renderer rend;
    PlayerAutoShoot shoot;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        rend = GetComponent<Renderer>();
        shoot = GetComponent<PlayerAutoShoot>();
    }

    void Start()
    {
        Apply(current);
    }

    public void Apply(SkinType t)
    {
        current = t;
        var info = SkinDB.Get(t);

        if (rend != null)
        {
            // Use instance material so we don't mutate the shared material asset
            var mat = rend.material;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", info.bodyColor);
            mat.color = info.bodyColor;
        }
        if (shoot != null) shoot.arrowColor = info.arrowColor;
    }

    public void ApplyRandomExceptCurrent()
    {
        Apply(SkinDB.RandomSkinExcept(current));
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
