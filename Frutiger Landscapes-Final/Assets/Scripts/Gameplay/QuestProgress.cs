using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class QuestProgress : MonoBehaviour
{
    public static QuestProgress Instance { get; private set; }

    [Header("References")]
    [SerializeField] private QuestManager questManager;
    [SerializeField] private QuestWindow questWindow;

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
            questManager = FindAnyObjectByType<QuestManager>();
        }
    }

    public void AddProgress(string questTitle, int goalIndex, int amount = 1)
    {
        Debug.Log($"[QuestProgress] AddProgress called -> title: '{questTitle}', goal: {goalIndex}, amount: {amount}");

        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>();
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

            var goal = quest.goals[goalIndex];
            if (goal == null) continue;

            int nextAmount = Mathf.Clamp(goal.currentAmount + amount, 0, goal.requiredAmount);
            bool nextCompleted = nextAmount >= goal.requiredAmount;

            SetGoalValues(goal, nextAmount, nextCompleted);
            EvaluateQuestCompletion(quest);
            NotifyProgressUpdated(quest);
            Debug.Log($"[QuestProgress] Updated '{quest.information.title}' goal {goalIndex} -> {nextAmount}/{goal.requiredAmount}");
            return;
        }

        string activeSummary = string.Join(", ",
            questManager.activeQuests.Select(q =>
                q == null
                    ? "null"
                    : $"'{q.information.title}' (goals:{q.goals?.Count ?? 0})"));

        Debug.LogWarning($"[QuestProgress] No matching active quest/goal found for title '{cleanTargetTitle}' and goalIndex {goalIndex}. Active quests right now: [{activeSummary}]");
    }

    public void AddProgressByDescription(string descriptionKeyword, int amount = 1)
    {
        if (questManager == null || questManager.activeQuests == null || string.IsNullOrEmpty(descriptionKeyword))
            return;

        foreach (Quest quest in questManager.activeQuests)
        {
            if (quest == null || quest.completed || quest.goals == null) continue;

            foreach (var goal in quest.goals)
            {
                if (goal == null || goal.completed) continue;

                string desc = goal.GetDescription();
                if (!string.IsNullOrEmpty(desc) &&
                    desc.IndexOf(descriptionKeyword, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    int nextAmount = Mathf.Clamp(goal.currentAmount + amount, 0, goal.requiredAmount);
                    bool nextCompleted = nextAmount >= goal.requiredAmount;

                    SetGoalValues(goal, nextAmount, nextCompleted);
                    EvaluateQuestCompletion(quest);
                    NotifyProgressUpdated(quest);
                    return;
                }
            }
        }
    }

    public void SetGoalState(string questTitle, int goalIndex, int currentAmount, bool completed)
    {
        if (questManager == null || questManager.activeQuests == null)
            return;

        foreach (Quest quest in questManager.activeQuests)
        {
            if (quest == null || quest.information.title != questTitle)
                continue;

            if (quest.goals == null || goalIndex < 0 || goalIndex >= quest.goals.Count)
                continue;

            var goal = quest.goals[goalIndex];
            if (goal == null) continue;

            int clamped = Mathf.Clamp(currentAmount, 0, goal.requiredAmount);
            bool isDone = completed || clamped >= goal.requiredAmount;

            SetGoalValues(goal, clamped, isDone);
            return;
        }
    }

    public void SetQuestCompleted(string questTitle, bool completed)
    {
        if (questManager == null || questManager.activeQuests == null)
            return;

        foreach (Quest quest in questManager.activeQuests)
        {
            if (quest == null || quest.information.title != questTitle)
                continue;

            SetQuestCompletedState(quest, completed);

            if (completed && quest.goals != null)
            {
                foreach (var goal in quest.goals)
                {
                    if (goal == null) continue;
                    SetGoalValues(goal, goal.requiredAmount, true);
                }
            }

            if (completed)
            {
                onQuestCompleted?.Invoke(quest);
            }

            return;
        }
    }

    public bool AreAllQuestsCompleted()
    {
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
            foreach (var goal in quest.goals)
            {
                if (goal == null) continue;
                if (goal.currentAmount >= goal.requiredAmount)
                {
                    SetGoalValues(goal, goal.currentAmount, true);
                }
                if (!goal.completed)
                {
                    allGoalsDone = false;
                }
            }
        }

        bool finalCompleted = allGoalsDone || quest.completed;
        SetQuestCompletedState(quest, finalCompleted);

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
            Quest activeQuest = TryGetMember<Quest>(questWindow, "currentQuest");
            TryRefreshQuestWindow(activeQuest);
        }
    }

    private void NotifyProgressUpdated(Quest quest)
    {
        onProgressChanged?.Invoke();

        if (questWindow != null && questWindow.gameObject.activeInHierarchy)
        {
            Quest activeQuest = TryGetMember<Quest>(questWindow, "currentQuest");
            if (activeQuest == null || activeQuest == quest)
            {
                TryRefreshQuestWindow(activeQuest ?? quest);
            }
        }
    }

    private void TryRefreshQuestWindow(Quest quest)
    {
        if (questWindow == null) return;

        Type type = questWindow.GetType();
        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        string[] questMethods = { "OpenWindow", "ShowQuest", "DisplayQuest", "SetQuest", "Populate", "BindQuest" };
        if (quest != null)
        {
            foreach (string methodName in questMethods)
            {
                MethodInfo method = type.GetMethod(methodName, flags, null, new[] { typeof(Quest) }, null);
                if (method != null)
                {
                    method.Invoke(questWindow, new object[] { quest });
                    return;
                }
            }
        }

        string[] noArgMethods = { "Refresh", "RefreshUI", "UpdateUI", "Redraw", "Open" };
        foreach (string methodName in noArgMethods)
        {
            MethodInfo method = type.GetMethod(methodName, flags, null, Type.EmptyTypes, null);
            if (method != null)
            {
                method.Invoke(questWindow, null);
                return;
            }
        }
    }

    private void SetGoalValues(object goal, int amount, bool completed)
    {
        TrySetMember(goal, "currentAmount", amount);
        TrySetMember(goal, "completed", completed);
    }

    private void SetQuestCompletedState(Quest quest, bool completed)
    {
        TrySetMember(quest, "completed", completed);
    }

    private static void TrySetMember(object target, string memberName, object value)
    {
        if (target == null) return;
        Type type = target.GetType();
        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        PropertyInfo prop = type.GetProperty(memberName, flags);
        if (prop != null && prop.CanWrite)
        {
            prop.SetValue(target, value);
            return;
        }

        FieldInfo field = type.GetField(memberName, flags);
        if (field != null)
        {
            field.SetValue(target, value);
            return;
        }

        FieldInfo backingField = type.GetField($"<{memberName}>k__BackingField", flags);
        if (backingField != null)
        {
            backingField.SetValue(target, value);
        }
    }

    private static T TryGetMember<T>(object target, string memberName) where T : class
    {
        if (target == null) return null;
        Type type = target.GetType();
        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        PropertyInfo prop = type.GetProperty(memberName, flags);
        if (prop != null && prop.CanRead)
        {
            return prop.GetValue(target) as T;
        }

        FieldInfo field = type.GetField(memberName, flags);
        if (field != null)
        {
            return field.GetValue(target) as T;
        }

        FieldInfo backingField = type.GetField($"<{memberName}>k__BackingField", flags);
        if (backingField != null)
        {
            return backingField.GetValue(target) as T;
        }

        return null;
    }
}