using System.Collections.Generic;
using UnityEngine;

public class TowerSiegeController : MonoBehaviour
{
    public List<TowerSlot> slots = new();
    public WaveSpawner spawner;

    public float duration = 360f;  // 6-minute overall countdown
    public float TimeRemaining { get; private set; }
    public bool TimeUp { get; private set; }
    public bool Victory { get; private set; }

    void Awake()
    {
        if (GameSession.SelectedMode != GameMode.TowerSiege)
            gameObject.SetActive(false);
    }

    void Start()
    {
        TimeRemaining = duration;
        if (spawner == null) spawner = FindFirstObjectByType<WaveSpawner>();
        if (slots == null || slots.Count == 0)
            slots = new List<TowerSlot>(FindObjectsByType<TowerSlot>(FindObjectsSortMode.None));
    }

    void Update()
    {
        if (Victory) return;

        if (!Victory && spawner != null && spawner.AllWavesCleared && spawner.EnemiesAlive == 0)
        {
            Victory = true;
            return;
        }

        if (TimeUp) return;

        TimeRemaining -= Time.deltaTime;
        if (TimeRemaining <= 0f)
        {
            TimeRemaining = 0f;
            TimeUp = true;
        }
    }
}
