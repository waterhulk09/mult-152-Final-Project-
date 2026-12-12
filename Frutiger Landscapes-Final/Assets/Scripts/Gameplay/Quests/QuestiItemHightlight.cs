using System;
using UnityEngine;

public class QuestItemHighlight : MonoBehaviour
{
    [Header("Quest Match")]
    [SerializeField] private QuestManager questManager;
    [SerializeField] private string questTitle = "Complete the Tutorial";
    [SerializeField] private int goalIndex = 0;

    [Header("White Outline Visuals")]
    [SerializeField] private GameObject outlineObject;
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Material outlineMaterial;

    private Material baseMaterial;
    private bool isCollected;

    private void Awake()
    {
        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>(FindObjectsInactive.Exclude);
        }

        if (targetRenderer != null)
        {
            baseMaterial = targetRenderer.sharedMaterial;
        }

        SetHighlightActive(false);
    }

    private void OnEnable()
    {
        QuestProgress progress = QuestProgress.Instance ?? FindAnyObjectByType<QuestProgress>(FindObjectsInactive.Exclude);
        if (progress != null)
        {
            progress.onProgressChanged.RemoveListener(RefreshHighlight);
            progress.onProgressChanged.AddListener(RefreshHighlight);
        }

        RefreshHighlight();
    }

    private void OnDisable()
    {
        QuestProgress progress = QuestProgress.Instance ?? FindAnyObjectByType<QuestProgress>(FindObjectsInactive.Exclude);
        if (progress != null)
        {
            progress.onProgressChanged.RemoveListener(RefreshHighlight);
        }
    }

    public void MarkCollected()
    {
        isCollected = true;
        SetHighlightActive(false);
    }

    public void RefreshHighlight()
    {
        if (isCollected)
        {
            SetHighlightActive(false);
            return;
        }

        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>(FindObjectsInactive.Exclude);
        }

        SetHighlightActive(IsTargetQuestActive());
    }

    private bool IsTargetQuestActive()
    {
        if (questManager == null || questManager.activeQuests == null)
            return false;

        string targetClean = (questTitle ?? string.Empty).Trim();

        foreach (Quest q in questManager.activeQuests)
        {
            if (q == null || q.completed) continue;

            string currentClean = (q.information.title ?? string.Empty).Trim();
            bool titleMatches = string.IsNullOrEmpty(targetClean) ||
                                string.Equals(currentClean, targetClean, StringComparison.OrdinalIgnoreCase);

            if (!titleMatches) continue;

            if (q.goals != null && goalIndex >= 0 && goalIndex < q.goals.Count)
            {
                Quest.Goal goal = q.goals[goalIndex];
                if (goal != null && goal.completed)
                {
                    return false;
                }
            }

            return true;
        }

        return false;
    }

    private void SetHighlightActive(bool active)
    {
        if (outlineObject != null && outlineObject.activeSelf != active)
        {
            outlineObject.SetActive(active);
        }

        if (targetRenderer != null && outlineMaterial != null && baseMaterial != null)
        {
            Material desired = active ? outlineMaterial : baseMaterial;
            if (targetRenderer.sharedMaterial != desired)
            {
                targetRenderer.sharedMaterial = desired;
            }
        }
    }
}