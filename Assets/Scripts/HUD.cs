using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class HUD : MonoBehaviour
{
    public GameObject player;

    [Header("Canvas")]
    public Canvas canvas;

    [Header("Stats Panel")]
    public GameObject statsPanel;
    public Text headerText;
    public GameObject timeRow;
    public Text timeLabelText, timeValueText;
    public GameObject hpRow;
    public Text hpValueText;
    public GameObject waveRow;
    public Text waveValueText;
    public GameObject enemiesRow;
    public Text enemiesValueText;
    public GameObject killsRow;
    public Text killsValueText;
    public GameObject arrowsRow;
    public Text arrowsValueText;
    public GameObject crystalsRow;
    public Text crystalsValueText;
    public GameObject shardsRow;
    public Text shardsValueText;
    public GameObject skinRow;
    public Text skinValueText;
    public Text nextWaveHintText;

    [Header("Abilities Panel")]
    public GameObject abilitiesPanel;
    public RectTransform abilityRowsContainer;

    [Header("Boss Banner")]
    public Text bossBannerText;

    [Header("Results Overlay")]
    public GameObject resultsOverlay;
    public Text resultsTitleText, resultsTimeText, resultsWaveText, resultsKillsText, resultsResourcesText, resultsAbilitiesText, resultsHintText;
    public Button retryButton, menuButton;

    WaveSpawner spawner;
    RaidArenaController raid;
    TowerSiegeController siege;

    float elapsed;
    float finalTime;
    readonly List<Text> abilityRowPool = new();

    void Awake()
    {
        if (GameSession.SelectedMode == GameMode.None)
        {
            gameObject.SetActive(false);
            return;
        }

        if (canvas == null) BuildCanvasHierarchy();
        EnsureEventSystem();

        if (retryButton != null)
        {
            retryButton.onClick.RemoveAllListeners();
            retryButton.onClick.AddListener(RetrySameMode);
        }
        if (menuButton != null)
        {
            menuButton.onClick.RemoveAllListeners();
            menuButton.onClick.AddListener(BackToMenu);
        }

        if (resultsOverlay != null) resultsOverlay.SetActive(false);
        if (bossBannerText != null) bossBannerText.gameObject.SetActive(false);
        if (nextWaveHintText != null) nextWaveHintText.gameObject.SetActive(false);
    }

    void Start()
    {
        spawner = FindFirstObjectByType<WaveSpawner>();
        raid    = FindFirstObjectByType<RaidArenaController>();
        siege   = FindFirstObjectByType<TowerSiegeController>();

        if (player == null)
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) player = pc.gameObject;
        }

        if (headerText != null)
        {
            headerText.text = GameSession.SelectedMode == GameMode.RaidArena ? "RAID ARENA"
                            : GameSession.SelectedMode == GameMode.TowerSiege ? "TOWER SIEGE"
                            : "STATS";
        }
        if (timeLabelText != null)
            timeLabelText.text = (raid != null || siege != null) ? "Time Left" : "Time";

        SetActive(waveRow, spawner != null);
        SetActive(enemiesRow, spawner != null);
    }

    bool IsRunOver =>
        player == null ||
        (raid != null && raid.TimeUp) ||
        (siege != null && (siege.Victory || siege.TimeUp));

    void Update()
    {
        if (!IsRunOver)
        {
            elapsed += Time.deltaTime;
            finalTime = elapsed;
            RefreshLiveStats();
            RefreshAbilities();
            RefreshBossBanner();
            if (resultsOverlay != null && resultsOverlay.activeSelf) resultsOverlay.SetActive(false);
        }
        else
        {
            if (Time.timeScale != 0f) Time.timeScale = 0f;
            ShowResultsOverlay();

            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame) BackToMenu();
        }
    }

    // ---------- live refresh ----------

    void RefreshLiveStats()
    {
        if (raid != null)       timeValueText.text = FmtCountdown(raid.TimeRemaining);
        else if (siege != null) timeValueText.text = FmtCountdown(siege.TimeRemaining);
        else                    timeValueText.text = Fmt(finalTime);

        var hp = player != null ? player.GetComponent<Health>() : null;
        hpValueText.text = hp != null ? $"{hp.HP:0} / {hp.maxHP:0}" : "0 / -";

        if (spawner != null)
        {
            waveValueText.text = spawner.finite
                ? $"{spawner.CurrentWave} / {spawner.totalWaves}"
                : spawner.CurrentWave.ToString();
            enemiesValueText.text = spawner.EnemiesAlive.ToString();
        }

        var stats = GameStats.Instance;
        if (stats != null)
        {
            killsValueText.text    = stats.enemiesKilled.ToString();
            arrowsValueText.text   = stats.arrows.ToString();
            crystalsValueText.text = stats.crystals.ToString();
            shardsValueText.text   = stats.shards.ToString();
        }

        if (PlayerSkin.Instance != null && skinRow != null)
        {
            skinRow.SetActive(true);
            skinValueText.text = SkinDB.Get(PlayerSkin.Instance.current).name;
        }
        else if (skinRow != null) skinRow.SetActive(false);

        if (nextWaveHintText != null)
        {
            bool show = player != null && spawner != null &&
                        spawner.EnemiesAlive == 0 && spawner.NextWaveIn > 0f && !spawner.AllWavesCleared;
            nextWaveHintText.gameObject.SetActive(show);
            if (show) nextWaveHintText.text = $"Next wave in {spawner.NextWaveIn:0.0}s";
        }
    }

    void RefreshAbilities()
    {
        if (abilitiesPanel == null || abilityRowsContainer == null) return;

        var abilities = PlayerAbilities.Instance;
        if (abilities == null || abilities.owned.Count == 0)
        {
            abilitiesPanel.SetActive(false);
            return;
        }

        abilitiesPanel.SetActive(true);

        int i = 0;
        foreach (var kv in abilities.owned)
        {
            var row = GetOrCreateAbilityRow(i);
            var info = AbilityDB.Get(kv.Key);
            row.text = kv.Value > 1 ? $"{info.name}   x{kv.Value}" : info.name;
            row.gameObject.SetActive(true);
            i++;
        }
        for (; i < abilityRowPool.Count; i++)
            abilityRowPool[i].gameObject.SetActive(false);
    }

    Text GetOrCreateAbilityRow(int index)
    {
        // Collect any authored rows on first use.
        if (abilityRowPool.Count == 0)
        {
            foreach (Transform child in abilityRowsContainer)
            {
                var t = child.GetComponent<Text>();
                if (t != null) abilityRowPool.Add(t);
            }
        }
        while (abilityRowPool.Count <= index)
            abilityRowPool.Add(CreateAbilityRow());
        return abilityRowPool[index];
    }

    Text CreateAbilityRow()
    {
        var go = new GameObject($"AbilityRow_{abilityRowPool.Count}", typeof(RectTransform));
        go.transform.SetParent(abilityRowsContainer, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(0f, 22f);
        var t = go.AddComponent<Text>();
        StyleText(t, 14, TextAnchor.MiddleLeft);
        t.rectTransform.offsetMin = new Vector2(12f, 0f);
        t.rectTransform.offsetMax = new Vector2(-12f, 0f);
        return t;
    }

    void RefreshBossBanner()
    {
        if (bossBannerText == null) return;
        if (spawner == null || spawner.IncomingBoss == BossKind.None)
        {
            bossBannerText.gameObject.SetActive(false);
            return;
        }
        bossBannerText.gameObject.SetActive(true);
        string name = spawner.IncomingBoss == BossKind.Cyclone ? "CYCLONE BOSS" : "STOMPER BOSS";
        bossBannerText.text = $"⚠  {name}";
        bossBannerText.color = spawner.IncomingBoss == BossKind.Cyclone
            ? new Color(1f, 0.45f, 0.8f)
            : new Color(1f, 0.6f, 0.25f);
    }

    // ---------- results overlay ----------

    void ShowResultsOverlay()
    {
        if (resultsOverlay == null) return;
        if (resultsOverlay.activeSelf) return;

        resultsOverlay.SetActive(true);

        string title = "GAME OVER";
        if (player != null)
        {
            if (siege != null && siege.Victory) title = "VICTORY";
            else if (siege != null && siege.TimeUp) title = "TIME'S UP";
            else if (raid != null && raid.TimeUp) title = "RAID COMPLETE";
        }
        if (resultsTitleText != null) resultsTitleText.text = title;
        if (resultsTimeText != null) resultsTimeText.text = $"Time  {Fmt(finalTime)}";

        if (resultsWaveText != null)
        {
            if (spawner != null)
            {
                string waveStr = spawner.finite
                    ? $"{spawner.CurrentWave} / {spawner.totalWaves}"
                    : spawner.CurrentWave.ToString();
                resultsWaveText.gameObject.SetActive(true);
                resultsWaveText.text = $"Wave reached   {waveStr}";
            }
            else resultsWaveText.gameObject.SetActive(false);
        }

        var stats = GameStats.Instance;
        if (resultsKillsText != null)
        {
            if (stats != null)
            {
                resultsKillsText.gameObject.SetActive(true);
                resultsKillsText.text = $"Enemies killed   {stats.enemiesKilled}";
            }
            else resultsKillsText.gameObject.SetActive(false);
        }
        if (resultsResourcesText != null)
        {
            if (stats != null)
            {
                resultsResourcesText.gameObject.SetActive(true);
                resultsResourcesText.text = $"Arrows  {stats.arrows}   Crystals  {stats.crystals}   Shards  {stats.shards}";
            }
            else resultsResourcesText.gameObject.SetActive(false);
        }

        if (resultsAbilitiesText != null)
        {
            var abilities = PlayerAbilities.Instance;
            if (abilities != null && abilities.owned.Count > 0)
            {
                var sb = new StringBuilder();
                bool first = true;
                foreach (var kv in abilities.owned)
                {
                    if (!first) sb.Append(", ");
                    sb.Append(AbilityDB.Get(kv.Key).name);
                    if (kv.Value > 1) sb.Append(" x").Append(kv.Value);
                    first = false;
                }
                resultsAbilitiesText.gameObject.SetActive(true);
                resultsAbilitiesText.text = sb.ToString();
            }
            else resultsAbilitiesText.gameObject.SetActive(false);
        }

        if (resultsHintText != null) resultsHintText.text = "press R for main menu";
    }

    // ---------- actions ----------

    static void BackToMenu()
    {
        Time.timeScale = 1f;
        GameSession.SelectedMode = GameMode.None;
        var active = SceneManager.GetActiveScene();
        SceneManager.LoadScene(active.name);
    }

    static void RetrySameMode()
    {
        Time.timeScale = 1f;
        var active = SceneManager.GetActiveScene();
        SceneManager.LoadScene(active.name);
    }

    // ---------- helpers ----------

    static void SetActive(GameObject go, bool active)
    {
        if (go != null && go.activeSelf != active) go.SetActive(active);
    }

    static string Fmt(float t)
    {
        int total = Mathf.FloorToInt(t);
        int m = total / 60;
        int s = total % 60;
        int ms = Mathf.FloorToInt((t - total) * 100f);
        return $"{m:00}:{s:00}.{ms:00}";
    }

    static string FmtCountdown(float t)
    {
        int total = Mathf.CeilToInt(Mathf.Max(0f, t));
        int m = total / 60;
        int s = total % 60;
        return $"{m:0}:{s:00}";
    }

    // ---------- procedural fallback Canvas build ----------
    // Used when HUD is spawned at runtime without an authored Canvas in the scene.

    static Font DefaultFont()
    {
        var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return f;
    }

    public static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) != null) return;
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>();
    }

    public void BuildCanvasHierarchy()
    {
        var canvasGO = new GameObject("HUDCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        BuildStatsPanel(canvas.transform);
        BuildAbilitiesPanel(canvas.transform);
        BuildBossBanner(canvas.transform);
        BuildResultsOverlay(canvas.transform);
    }

    void BuildStatsPanel(Transform parent)
    {
        statsPanel = NewPanel("StatsPanel", parent,
            anchorMin: new Vector2(1f, 1f), anchorMax: new Vector2(1f, 1f),
            pivot: new Vector2(1f, 1f),
            anchoredPos: new Vector2(-20f, -20f),
            size: new Vector2(280f, 380f));

        headerText = NewText("Header", statsPanel.transform, "STATS", 22, TextAnchor.MiddleCenter, FontStyle.Bold);
        var headerRT = headerText.rectTransform;
        headerRT.anchorMin = new Vector2(0f, 1f);
        headerRT.anchorMax = new Vector2(1f, 1f);
        headerRT.pivot = new Vector2(0.5f, 1f);
        headerRT.anchoredPosition = new Vector2(0f, -10f);
        headerRT.sizeDelta = new Vector2(0f, 32f);

        float rowY = -50f;
        const float rowH = 26f;

        timeRow     = NewRow("TimeRow",     statsPanel.transform, ref rowY, rowH, "Time",     out timeLabelText, out timeValueText);
        hpRow       = NewRow("HPRow",       statsPanel.transform, ref rowY, rowH, "HP",       out _,              out hpValueText);
        waveRow     = NewRow("WaveRow",     statsPanel.transform, ref rowY, rowH, "Wave",     out _,              out waveValueText);
        enemiesRow  = NewRow("EnemiesRow",  statsPanel.transform, ref rowY, rowH, "Enemies",  out _,              out enemiesValueText);
        killsRow    = NewRow("KillsRow",    statsPanel.transform, ref rowY, rowH, "Kills",    out _,              out killsValueText);
        arrowsRow   = NewRow("ArrowsRow",   statsPanel.transform, ref rowY, rowH, "Arrows",   out _,              out arrowsValueText);
        crystalsRow = NewRow("CrystalsRow", statsPanel.transform, ref rowY, rowH, "Crystals", out _,              out crystalsValueText);
        shardsRow   = NewRow("ShardsRow",   statsPanel.transform, ref rowY, rowH, "Shards",   out _,              out shardsValueText);
        skinRow     = NewRow("SkinRow",     statsPanel.transform, ref rowY, rowH, "Skin",     out _,              out skinValueText);

        nextWaveHintText = NewText("NextWaveHint", statsPanel.transform, "", 16, TextAnchor.MiddleCenter);
        var hintRT = nextWaveHintText.rectTransform;
        hintRT.anchorMin = new Vector2(0f, 0f);
        hintRT.anchorMax = new Vector2(1f, 0f);
        hintRT.pivot = new Vector2(0.5f, 0f);
        hintRT.anchoredPosition = new Vector2(0f, 8f);
        hintRT.sizeDelta = new Vector2(0f, 22f);
    }

    GameObject NewRow(string name, Transform parent, ref float rowY, float rowH, string labelText,
                       out Text labelOut, out Text valueOut)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, rowY);
        rt.sizeDelta = new Vector2(0f, rowH);
        rt.offsetMin = new Vector2(16f, rt.offsetMin.y);
        rt.offsetMax = new Vector2(-16f, rt.offsetMax.y);

        labelOut = NewText("Label", go.transform, labelText, 18, TextAnchor.MiddleLeft);
        StretchFill(labelOut.rectTransform);
        valueOut = NewText("Value", go.transform, "-", 18, TextAnchor.MiddleRight);
        StretchFill(valueOut.rectTransform);

        rowY -= (rowH + 2f);
        return go;
    }

    void BuildAbilitiesPanel(Transform parent)
    {
        abilitiesPanel = NewPanel("AbilitiesPanel", parent,
            anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f),
            pivot: new Vector2(0f, 1f),
            anchoredPos: new Vector2(20f, -20f),
            size: new Vector2(260f, 260f));

        var header = NewText("Header", abilitiesPanel.transform, "ABILITIES", 16, TextAnchor.MiddleCenter, FontStyle.Bold);
        var headerRT = header.rectTransform;
        headerRT.anchorMin = new Vector2(0f, 1f);
        headerRT.anchorMax = new Vector2(1f, 1f);
        headerRT.pivot = new Vector2(0.5f, 1f);
        headerRT.anchoredPosition = new Vector2(0f, -6f);
        headerRT.sizeDelta = new Vector2(0f, 26f);

        var container = new GameObject("RowsContainer", typeof(RectTransform));
        container.transform.SetParent(abilitiesPanel.transform, false);
        abilityRowsContainer = (RectTransform)container.transform;
        abilityRowsContainer.anchorMin = new Vector2(0f, 0f);
        abilityRowsContainer.anchorMax = new Vector2(1f, 1f);
        abilityRowsContainer.pivot = new Vector2(0.5f, 1f);
        abilityRowsContainer.offsetMin = new Vector2(0f, 0f);
        abilityRowsContainer.offsetMax = new Vector2(0f, -34f);
        var vlg = container.AddComponent<VerticalLayoutGroup>();
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.spacing = 2f;
        vlg.padding = new RectOffset(0, 0, 4, 4);

        abilitiesPanel.SetActive(false);
    }

    void BuildBossBanner(Transform parent)
    {
        bossBannerText = NewText("BossBanner", parent, "", 28, TextAnchor.MiddleCenter, FontStyle.Bold);
        var rt = bossBannerText.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -40f);
        rt.sizeDelta = new Vector2(0f, 44f);
        bossBannerText.gameObject.SetActive(false);
    }

    void BuildResultsOverlay(Transform parent)
    {
        resultsOverlay = new GameObject("ResultsOverlay", typeof(RectTransform));
        resultsOverlay.transform.SetParent(parent, false);
        var overlayRT = (RectTransform)resultsOverlay.transform;
        StretchFill(overlayRT);

        var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        dim.transform.SetParent(resultsOverlay.transform, false);
        StretchFill((RectTransform)dim.transform);
        dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

        var panel = NewPanel("Panel", resultsOverlay.transform,
            anchorMin: new Vector2(0.5f, 0.5f), anchorMax: new Vector2(0.5f, 0.5f),
            pivot: new Vector2(0.5f, 0.5f),
            anchoredPos: Vector2.zero,
            size: new Vector2(560f, 440f));

        resultsTitleText = NewText("Title", panel.transform, "GAME OVER", 44, TextAnchor.MiddleCenter, FontStyle.Bold);
        PlaceFromTop(resultsTitleText.rectTransform, 20f, 60f);

        resultsTimeText      = NewText("TimeRow",      panel.transform, "", 20, TextAnchor.MiddleCenter);
        PlaceFromTop(resultsTimeText.rectTransform,       92f, 26f);
        resultsWaveText      = NewText("WaveRow",      panel.transform, "", 20, TextAnchor.MiddleCenter);
        PlaceFromTop(resultsWaveText.rectTransform,      120f, 26f);
        resultsKillsText     = NewText("KillsRow",     panel.transform, "", 20, TextAnchor.MiddleCenter);
        PlaceFromTop(resultsKillsText.rectTransform,     148f, 26f);
        resultsResourcesText = NewText("ResourcesRow", panel.transform, "", 20, TextAnchor.MiddleCenter);
        PlaceFromTop(resultsResourcesText.rectTransform, 176f, 26f);

        resultsAbilitiesText = NewText("Abilities", panel.transform, "", 15, TextAnchor.MiddleCenter);
        resultsAbilitiesText.horizontalOverflow = HorizontalWrapMode.Wrap;
        PlaceFromTop(resultsAbilitiesText.rectTransform, 210f, 56f, leftPad: 20f, rightPad: 20f);

        retryButton = NewButton("RetryButton", panel.transform, "RETRY");
        var retryRT = (RectTransform)retryButton.transform;
        retryRT.anchorMin = new Vector2(0.5f, 0f);
        retryRT.anchorMax = new Vector2(0.5f, 0f);
        retryRT.pivot = new Vector2(1f, 0f);
        retryRT.anchoredPosition = new Vector2(-10f, 40f);
        retryRT.sizeDelta = new Vector2(180f, 50f);

        menuButton = NewButton("MenuButton", panel.transform, "MAIN MENU");
        var menuRT = (RectTransform)menuButton.transform;
        menuRT.anchorMin = new Vector2(0.5f, 0f);
        menuRT.anchorMax = new Vector2(0.5f, 0f);
        menuRT.pivot = new Vector2(0f, 0f);
        menuRT.anchoredPosition = new Vector2(10f, 40f);
        menuRT.sizeDelta = new Vector2(180f, 50f);

        resultsHintText = NewText("Hint", panel.transform, "press R for main menu", 14, TextAnchor.MiddleCenter);
        var hintRT = resultsHintText.rectTransform;
        hintRT.anchorMin = new Vector2(0f, 0f);
        hintRT.anchorMax = new Vector2(1f, 0f);
        hintRT.pivot = new Vector2(0.5f, 0f);
        hintRT.anchoredPosition = new Vector2(0f, 14f);
        hintRT.sizeDelta = new Vector2(0f, 20f);

        resultsOverlay.SetActive(false);
    }

    // ---------- ui primitive helpers ----------

    static GameObject NewPanel(string name, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        return go;
    }

    static Text NewText(string name, Transform parent, string content, int fontSize,
                         TextAnchor align, FontStyle style = FontStyle.Normal)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.text = content;
        StyleText(t, fontSize, align, style);
        return t;
    }

    static void StyleText(Text t, int fontSize, TextAnchor align, FontStyle style = FontStyle.Normal)
    {
        t.font = DefaultFont();
        t.fontSize = fontSize;
        t.alignment = align;
        t.fontStyle = style;
        t.color = Color.white;
        t.raycastTarget = false;
    }

    static Button NewButton(string name, Transform parent, string label)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = new Color(0.22f, 0.22f, 0.26f, 1f);

        var labelGO = new GameObject("Label", typeof(RectTransform));
        labelGO.transform.SetParent(go.transform, false);
        var labelText = labelGO.AddComponent<Text>();
        labelText.text = label;
        StyleText(labelText, 20, TextAnchor.MiddleCenter, FontStyle.Bold);
        StretchFill(labelText.rectTransform);

        return go.GetComponent<Button>();
    }

    static void StretchFill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void PlaceFromTop(RectTransform rt, float topOffset, float height, float leftPad = 0f, float rightPad = 0f)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -topOffset);
        rt.sizeDelta = new Vector2(-(leftPad + rightPad), height);
    }
}
