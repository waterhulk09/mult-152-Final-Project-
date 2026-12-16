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
    public List<Quest> unlockedQuests = new List<Quest>();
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

    public bool IsQuestUnlocked(Quest quest)
    {
        if (quest == null) return true;
        return !quest.startsLocked || unlockedQuests.Contains(quest) || activeQuests.Contains(quest);
    }

    public bool IsQuestActive(Quest quest)
    {
        return quest != null && activeQuests != null && activeQuests.Contains(quest);
    }

    public void GrantQuest(Quest quest)
    {
        if (quest == null) return;

        bool alreadyActive = activeQuests.Contains(quest);
        if (!alreadyActive)
        {
            activeQuests.Add(quest);
        }

        SetupQuest(quest, resetProgress: !alreadyActive);
    }

    public void StartNewGame(bool clearActiveQuests = true)
    {
        if (clearActiveQuests && activeQuests != null)
        {
            activeQuests.Clear();
        }

        if (unlockedQuests != null)
        {
            unlockedQuests.Clear();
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

        // 1. Unlock and grant follow-up quests
        if (quest.questsToUnlock != null)
        {
            foreach (Quest nextQuest in quest.questsToUnlock)
            {
                if (nextQuest == null) continue;

                if (!unlockedQuests.Contains(nextQuest))
                {
                    unlockedQuests.Add(nextQuest);
                }

                GrantQuest(nextQuest);
            }
        }

        // 2. If this was a sub-quest, update its parent main quest
        if (quest.parentMainQuest != null)
        {
            EvaluateMainQuest(quest.parentMainQuest);
        }
    }

    private void EvaluateMainQuest(Quest mainQuest)
    {
        if (mainQuest == null || mainQuest.subQuests == null || mainQuest.subQuests.Count == 0)
            return;

        int completedSubQuests = 0;
        foreach (Quest subQuest in mainQuest.subQuests)
        {
            if (subQuest != null && subQuest.completed)
            {
                completedSubQuests++;
            }
        }

        if (!activeQuests.Contains(mainQuest))
        {
            GrantQuest(mainQuest);
        }

        if (mainQuest.goals != null && mainQuest.goals.Count > 0)
        {
              int clamped = Mathf.Min(completedSubQuests, Mathf.Max(1, mainQuest.goals[0].requiredAmount)); 
              
              mainQuest.SetGoalProgress(0, clamped, false);
        }

        if (questWindow != null)
        {
            questWindow.RefreshUI();
        }

        if (completedSubQuests >= mainQuest.subQuests.Count)
        {
            mainQuest.CompleteQuest();
        }
    }

#if UNITY_EDITOR
    private void OnApplicationQuit()
    {
        ResetAllQuests();
    }
#endif
}
