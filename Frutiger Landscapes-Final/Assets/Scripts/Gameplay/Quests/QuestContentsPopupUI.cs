using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class QuestContentsPopupUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private QuestManager questManager;
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text goalsListText;
    [SerializeField] private Button closeButton;

    [Header("Re-View Quest Details Anytime")]
    [SerializeField] private bool enableToggleHotkey = true;
    [SerializeField] private Key toggleKey = Key.J;
    [SerializeField] private bool autoHideOnInitialGrant = true;
    [SerializeField] private float displayDuration = 5f;
    [SerializeField] private string bulletPrefix = "• ";

    private Quest lastShownQuest;
    private Coroutine hideRoutine;

    private void Awake()
    {
        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>(FindObjectsInactive.Exclude);
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(HidePopup);
        }

        if (popupRoot != null)
        {
            popupRoot.SetActive(false);
        }
    }

    private void OnEnable()
    {
        QuestProgress progress = QuestProgress.Instance ?? FindAnyObjectByType<QuestProgress>(FindObjectsInactive.Exclude);
        if (progress != null)
        {
            progress.onProgressChanged.RemoveListener(RefreshIfOpen);
            progress.onProgressChanged.AddListener(RefreshIfOpen);
        }
    }

    private void OnDisable()
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        QuestProgress progress = QuestProgress.Instance ?? FindAnyObjectByType<QuestProgress>(FindObjectsInactive.Exclude);
        if (progress != null)
        {
            progress.onProgressChanged.RemoveListener(RefreshIfOpen);
        }
    }

    private void Update()
    {
        if (!enableToggleHotkey || Keyboard.current == null) return;

        if (Keyboard.current[toggleKey].wasPressedThisFrame)
        {
            ToggleActiveQuestPopup();
        }
    }

    public void ToggleActiveQuestPopup()
    {
        if (popupRoot != null && popupRoot.activeSelf)
        {
            HidePopup();
            return;
        }

        Quest active = GetCurrentActiveQuest();
        if (active != null)
        {
            ShowQuestContents(active, false);
        }
    }

    public void ShowQuestContents(Quest quest)
    {
        ShowQuestContents(quest, autoHideOnInitialGrant);
    }

    public void ShowQuestContents(Quest quest, bool autoCloseAfterDelay)
    {
        if (quest == null) return;

        lastShownQuest = quest;
        PopulateUI(quest);

        if (popupRoot != null)
        {
            popupRoot.SetActive(true);
        }

        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        if (autoCloseAfterDelay && displayDuration > 0f && isActiveAndEnabled)
        {
            hideRoutine = StartCoroutine(HideAfterDelay());
        }
    }

    public void HidePopup()
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        if (popupRoot != null)
        {
            popupRoot.SetActive(false);
        }
    }

    private void RefreshIfOpen()
    {
        if (popupRoot == null || !popupRoot.activeSelf) return;

        Quest active = GetCurrentActiveQuest();
        if (active != null)
        {
            PopulateUI(active);
        }
    }

    private Quest GetCurrentActiveQuest()
    {
        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>(FindObjectsInactive.Exclude);
        }

        if (questManager != null && questManager.activeQuests != null)
        {
            for (int i = questManager.activeQuests.Count - 1; i >= 0; i--)
            {
                if (questManager.activeQuests[i] != null)
                {
                    return questManager.activeQuests[i];
                }
            }
        }

        return lastShownQuest;
    }

    private void PopulateUI(Quest quest)
    {
        if (titleText != null)
        {
            titleText.text = string.IsNullOrWhiteSpace(quest.information.title)
                ? quest.name
                : quest.information.title;
        }

        if (descriptionText != null)
        {
            descriptionText.text = quest.information.description ?? string.Empty;
        }

        if (goalsListText != null)
        {
            goalsListText.text = BuildGoalsSummary(quest);
        }
    }

    private string BuildGoalsSummary(Quest quest)
    {
        if (quest.goals == null || quest.goals.Count == 0)
        {
            return $"{bulletPrefix}Complete the quest";
        }

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < quest.goals.Count; i++)
        {
            Quest.Goal goal = quest.goals[i];
            if (goal == null) continue;

            string goalLabel = GetGoalLabel(goal, i);
            int required = Mathf.Max(1, goal.requiredAmount);
            int current = Mathf.Clamp(goal.currentAmount, 0, required);

            if (sb.Length > 0) sb.AppendLine();
            sb.Append($"{bulletPrefix}{goalLabel} ({current}/{required})");
        }

        return sb.ToString();
    }

    private static string GetGoalLabel(Quest.Goal goal, int index)
    {
        var type = goal.GetType();
        string[] candidateNames = { "description", "title", "goalName", "taskName", "name" };

        foreach (string fieldName in candidateNames)
        {
            var field = type.GetField(fieldName);
            if (field != null && field.FieldType == typeof(string))
            {
                string val = field.GetValue(goal) as string;
                if (!string.IsNullOrWhiteSpace(val)) return val.Trim();
            }

            var prop = type.GetProperty(fieldName);
            if (prop != null && prop.PropertyType == typeof(string) && prop.CanRead)
            {
                string val = prop.GetValue(goal) as string;
                if (!string.IsNullOrWhiteSpace(val)) return val.Trim();
            }
        }

        return $"Objective {index + 1}";
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        HidePopup();
    }
}