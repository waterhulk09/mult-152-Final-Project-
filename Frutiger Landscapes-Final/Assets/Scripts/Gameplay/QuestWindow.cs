using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuestWindow : MonoBehaviour
{
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public Image iconImage;

    public Transform goalContainer;
    public GameObject goalPrefab;

    private readonly List<GameObject> spawnedGoals = new List<GameObject>();

    public void Initialize(Quest quest)
    {
        if (quest == null) return;

        gameObject.SetActive(true);
        ClearGoals();

        if (titleText != null) titleText.text = quest.information.title;
        if (descriptionText != null) descriptionText.text = quest.information.description;
        if (iconImage != null) iconImage.sprite = quest.information.icon;

        if (goalPrefab == null || goalContainer == null) return;

        foreach (Quest.Goal goal in quest.goals)
        {
            if (goal == null) continue;

            GameObject item = Instantiate(goalPrefab, goalContainer);
            spawnedGoals.Add(item);

            TMP_Text goalLabel = item.GetComponentInChildren<TMP_Text>();
            if (goalLabel != null)
            {
                goalLabel.text = goal.GetDescription();
            }

            Button skipButton = item.GetComponentInChildren<Button>();
            if (skipButton != null)
            {
                Quest.Goal capturedGoal = goal;
                skipButton.gameObject.SetActive(!capturedGoal.completed);
                skipButton.onClick.RemoveAllListeners();
                skipButton.onClick.AddListener(() =>
                {
                    capturedGoal.Skip();
                    Initialize(quest);
                });
            }
        }
    }

    public void CloseWindow()
    {
        ClearGoals();
        gameObject.SetActive(false);
    }

    private void ClearGoals()
    {
        foreach (GameObject go in spawnedGoals)
        {
            if (go != null) Destroy(go);
        }
        spawnedGoals.Clear();
    }
}