using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    enum Page { Main, RaidTimerSelect, SiegeTimerSelect }
    Page page = Page.Main;

    struct TimerTier
    {
        public string name;
        public string note;
        public float durationSeconds;
    }

    static readonly TimerTier[] raidTiers = new[]
    {
        new TimerTier { name = "Base",      note = "Standard run",                durationSeconds = 120f },
        new TimerTier { name = "Silver",    note = "Longer fight, more loot",     durationSeconds = 180f },
        new TimerTier { name = "Gold",      note = "Harder waves, more bosses",   durationSeconds = 240f },
        new TimerTier { name = "Platinum",  note = "Extended survival",           durationSeconds = 300f },
        new TimerTier { name = "Ultimate",  note = "Endurance, max rewards",      durationSeconds = 360f },
    };

    static readonly TimerTier[] siegeTiers = new[]
    {
        new TimerTier { name = "Rush",       note = "Aggressive clear, no slack",  durationSeconds = 180f },
        new TimerTier { name = "Short",      note = "Tight time pressure",         durationSeconds = 240f },
        new TimerTier { name = "Standard",   note = "Balanced clear window",       durationSeconds = 300f },
        new TimerTier { name = "Extended",   note = "Comfortable timing",          durationSeconds = 360f },
        new TimerTier { name = "Endurance",  note = "Plenty of time to build",     durationSeconds = 480f },
    };

    void Awake()
    {
        // If a mode is already selected, this menu is a stale pre-placed object — hide it.
        if (GameSession.SelectedMode != GameMode.None)
        {
            gameObject.SetActive(false);
            return;
        }
        Time.timeScale = 0f;
    }

    void OnGUI()
    {
        switch (page)
        {
            case Page.Main:              DrawMainPage(); break;
            case Page.RaidTimerSelect:   DrawTimerPage("RAID ARENA — PICK TIMER", raidTiers,  StartRaid);  break;
            case Page.SiegeTimerSelect:  DrawTimerPage("TOWER SIEGE — PICK TIMER", siegeTiers, StartSiege); break;
        }
    }

    void DrawMainPage()
    {
        float w = 500f;
        float h = 340f;
        float x = Screen.width * 0.5f - w * 0.5f;
        float y = Screen.height * 0.5f - h * 0.5f;

        GUI.Box(new Rect(x, y, w, h), GUIContent.none);

        var title = new GUIStyle(GUI.skin.label) { fontSize = 44, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        title.normal.textColor = Color.white;
        var sub   = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
        var btn   = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold };
        var hint  = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter, wordWrap = true };

        GUI.Label(new Rect(x, y + 20f, w, 60f), "ARROW STRIKE", title);
        GUI.Label(new Rect(x, y + 75f, w, 20f), "Prototype", sub);

        float btnW = 420f;
        float btnH = 70f;
        float bx = x + w * 0.5f - btnW * 0.5f;

        if (GUI.Button(new Rect(bx, y + 120f, btnW, btnH), "RAID ARENA  —  pick timer", btn))
            page = Page.RaidTimerSelect;
        GUI.Label(new Rect(x + 20f, y + 120f + btnH + 2f, w - 40f, 22f),
            "Survive the countdown. Enemies scale every 30s.", hint);

        if (GUI.Button(new Rect(bx, y + 220f, btnW, btnH), "TOWER SIEGE  —  pick timer", btn))
            page = Page.SiegeTimerSelect;
        GUI.Label(new Rect(x + 20f, y + 220f + btnH + 2f, w - 40f, 22f),
            "5 waves. Spend Arrows to unlock & upgrade towers — beat them all before the timer ends.", hint);
    }

    void DrawTimerPage(string heading, TimerTier[] tiers, System.Action<float> onPick)
    {
        float cardW = 170f;
        float cardH = 220f;
        float gap = 12f;
        int n = tiers.Length;
        float totalW = n * cardW + (n - 1) * gap;
        float panelW = totalW + 60f;
        float panelH = cardH + 170f;
        float px = Screen.width * 0.5f - panelW * 0.5f;
        float py = Screen.height * 0.5f - panelH * 0.5f;

        GUI.Box(new Rect(px, py, panelW, panelH), GUIContent.none);

        var title = new GUIStyle(GUI.skin.label) { fontSize = 36, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        title.normal.textColor = Color.white;
        var sub = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
        var tierName = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        tierName.normal.textColor = Color.white;
        var duration = new GUIStyle(GUI.skin.label) { fontSize = 28, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        duration.normal.textColor = new Color(1f, 0.9f, 0.4f);
        var note = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        var btn = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };
        var backBtn = new GUIStyle(GUI.skin.button) { fontSize = 18 };

        GUI.Label(new Rect(px, py + 14f, panelW, 44f), heading, title);
        GUI.Label(new Rect(px, py + 58f, panelW, 22f), "Longer runs give more time — but also more enemies to fight.", sub);

        float x0 = Screen.width * 0.5f - totalW * 0.5f;
        float y0 = py + 100f;

        for (int i = 0; i < tiers.Length; i++)
        {
            var t = tiers[i];
            float cx = x0 + i * (cardW + gap);

            GUI.Box(new Rect(cx, y0, cardW, cardH), GUIContent.none);
            GUI.Label(new Rect(cx, y0 + 10f, cardW, 30f), t.name, tierName);

            int m = Mathf.FloorToInt(t.durationSeconds / 60f);
            GUI.Label(new Rect(cx, y0 + 48f, cardW, 40f), $"{m} min", duration);
            GUI.Label(new Rect(cx + 10f, y0 + 100f, cardW - 20f, cardH - 160f), t.note, note);

            if (GUI.Button(new Rect(cx + 14f, y0 + cardH - 48f, cardW - 28f, 36f), "START", btn))
                onPick(t.durationSeconds);
        }

        if (GUI.Button(new Rect(px + 20f, py + panelH - 46f, 140f, 34f), "Back", backBtn))
            page = Page.Main;
    }

    void StartRaid(float duration)
    {
        GameSession.RaidDuration = duration;
        StartMode(GameMode.RaidArena);
    }

    void StartSiege(float duration)
    {
        GameSession.SiegeDuration = duration;
        StartMode(GameMode.TowerSiege);
    }

    void StartMode(GameMode mode)
    {
        GameSession.SelectedMode = mode;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
