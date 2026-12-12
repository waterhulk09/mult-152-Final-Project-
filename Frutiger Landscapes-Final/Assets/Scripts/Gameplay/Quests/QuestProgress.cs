using System;
using System.Reflection;
using UnityEngine;

public class QuestProgress : MonoBehaviour
{
    public static QuestProgress Instance { get; private set; }

    [Header("References")]
    [SerializeField] private QuestManager questManager;
    [SerializeField] private QuestWindow questWindow;
    [SerializeField] private QuestContentsPopupUI questContentsPopup;

    [Header("Events")]
    public UnityEngine.Events.UnityEvent onProgressChanged;
    public UnityEngine.Events.UnityEvent<Quest> onQuestCompleted;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (questManager == null)
        {
            questManager = GetComponent<QuestManager>();
        }
        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>(FindObjectsInactive.Exclude);
        }
    }

    public void AddProgress(string questTitle, int goalIndex, int amount = 1)
    {
        Debug.Log($"[QuestProgress] AddProgress called -> title: '{questTitle}', goal: {goalIndex}, amount: {amount}");

        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>(FindObjectsInactive.Exclude);
        }

        if (questManager == null || questManager.activeQuests == null || amount == 0)
        {
            Debug.LogWarning($"[QuestProgress] Cannot add progress. Manager null? {questManager == null}, activeQuests null? {questManager?.activeQuests == null}, amount: {amount}");
            return;
        }

        string cleanTargetTitle = (questTitle ?? string.Empty).Trim();

        foreach (Quest quest in questManager.activeQuests)
        {
            if (quest == null) continue;

            string currentTitle = (quest.information.title ?? string.Empty).Trim();
            bool titleMatches = string.IsNullOrEmpty(cleanTargetTitle) ||
                                string.Equals(currentTitle, cleanTargetTitle, StringComparison.OrdinalIgnoreCase);

            if (!titleMatches) continue;

            if (quest.goals == null || goalIndex < 0 || goalIndex >= quest.goals.Count)
                continue;

            Quest.Goal goal = quest.goals[goalIndex];
            if (goal == null) continue;

            goal.AddProgress(amount);
            EvaluateQuestCompletion(quest);
            NotifyProgressUpdated(quest);
            Debug.Log($"[QuestProgress] Updated '{quest.information.title}' goal {goalIndex} -> {goal.currentAmount}/{goal.requiredAmount}");
            return;
        }

        Debug.LogWarning($"[QuestProgress] No matching active quest/goal found for title '{cleanTargetTitle}' and goalIndex {goalIndex}.");
    }

    public void AddProgressByDescription(string descriptionKeyword, int amount = 1)
    {
        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>(FindObjectsInactive.Exclude);
        }

        if (questManager == null || questManager.activeQuests == null || string.IsNullOrEmpty(descriptionKeyword))
            return;

        foreach (Quest quest in questManager.activeQuests)
        {
            if (quest == null || quest.completed || quest.goals == null) continue;

            foreach (Quest.Goal goal in quest.goals)
            {
                if (goal == null || goal.completed) continue;

                string desc = goal.GetDescription();
                if (!string.IsNullOrEmpty(desc) &&
                    desc.IndexOf(descriptionKeyword, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    goal.AddProgress(amount);
                    EvaluateQuestCompletion(quest);
                    NotifyProgressUpdated(quest);
                    return;
                }
            }
        }
    }

    public void SetGoalState(string questTitle, int goalIndex, int currentAmount, bool completed)
    {
        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>(FindObjectsInactive.Exclude);
        }

        if (questManager == null || questManager.activeQuests == null)
            return;

        foreach (Quest quest in questManager.activeQuests)
        {
            if (quest == null || quest.information.title != questTitle)
                continue;

            if (quest.goals == null || goalIndex < 0 || goalIndex >= quest.goals.Count)
                continue;

            Quest.Goal goal = quest.goals[goalIndex];
            if (goal == null) continue;

            goal.SetProgress(currentAmount, completed);
            EvaluateQuestCompletion(quest);
            NotifyProgressUpdated(quest);
            return;
        }
    }

    public void SetQuestCompleted(string questTitle, bool completed)
    {
        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>(FindObjectsInactive.Exclude);
        }

        if (questManager == null || questManager.activeQuests == null)
            return;

        foreach (Quest quest in questManager.activeQuests)
        {
            if (quest == null || quest.information.title != questTitle)
                continue;

            quest.SetCompletedState(completed);

            if (completed && quest.goals != null)
            {
                foreach (Quest.Goal goal in quest.goals)
                {
                    if (goal == null) continue;
                    goal.SetProgress(goal.requiredAmount, true);
                }
            }

            NotifyProgressUpdated(quest);

            if (completed)
            {
                onQuestCompleted?.Invoke(quest);
            }

            return;
        }
    }

    public bool AreAllQuestsCompleted()
    {
        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>(FindObjectsInactive.Exclude);
        }

        if (questManager == null || questManager.activeQuests == null)
            return true;

        foreach (Quest quest in questManager.activeQuests)
        {
            if (quest == null) continue;
            EvaluateQuestCompletion(quest);
            if (!quest.completed)
                return false;
        }

        return true;
    }

    public void RefreshAfterLoad()
    {
        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>(FindObjectsInactive.Exclude);
        }

        if (questManager != null && questManager.activeQuests != null)
        {
            foreach (Quest quest in questManager.activeQuests)
            {
                if (quest != null)
                {
                    EvaluateQuestCompletion(quest);
                }
            }
        }

        RefreshUI();
    }

    public void EvaluateQuestCompletion(Quest quest)
    {
        if (quest == null) return;

        bool wasCompleted = quest.completed;
        bool allGoalsDone = true;

        if (quest.goals != null)
        {
            foreach (Quest.Goal goal in quest.goals)
            {
                if (goal == null) continue;
                if (goal.currentAmount >= Mathf.Max(1, goal.requiredAmount) && !goal.completed)
                {
                    goal.Complete();
                }
                if (!goal.completed)
                {
                    allGoalsDone = false;
                }
            }
        }

        bool finalCompleted = allGoalsDone || quest.completed;
        quest.SetCompletedState(finalCompleted);

        if (finalCompleted && !wasCompleted)
        {
            onQuestCompleted?.Invoke(quest);
        }
    }

    public void RefreshUI()
    {
        onProgressChanged?.Invoke();

        if (questWindow != null && questWindow.gameObject.activeInHierarchy)
        {
            questWindow.RefreshUI();
        }

        if (questContentsPopup != null && questContentsPopup.gameObject.activeInHierarchy)
        {
            TryRefreshPopup(questContentsPopup);
        }
    }

    private void NotifyProgressUpdated(Quest quest)
    {
        onProgressChanged?.Invoke();

        if (questWindow != null && questWindow.gameObject.activeInHierarchy)
        {
            questWindow.RefreshUI();
        }

        if (questContentsPopup != null && questContentsPopup.gameObject.activeInHierarchy)
        {
            TryRefreshPopup(questContentsPopup, quest);
        }
    }

    private static void TryRefreshPopup(Component popup, Quest quest = null)
    {
        if (popup == null) return;

        Type type = popup.GetType();
        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        if (quest != null)
        {
            string[] questMethods = { "ShowQuestContents", "Initialize", "OpenWindow", "ShowQuest", "DisplayQuest", "SetQuest", "Populate", "BindQuest" };
            foreach (string methodName in questMethods)
            {
                MethodInfo method = type.GetMethod(methodName, flags, null, new[] { typeof(Quest) }, null);
                if (method != null)
                {
                    method.Invoke(popup, new object[] { quest });
                    return;
                }
            }
        }

        string[] noArgMethods = { "RefreshUI", "Refresh", "UpdateUI", "Redraw", "Open" };
        foreach (string methodName in noArgMethods)
        {
            MethodInfo method = type.GetMethod(methodName, flags, null, Type.EmptyTypes, null);
            if (method != null)
            {
                method.Invoke(popup, null);
                return;
            }
        }
    }
}