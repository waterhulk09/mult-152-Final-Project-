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
            ResetProgress();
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
            onGoalCompleted?.Invoke();
            onGoalCompleted?.RemoveAllListeners();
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

    [SerializeReference]
    public List<Goal> goals = new List<Goal>();

    public QuestCompletedEvent onQuestCompleted;
    public bool completed { get; private set; }

    public void Initialize()
    {
        ResetQuest();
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

    private void CheckGoals()
    {
        foreach (Goal goal in goals)
        {
            if (goal != null && !goal.completed)
            {
                return;
            }
        }

        completed = true;
        GiveReward();
        onQuestCompleted?.Invoke(this);
        onQuestCompleted?.RemoveAllListeners();
    }

    private void GiveReward()
    {
        Debug.Log($"Quest '{information.title}' completed! Reward -> Currency: {reward.currency}, XP: {reward.experience}");
    }
}