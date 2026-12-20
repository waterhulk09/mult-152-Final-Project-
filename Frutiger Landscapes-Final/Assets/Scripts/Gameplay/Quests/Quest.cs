using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class QuestCompletedEvent : UnityEvent<Quest> { }

[CreateAssetMenu(fileName = "New Quest", menuName = "Quests/Quest")]
public class Quest : ScriptableObject
{
    [Serializable]
    public struct Info
    {
        public string title;
        public Sprite icon;
        [TextArea] public string description;
    }

    [Serializable]
    public struct Reward
    {
        public int currency;
        public int experience;
    }

    [Serializable]
    public abstract class Goal
    {
        [TextArea] public string description;
        public int currentAmount { get; protected set; }
        public int requiredAmount = 1;

        [HideInInspector]
        public bool completed;

        public UnityEvent onGoalCompleted;

        public virtual string GetDescription()
        {
            return description;
        }

        public virtual void Initialize()
        {
            onGoalCompleted ??= new UnityEvent();
        }

        public void ResetProgress()
        {
            completed = false;
            currentAmount = 0;
            onGoalCompleted = new UnityEvent();
        }

        public void AddProgress(int amount)
        {
            if (completed || amount == 0) return;

            int maxAmount = Mathf.Max(1, requiredAmount);
            currentAmount = Mathf.Clamp(currentAmount + amount, 0, maxAmount);
            Evaluate();
        }

        public void SetProgress(int amount, bool isCompleted)
        {
            int maxAmount = Mathf.Max(1, requiredAmount);
            currentAmount = Mathf.Clamp(amount, 0, maxAmount);
            bool shouldComplete = isCompleted || currentAmount >= maxAmount;

            if (shouldComplete)
            {
                Complete();
            }
            else
            {
                completed = false;
            }
        }

        public void Evaluate()
        {
            if (currentAmount >= Mathf.Max(1, requiredAmount))
            {
                Complete();
            }
        }

        public void Complete()
        {
            completed = true;
            onGoalCompleted ??= new UnityEvent();
            onGoalCompleted.Invoke();
            onGoalCompleted.RemoveAllListeners();
        }

        public void Skip()
        {
            Debug.Log($"Goal skipped/completed: {GetDescription()}");
            Complete();
        }
    }

    [Serializable]
    public class BuildingGoal : Goal
    {
        public string buildingName;

        public override string GetDescription()
        {
            return string.IsNullOrEmpty(description)
                ? $"Build {buildingName} ({currentAmount}/{requiredAmount})"
                : description;
        }

        public override void Initialize()
        {
            base.Initialize();
            // Hook this into your game's building event/manager:
            // EventManager.Instance.AddListener<BuildingEvent>(OnBuildingCompleted);
        }

        public void OnBuildingBuilt(string builtName)
        {
            if (completed) return;

            if (builtName == buildingName)
            {
                AddProgress(1);
            }
        }
    }

    public Info information;
    public Reward reward;

    [Header("Quest Chaining & Locks")]
    public bool startsLocked = false;
    public Quest parentMainQuest;
    public List<Quest> subQuests = new List<Quest>();
    public List<Quest> questsToUnlock = new List<Quest>();

    [SerializeReference]
    public List<Goal> goals = new List<Goal>();

    public QuestCompletedEvent onQuestCompleted;
    public bool completed { get; private set; }

    public void Initialize()
    {
        onQuestCompleted ??= new QuestCompletedEvent();

        if (goals == null) return;

        foreach (Goal goal in goals)
        {
            if (goal == null) continue;
            goal.Initialize();
            goal.onGoalCompleted.RemoveListener(CheckGoals);
            goal.onGoalCompleted.AddListener(CheckGoals);
        }
    }

    public void ResetQuest()
    {
        completed = false;
        onQuestCompleted = new QuestCompletedEvent();

        if (goals == null) return;

        foreach (Goal goal in goals)
        {
            if (goal == null) continue;
            goal.ResetProgress();
            goal.onGoalCompleted.AddListener(CheckGoals);
        }
    }

    public void SetCompletedState(bool isCompleted)
    {
        completed = isCompleted;
    }

    public void SetGoalProgress(int goalIndex, int amount, bool isCompleted = false)
    {
        if (goals == null || goalIndex < 0 || goalIndex >= goals.Count) return;
        Goal targetGoal = goals[goalIndex];
        if (targetGoal == null) return;

        targetGoal.SetProgress(amount, isCompleted);
        if (targetGoal.completed)
        {
            CheckGoals();
        }
    }

    public void CompleteQuest()
    {
        if (completed) return;

        completed = true;
        GiveReward();
        onQuestCompleted ??= new QuestCompletedEvent();
        onQuestCompleted.Invoke(this);
        onQuestCompleted.RemoveAllListeners();
    }

    public bool AreAllGoalsCompleted()
    {
        if (goals == null || goals.Count == 0) return false;

        foreach (Goal goal in goals)
        {
            if (goal != null && !goal.completed)
            {
                return false;
            }
        }

        return true;
    }

    private void CheckGoals()
    {
        if (goals == null) return;

        foreach (Goal goal in goals)
        {
            if (goal != null && !goal.completed)
            {
                return;
            }
        }

        CompleteQuest();
    }

    private void GiveReward()
    {
        Debug.Log($"Quest '{information.title}' completed! Reward -> Currency: {reward.currency}, XP: {reward.experience}");
    }
}
