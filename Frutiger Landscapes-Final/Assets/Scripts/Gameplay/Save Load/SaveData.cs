using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PlayerSave
{
    public int playerHealth;

    public float playerPosX;
    public float playerPosY;
    public float playerPosZ;

    public List<LastQuestSaved> quests = new List<LastQuestSaved>();
    public List<string> completedTutorialTitles = new List<string>();

    public bool IsTutorialCompleted(string questTitle)
    {
        if (string.IsNullOrWhiteSpace(questTitle) || completedTutorialTitles == null)
            return false;

        string target = questTitle.Trim();
        for (int i = 0; i < completedTutorialTitles.Count; i++)
        {
            if (string.Equals(completedTutorialTitles[i]?.Trim(), target, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    public void MarkTutorialCompleted(string questTitle)
    {
        if (string.IsNullOrWhiteSpace(questTitle))
            return;

        if (completedTutorialTitles == null)
            completedTutorialTitles = new List<string>();

        if (!IsTutorialCompleted(questTitle))
        {
            completedTutorialTitles.Add(questTitle.Trim());
        }
    }

    public LastQuestSaved GetOrCreateQuestEntry(string questTitle)
    {
        if (quests == null)
            quests = new List<LastQuestSaved>();

        string target = (questTitle ?? string.Empty).Trim();
        for (int i = 0; i < quests.Count; i++)
        {
            if (quests[i] != null &&
                string.Equals(quests[i].questTitle?.Trim(), target, StringComparison.OrdinalIgnoreCase))
            {
                return quests[i];
            }
        }

        LastQuestSaved created = new LastQuestSaved
        {
            questTitle = target,
            isActive = true,
            completed = false,
            goals = new List<GoalSavedAmount>()
        };
        quests.Add(created);
        return created;
    }
}

[Serializable]
public class LastQuestSaved
{
    public string questTitle;
    public bool isActive;
    public bool completed;
    public List<GoalSavedAmount> goals = new List<GoalSavedAmount>();
}

[Serializable]
public class GoalSavedAmount
{
    public int goalIndex;
    public int currentAmount;
    public bool completed;
}