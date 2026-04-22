using System.Collections.Generic;
using UnityEngine;

public class PerkChoiceController : MonoBehaviour
{
    public static PerkChoiceController Instance { get; private set; }

    public float choiceDuration = 15f;

    float timeLeft;
    bool showing;
    int pendingCards;
    List<AbilityType> currentChoices;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void TriggerChoice()
    {
        pendingCards++;
        if (!showing) BeginNext();
    }

    void BeginNext()
    {
        if (pendingCards <= 0 || PlayerAbilities.Instance == null) return;
        pendingCards--;
        currentChoices = AbilityDB.RandomChoices(3);
        timeLeft = choiceDuration;
        showing = true;
        Time.timeScale = 0f;
    }

    void Update()
    {
        if (!showing) return;
        timeLeft -= Time.unscaledDeltaTime;
        if (timeLeft <= 0f)
        {
            // auto-pick random
            var pick = currentChoices[Random.Range(0, currentChoices.Count)];
            PickAndClose(pick);
        }
    }

    void PickAndClose(AbilityType t)
    {
        if (PlayerAbilities.Instance != null) PlayerAbilities.Instance.Grant(t);
        showing = false;
        Time.timeScale = 1f;
        if (pendingCards > 0) BeginNext();
    }

    void OnGUI()
    {
        if (!showing || currentChoices == null) return;

        float cardW = 240f;
        float cardH = 320f;
        float gap = 20f;
        float totalW = 3 * cardW + 2 * gap;

        var dim = new GUIStyle();
        dim.normal.background = Texture2D.blackTexture;
        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        var title = new GUIStyle(GUI.skin.label) { fontSize = 32, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        title.normal.textColor = Color.white;
        var timer = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
        timer.normal.textColor = Color.white;
        var cardTitle = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        cardTitle.normal.textColor = Color.white;
        var cardDesc = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        cardDesc.normal.textColor = new Color(0.92f, 0.92f, 0.92f);
        var btn = new GUIStyle(GUI.skin.button) { fontSize = 20, fontStyle = FontStyle.Bold };

        GUI.Label(new Rect(0, Screen.height * 0.18f - 40f, Screen.width, 50f), "ABILITY CARD", title);
        GUI.Label(new Rect(0, Screen.height * 0.18f + 10f, Screen.width, 30f),
            $"pick one   —   {Mathf.CeilToInt(timeLeft)}s", timer);

        float x0 = Screen.width * 0.5f - totalW * 0.5f;
        float y = Screen.height * 0.5f - cardH * 0.5f + 40f;

        for (int i = 0; i < currentChoices.Count; i++)
        {
            float x = x0 + i * (cardW + gap);
            var info = AbilityDB.Get(currentChoices[i]);

            // accent tile
            GUI.color = info.color;
            GUI.DrawTexture(new Rect(x, y, cardW, 60f), Texture2D.whiteTexture);
            GUI.color = new Color(0.12f, 0.12f, 0.14f, 0.96f);
            GUI.DrawTexture(new Rect(x, y + 60f, cardW, cardH - 60f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(x, y + 14f, cardW, 34f), info.name, cardTitle);
            GUI.Label(new Rect(x + 14f, y + 100f, cardW - 28f, cardH - 180f), info.description, cardDesc);

            if (GUI.Button(new Rect(x + 20f, y + cardH - 60f, cardW - 40f, 42f), "TAKE", btn))
                PickAndClose(currentChoices[i]);
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
