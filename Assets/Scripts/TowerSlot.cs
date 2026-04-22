using UnityEngine;

// A fixed-location slot in the arena. Starts locked.
// When unlocked, instantiates the corresponding tower prefab and configures it.
public class TowerSlot : MonoBehaviour
{
    public TowerKind presetKind;
    public int unlockCost = 15;
    public int tier2Cost = 30;
    public int tier3Cost = 60;

    public Tower Tower { get; private set; }
    public bool IsUnlocked => Tower != null;

    GameObject towerBody;
    Renderer ringRenderer;

    void Awake()
    {
        if (GameSession.SelectedMode != GameMode.TowerSiege)
        {
            gameObject.SetActive(false);
            return;
        }
        TintSlotRing();
    }

    void TintSlotRing()
    {
        // The prefab contains a child named "SlotRing"; colour it per kind at runtime.
        var ring = transform.Find("SlotRing");
        if (ring == null) return;
        ringRenderer = ring.GetComponent<Renderer>();
        if (ringRenderer == null) return;
        var mat = ringRenderer.material; // instance material
        var color = Tower.BodyColorFor(presetKind);
        color.a = 0.6f;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        mat.color = color;
    }

    public bool TryUnlock()
    {
        if (IsUnlocked) return false;
        if (GameStats.Instance == null) return false;
        if (!GameStats.Instance.TrySpendArrows(unlockCost)) return false;

        BuildTowerBody();
        Tower = Tower.Configure(towerBody, presetKind);
        Tower.tier = 1;
        return true;
    }

    public int NextUpgradeCost()
    {
        if (!IsUnlocked) return unlockCost;
        if (Tower.tier == 1) return tier2Cost;
        if (Tower.tier == 2) return tier3Cost;
        return -1;
    }

    public bool TryUpgrade()
    {
        if (!IsUnlocked) return false;
        if (Tower.tier >= 3) return false;
        int cost = NextUpgradeCost();
        if (!GameStats.Instance.TrySpendArrows(cost)) return false;
        Tower.Upgrade();
        RefreshBodyScale();
        return true;
    }

    void BuildTowerBody()
    {
        var db = PrefabDatabase.Instance;
        var prefab = db != null ? db.GetTower(presetKind) : null;
        if (prefab != null)
        {
            towerBody = Instantiate(prefab, transform);
            towerBody.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            towerBody.transform.localRotation = Quaternion.identity;
        }
        else
        {
            // Fallback if prefabs not built yet
            towerBody = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            towerBody.name = $"Tower_{presetKind}";
            towerBody.transform.SetParent(transform, false);
            towerBody.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            towerBody.transform.localScale = new Vector3(1.1f, 1.2f, 1.1f);
            var col = towerBody.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }
    }

    void RefreshBodyScale()
    {
        if (towerBody == null) return;
        float s = 1.0f + (Tower.tier - 1) * 0.18f;
        towerBody.transform.localScale = new Vector3(1.1f * s, 1.2f * s, 1.1f * s);
    }
}
