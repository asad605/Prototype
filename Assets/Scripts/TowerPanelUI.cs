using System.Collections.Generic;
using UnityEngine;

public class TowerPanelUI : MonoBehaviour
{
    public List<TowerSlot> slots = new();

    void Awake()
    {
        if (GameSession.SelectedMode != GameMode.TowerSiege)
            gameObject.SetActive(false);
    }

    void Start()
    {
        if (slots == null || slots.Count == 0)
            slots = new List<TowerSlot>(FindObjectsByType<TowerSlot>(FindObjectsSortMode.None));
    }

    void OnGUI()
    {
        if (slots == null || slots.Count == 0) return;

        float w = 220f;
        float h = 90f;
        float gap = 10f;
        float totalW = slots.Count * w + (slots.Count - 1) * gap;
        float x0 = Screen.width * 0.5f - totalW * 0.5f;
        float y = Screen.height - h - 20f;

        var title = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperCenter, fontStyle = FontStyle.Bold };
        var sub   = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
        var btn   = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };

        int arrows = GameStats.Instance != null ? GameStats.Instance.arrows : 0;

        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot == null) continue;

            float x = x0 + i * (w + gap);
            GUI.Box(new Rect(x, y, w, h), GUIContent.none);

            string name = Tower.NameFor(slot.presetKind);

            if (!slot.IsUnlocked)
            {
                GUI.Label(new Rect(x, y + 4f, w, 22f), $"{name} Tower", title);
                GUI.Label(new Rect(x, y + 26f, w, 18f), "Locked", sub);

                bool canAfford = arrows >= slot.unlockCost;
                GUI.enabled = canAfford;
                if (GUI.Button(new Rect(x + 10f, y + h - 38f, w - 20f, 30f),
                    $"Unlock  {slot.unlockCost} Arrows", btn))
                    slot.TryUnlock();
                GUI.enabled = true;
            }
            else
            {
                GUI.Label(new Rect(x, y + 4f, w, 22f), $"{name} T{slot.Tower.tier}", title);
                GUI.Label(new Rect(x, y + 26f, w, 18f),
                    $"DMG {slot.Tower.Damage:0}   RoF {slot.Tower.FireRate:0.0}/s", sub);

                if (slot.Tower.tier < 3)
                {
                    int cost = slot.NextUpgradeCost();
                    bool canAfford = arrows >= cost;
                    GUI.enabled = canAfford;
                    if (GUI.Button(new Rect(x + 10f, y + h - 38f, w - 20f, 30f),
                        $"Upgrade T{slot.Tower.tier + 1}  {cost}", btn))
                        slot.TryUpgrade();
                    GUI.enabled = true;
                }
                else
                {
                    GUI.Label(new Rect(x + 10f, y + h - 34f, w - 20f, 26f), "MAX", title);
                }
            }
        }
    }
}
