using UnityEngine;

// Raid Arena: fixed-duration survival run.
// Ends when the timer hits zero OR the player dies.
public class RaidArenaController : MonoBehaviour
{
    public float duration = 120f;  // 2 minutes per GDD base tier
    public float TimeRemaining { get; private set; }
    public bool TimeUp { get; private set; }

    public GameObject player;

    void Awake()
    {
        if (GameSession.SelectedMode != GameMode.RaidArena)
            gameObject.SetActive(false);
    }

    void Start()
    {
        TimeRemaining = duration;
        if (player == null)
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) player = pc.gameObject;
        }
    }

    void Update()
    {
        if (TimeUp) return;
        if (player == null) return;

        TimeRemaining -= Time.deltaTime;
        if (TimeRemaining <= 0f)
        {
            TimeRemaining = 0f;
            TimeUp = true;
        }
    }
}
