using UnityEngine;

public enum ResourceType { Arrow, Crystal, Shard }

public class GameStats : MonoBehaviour
{
    public static GameStats Instance { get; private set; }

    public int enemiesKilled;
    public int arrows;
    public int crystals;
    public int shards;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void AddResource(ResourceType type, int amount)
    {
        switch (type)
        {
            case ResourceType.Arrow:   arrows   += amount; break;
            case ResourceType.Crystal: crystals += amount; break;
            case ResourceType.Shard:   shards   += amount; break;
        }
    }

    public bool TrySpendArrows(int amount)
    {
        if (arrows < amount) return false;
        arrows -= amount;
        return true;
    }

    public void RegisterKill() { enemiesKilled++; }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
