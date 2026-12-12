using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuestManager : MonoBehaviour
{
    [Header("Quests & UI")]
    public List<Quest> activeQuests = new List<Quest>();
    public List<Quest> allQuests = new List<Quest>();
    public Transform questListContainer;
    public GameObject questButtonPrefab;
    public QuestWindow questWindow;

    [Header("Formatting")]
    [SerializeField] private string bulletPrefix = "• ";

    private readonly Dictionary<Quest, GameObject> questButtons = new Dictionary<Quest, GameObject>();

    private void Awake()
    {
        if (questWindow == null)
        {
            questWindow = FindAnyObjectByType<QuestWindow>(FindObjectsInactive.Include);
        }

        if (activeQuests == null)
        {
            activeQuests = new List<Quest>();
        }

        foreach (Quest quest in activeQuests)
        {
            if (quest == null) continue;
            SetupQuest(quest, resetProgress: false);
        }
    }

    public void GrantQuest(Quest quest)
    {
        if (quest == null) return;

        if (!activeQuests.Contains(quest))
        {
            activeQuests.Add(quest);
        }

        SetupQuest(quest, resetProgress: true);
    }

    public void StartNewGame(bool clearActiveQuests = true)
    {
        if (clearActiveQuests && activeQuests != null)
        {
            activeQuests.Clear();
        }

        foreach (var pair in questButtons)
        {
            if (pair.Value != null)
            {
                Destroy(pair.Value);
            }
        }
        questButtons.Clear();

        ResetAllQuests();
    }

    public void ResetAllQuests()
    {
        HashSet<Quest> questsToReset = new HashSet<Quest>();

        if (allQuests != null)
        {
            foreach (Quest q in allQuests)
            {
                if (q != null) questsToReset.Add(q);
            }
        }

        if (activeQuests != null)
        {
            foreach (Quest q in activeQuests)
            {
                if (q != null) questsToReset.Add(q);
            }
        }

        foreach (Quest quest in questsToReset)
        {
            quest.ResetQuest();
            quest.onQuestCompleted.RemoveListener(OnQuestCompleted);
            quest.onQuestCompleted.AddListener(OnQuestCompleted);
        }

        if (questWindow != null)
        {
            questWindow.RefreshUI();
        }
    }

    private void SetupQuest(Quest quest, bool resetProgress)
    {
        if (resetProgress)
        {
            quest.ResetQuest();
        }
        else
        {
            quest.Initialize();
        }

        quest.onQuestCompleted.RemoveListener(OnQuestCompleted);
        quest.onQuestCompleted.AddListener(OnQuestCompleted);

        if (questButtonPrefab == null || questListContainer == null) return;

        if (questButtons.TryGetValue(quest, out GameObject existingBtn) && existingBtn != null)
        {
            existingBtn.SetActive(true);
            return;
        }

        GameObject btnObj = Instantiate(questButtonPrefab, questListContainer);
        questButtons[quest] = btnObj;

        Image icon = btnObj.GetComponentInChildren<Image>();
        if (icon != null && quest.information.icon != null)
        {
            icon.sprite = quest.information.icon;
        }

        TMP_Text label = btnObj.GetComponentInChildren<TMP_Text>();
        if (label != null)
        {
            label.text = quest.information.title;
        }

        Button btn = btnObj.GetComponent<Button>();
        if (btn != null)
        {
            Quest capturedQuest = quest;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                if (questWindow != null)
                {
                    questWindow.Initialize(capturedQuest, false);
                }
            });
        }
    }

    private string BuildGoalsSummary(Quest quest)
    {
        if (quest.goals == null || quest.goals.Count == 0)
        {
            return $"{bulletPrefix}Complete the quest";
        }

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < quest.goals.Count; i++)
        {
            Quest.Goal goal = quest.goals[i];
            if (goal == null) continue;

            string goalLabel = GetGoalLabel(goal, i);
            int required = Mathf.Max(1, goal.requiredAmount);
            int current = Mathf.Clamp(goal.currentAmount, 0, required);

            if (sb.Length > 0) sb.AppendLine();
            sb.Append($"{bulletPrefix}{goalLabel} ({current}/{required})");
        }

        return sb.ToString();
    }

    private static string GetGoalLabel(Quest.Goal goal, int index)
    {
        string desc = goal.GetDescription();
        if (!string.IsNullOrWhiteSpace(desc))
        {
            return desc.Trim();
        }

        return $"Objective {index + 1}";
    }

    public void CompleteBuildingGoal(string buildingName)
    {
        foreach (Quest quest in activeQuests)
        {
            if (quest == null) continue;

            foreach (Quest.Goal goal in quest.goals)
            {
                if (goal is Quest.BuildingGoal buildingGoal)
                {
                    buildingGoal.OnBuildingBuilt(buildingName);
                }
            }
        }
    }

    private void OnQuestCompleted(Quest quest)
    {
        Debug.Log($"Completed quest: {quest.information.title}");
        if (questButtons.TryGetValue(quest, out GameObject btnObj) && btnObj != null)
        {
            btnObj.SetActive(false);
        }
    }

#if UNITY_EDITOR
    private void OnApplicationQuit()
    {
        ResetAllQuests();
    }
#endif
}