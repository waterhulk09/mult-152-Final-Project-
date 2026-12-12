using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QuestProgressUI : MonoBehaviour
{
    [Header("Quest & Goal Target")]
    [SerializeField] private QuestManager questManager;
    [SerializeField] private string questTitle = "";
    [SerializeField] private int goalIndex = 0;

    [Header("UI Elements")]
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private Slider progressSlider;
    [SerializeField] private Image progressFillImage;
    [SerializeField] private GameObject sliderRootToToggle;

    [Header("Display")]
    [SerializeField] private string prefix = "";
    [SerializeField] private bool hideWhenComplete = false;
    [SerializeField] private bool showSliderOnlyWhenActive = true;

    private void OnEnable()
    {
        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>();
        }

        QuestProgress progress = QuestProgress.Instance ?? FindAnyObjectByType<QuestProgress>();
        if (progress != null)
        {
            progress.onProgressChanged.RemoveListener(RefreshUI);
            progress.onProgressChanged.AddListener(RefreshUI);
        }

        RefreshUI();
    }

    private void Start()
    {
        RefreshUI();
    }

    private void OnDisable()
    {
        QuestProgress progress = QuestProgress.Instance ?? FindAnyObjectByType<QuestProgress>();
        if (progress != null)
        {
            progress.onProgressChanged.RemoveListener(RefreshUI);
        }
    }

    public void RefreshUI()
    {
        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>();
        }

        int current = 0;
        int required = 1;
        bool isDone = false;

        Quest targetQuest = FindTargetQuest();
        bool hasActiveQuest = targetQuest != null && !targetQuest.completed;

        if (targetQuest != null && targetQuest.goals != null && goalIndex >= 0 && goalIndex < targetQuest.goals.Count)
        {
            Quest.Goal goal = targetQuest.goals[goalIndex];
            if (goal != null)
            {
                current = goal.currentAmount;
                required = Mathf.Max(1, goal.requiredAmount);
                isDone = goal.completed || current >= required;
            }
        }

        float normalized = Mathf.Clamp01((float)current / required);

        if (progressText != null)
        {
            progressText.text = $"{prefix}{current}/{required}";
            if (hideWhenComplete)
            {
                progressText.gameObject.SetActive(!isDone);
            }
        }

        if (progressSlider != null)
        {
            progressSlider.minValue = 0f;
            progressSlider.maxValue = 1f;
            progressSlider.value = normalized;
        }

        if (progressFillImage != null)
        {
            progressFillImage.fillAmount = normalized;
        }

        bool shouldShowSlider = true;
        if (showSliderOnlyWhenActive)
        {
            shouldShowSlider = hasActiveQuest;
        }
        if (hideWhenComplete && isDone)
        {
            shouldShowSlider = false;
        }

        GameObject sliderTarget = sliderRootToToggle != null
            ? sliderRootToToggle
            : (progressSlider != null ? progressSlider.gameObject : null);

        if (sliderTarget != null)
        {
            sliderTarget.SetActive(shouldShowSlider);
        }
    }

    private Quest FindTargetQuest()
    {
        if (questManager == null || questManager.activeQuests == null)
            return null;

        string targetClean = (questTitle ?? string.Empty).Trim();
        Quest firstValid = null;

        foreach (Quest q in questManager.activeQuests)
        {
            if (q == null) continue;
            if (firstValid == null) firstValid = q;

            string currentClean = (q.information.title ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(targetClean) ||
                string.Equals(currentClean, targetClean, StringComparison.OrdinalIgnoreCase))
            {
                return q;
            }
        }

        return firstValid;
    }
}