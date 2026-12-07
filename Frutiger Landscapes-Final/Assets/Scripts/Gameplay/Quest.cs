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
            completed = false;
            currentAmount = 0;
            onGoalCompleted = new UnityEvent();
        }

        public void Evaluate()
        {
            if (currentAmount >= requiredAmount)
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
                currentAmount++;
                Evaluate();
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
        completed = false;
        onQuestCompleted = new QuestCompletedEvent();

        foreach (Goal goal in goals)
        {
            if (goal == null) continue;
            goal.Initialize();
            goal.onGoalCompleted.AddListener(CheckGoals);
        }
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