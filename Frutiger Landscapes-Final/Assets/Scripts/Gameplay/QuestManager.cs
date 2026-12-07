using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuestManager : MonoBehaviour
{
    public List<Quest> activeQuests = new List<Quest>();
    public Transform questListContainer;
    public GameObject questButtonPrefab;
    public QuestWindow questWindow;

    private readonly Dictionary<Quest, GameObject> questButtons = new Dictionary<Quest, GameObject>();

    private void Awake()
    {
        if (questWindow != null)
        {
            questWindow.gameObject.SetActive(false);
        }

        foreach (Quest quest in activeQuests)
        {
            if (quest == null) continue;

            quest.Initialize();
            quest.onQuestCompleted.AddListener(OnQuestCompleted);

            if (questButtonPrefab != null && questListContainer != null)
            {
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
                    btn.onClick.AddListener(() =>
                    {
                        if (questWindow != null)
                        {
                            questWindow.Initialize(capturedQuest);
                        }
                    });
                }
            }
        }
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
}