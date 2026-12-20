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
    [Tooltip("Single static Quest button in your tab/UI (no cloning).")]
    public Button questButton;
    [Tooltip("Optional single Image used to display the quest icon. Falls back to the button's child Image if left empty.")]
    public Image questIconImage;
    public QuestWindow questWindow;

    [Header("Formatting")]
    [SerializeField] private string bulletPrefix = "• ";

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

        if (questIconImage == null && questButton != null)
        {
            questIconImage = questButton.GetComponentInChildren<Image>(true);
        }

        HashSet<Quest> questsToBind = new HashSet<Quest>();
        if (allQuests != null)
        {
            foreach (Quest quest in allQuests)
            {
                if (quest != null) questsToBind.Add(quest);
            }
        }

        foreach (Quest quest in activeQuests)
        {
            if (quest != null) questsToBind.Add(quest);
        }

        foreach (Quest quest in questsToBind)
        {
            bool isActive = activeQuests.Contains(quest);
            SetupQuest(quest, resetProgress: false, bindUiButton: isActive);
        }

        RefreshQuestButtonVisibility();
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

        SetupQuest(quest, resetProgress: !alreadyActive, bindUiButton: true);
        RefreshQuestButtonVisibility();
    }

    public void SetQuestIcon(Quest quest)
    {
        if (questIconImage == null) return;

        if (quest != null && quest.information.icon != null)
        {
            questIconImage.sprite = quest.information.icon;
            questIconImage.enabled = true;
        }
        else
        {
            questIconImage.sprite = null;
            questIconImage.enabled = false;
        }
    }

    private void BindQuestButton(Quest quest)
    {
        if (questButton == null) return;

        if (quest == null)
        {
            questButton.onClick.RemoveAllListeners();
            questButton.gameObject.SetActive(false);
            return;
        }

        questButton.gameObject.SetActive(true);

        TMP_Text label = questButton.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = quest.information.title;
        }

        Quest capturedQuest = quest;
        questButton.onClick.RemoveAllListeners();
        questButton.onClick.AddListener(() =>
        {
            if (questWindow != null)
            {
                questWindow.Initialize(capturedQuest, false);
            }
        });
    }

    private void RefreshQuestButtonVisibility()
    {
        Quest current = GetFirstActiveIncompleteQuest();
        SetQuestIcon(current);
        BindQuestButton(current);
    }

    private Quest GetFirstActiveIncompleteQuest()
    {
        if (activeQuests == null) return null;

        for (int i = activeQuests.Count - 1; i >= 0; i--)
        {
            Quest q = activeQuests[i];
            if (q != null && !q.completed)
            {
                return q;
            }
        }

        return null;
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

        SetQuestIcon(null);
        BindQuestButton(null);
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

        RefreshQuestButtonVisibility();

        if (questWindow != null)
        {
            questWindow.RefreshUI();
        }
    }

    private void SetupQuest(Quest quest, bool resetProgress, bool bindUiButton)
    {
        if (resetProgress)
        {
            quest.ResetQuest();
        }
        else
        {
            quest.Initialize();
        }

        quest.onQuestCompleted ??= new QuestCompletedEvent();
        quest.onQuestCompleted.RemoveListener(OnQuestCompleted);
        quest.onQuestCompleted.AddListener(OnQuestCompleted);

        if (quest.completed && quest.parentMainQuest != null)
        {
            EvaluateMainQuest(quest.parentMainQuest);
        }

        if (bindUiButton)
        {
            SetQuestIcon(quest);
            BindQuestButton(quest);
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
        if (quest == null) return;

        Debug.Log($"Completed quest: {quest.information.title}");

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

        RefreshQuestButtonVisibility();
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

        bool hasGoals = mainQuest.goals != null && mainQuest.goals.Count > 0;
        if (hasGoals)
        {
            int required = Mathf.Max(1, mainQuest.goals[0].requiredAmount);
            int clamped = Mathf.Min(completedSubQuests, required);
            mainQuest.SetGoalProgress(0, clamped, clamped >= required);
        }

        if (questWindow != null)
        {
            questWindow.RefreshUI();
        }

        bool readyToComplete = hasGoals
            ? mainQuest.AreAllGoalsCompleted()
            : completedSubQuests >= mainQuest.subQuests.Count;

        if (readyToComplete)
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
