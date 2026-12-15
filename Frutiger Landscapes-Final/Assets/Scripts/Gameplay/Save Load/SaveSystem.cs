using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

public class SaveSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private QuestManager questManager;
    [SerializeField] private QuestProgress questProgress;
    [SerializeField] private Transform playerTransform;

    private string savePath;

    public string SaveFilePath => savePath;

    private void Awake()
    {
        savePath = Path.Combine(
            Application.persistentDataPath,
            "save.json");
    }

    private void Start()
    {
        LoadGame();
    }

    public bool HasSaveFile()
    {
        return !string.IsNullOrEmpty(savePath) && File.Exists(savePath);
    }

    public string GetRawSaveJson()
    {
        if (!HasSaveFile())
        {
            return "No save file found.";
        }

        return File.ReadAllText(savePath);
    }

    public SaveData LoadSaveDataPreview()
    {
        if (!HasSaveFile())
        {
            return null;
        }

        string json = File.ReadAllText(savePath);
        return JsonUtility.FromJson<SaveData>(json);
    }

    public string GetSaveSummaryText()
    {
        SaveData data = LoadSaveDataPreview();
        if (data == null)
        {
            return "Save Slot: Empty\nNo save file found.";
        }

        int questCount = data.quests != null ? data.quests.Count : 0;
        int completedCount = 0;
        if (data.quests != null)
        {
            foreach (QuestSaveEntry q in data.quests)
            {
                if (q != null && q.completed)
                {
                    completedCount++;
                }
            }
        }

        return $"Save File: save.json\n" +
               $"Position: ({data.playerPosX:F1}, {data.playerPosY:F1}, {data.playerPosZ:F1})\n" +
               $"Quests: {completedCount}/{questCount} completed";
    }

    public void SaveGame()
    {
        SaveData data = new SaveData();

        if (playerTransform != null)
        {
            data.playerPosX = playerTransform.position.x;
            data.playerPosY = playerTransform.position.y;
            data.playerPosZ = playerTransform.position.z;
        }

        if (questManager != null && questManager.activeQuests != null)
        {
            foreach (Quest quest in questManager.activeQuests)
            {
                if (quest == null) continue;

                QuestSaveEntry questEntry = new QuestSaveEntry
                {
                    questTitle = quest.information.title,
                    completed = quest.completed
                };

                if (quest.goals != null)
                {
                    foreach (var goal in quest.goals)
                    {
                        if (goal == null) continue;

                        questEntry.goals.Add(new GoalSaveEntry
                        {
                            description = goal.GetDescription(),
                            currentAmount = goal.currentAmount,
                            requiredAmount = goal.requiredAmount,
                            completed = goal.completed
                        });
                    }
                }

                data.quests.Add(questEntry);
            }
        }

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(savePath, json);
        Debug.Log($"Game Saved:\n{savePath}");
    }

    public void LoadGame()
    {
        if (!File.Exists(savePath))
        {
            Debug.Log("No save file found.");
            return;
        }

        string json = File.ReadAllText(savePath);
        SaveData data = JsonUtility.FromJson<SaveData>(json);

        if (data != null)
        {
            ApplyQuestProgress(data.quests);

            if (playerTransform != null)
            {
                Vector3 loadedPosition = new Vector3(data.playerPosX, data.playerPosY, data.playerPosZ);

                CharacterController controller = playerTransform.GetComponent<CharacterController>();
                if (controller != null)
                {
                    controller.enabled = false;
                }

                playerTransform.position = loadedPosition;

                if (controller != null)
                {
                    controller.enabled = true;
                }
            }
        }

        if (questProgress != null)
        {
            questProgress.RefreshAfterLoad();
        }
        else if (QuestProgress.Instance != null)
        {
            QuestProgress.Instance.RefreshAfterLoad();
        }

        Debug.Log("Game Loaded");
    }

    public void DeleteSave()
    {
        if (File.Exists(savePath))
        {
            File.Delete(savePath);
            Debug.Log("Save Deleted");
        }
    }

    private void ApplyQuestProgress(List<QuestSaveEntry> savedQuests)
    {
        if (questManager == null || questManager.activeQuests == null || savedQuests == null)
            return;

        Dictionary<string, QuestSaveEntry> savedMap = new Dictionary<string, QuestSaveEntry>();
        foreach (QuestSaveEntry entry in savedQuests)
        {
            if (!string.IsNullOrEmpty(entry.questTitle) && !savedMap.ContainsKey(entry.questTitle))
            {
                savedMap.Add(entry.questTitle, entry);
            }
        }

        foreach (Quest quest in questManager.activeQuests)
        {
            if (quest == null) continue;

            if (!savedMap.TryGetValue(quest.information.title, out QuestSaveEntry entry))
                continue;

            if (quest.goals != null && entry.goals != null)
            {
                int count = Mathf.Min(quest.goals.Count, entry.goals.Count);
                for (int i = 0; i < count; i++)
                {
                    var goal = quest.goals[i];
                    GoalSaveEntry savedGoal = entry.goals[i];
                    if (goal == null || savedGoal == null) continue;

                    int clampedAmount = Mathf.Clamp(savedGoal.currentAmount, 0, goal.requiredAmount);
                    bool isGoalCompleted = savedGoal.completed || clampedAmount >= goal.requiredAmount;

                    TrySetMember(goal, "currentAmount", clampedAmount);
                    TrySetMember(goal, "completed", isGoalCompleted);
                }
            }

            TrySetMember(quest, "completed", entry.completed);
        }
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
}

[Serializable]
public class SaveData
{
    public float playerPosX;
    public float playerPosY;
    public float playerPosZ;
    public List<QuestSaveEntry> quests = new List<QuestSaveEntry>();
}

[Serializable]
public class QuestSaveEntry
{
    public string questTitle;
    public bool completed;
    public List<GoalSaveEntry> goals = new List<GoalSaveEntry>();
}

[Serializable]
public class GoalSaveEntry
{
    public string description;
    public int currentAmount;
    public int requiredAmount;
    public bool completed;
}