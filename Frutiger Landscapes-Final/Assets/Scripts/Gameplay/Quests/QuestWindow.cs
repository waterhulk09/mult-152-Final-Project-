using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class QuestWindow : MonoBehaviour
{
    [Header("Popup Root & Quest Info")]
    [SerializeField] private QuestManager questManager;
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text goalsListText;
    [SerializeField] private Button closeButton;

    [Header("Goal List Formatting")]
    [SerializeField] private bool showProgressCounts = true;
    [SerializeField] private string bulletPrefix = "• ";

    [Header("Re-View & Auto-Hide")]
    [SerializeField] private bool enableToggleAction = true;
    [Tooltip("Assign your Input System action here (e.g., Quest toggle) once bound.")]
    [SerializeField] private InputActionReference toggleAction;
    [SerializeField] private bool autoHideOnInitialGrant = false;
    [SerializeField] private float displayDuration = 5f;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 1f;
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;

    private Quest currentQuest;
    private QuestProgress subscribedProgress;
    private Coroutine hideRoutine;

    private void Awake()
    {
        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>(FindObjectsInactive.Exclude);
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseWindow);
        }

        if (popupRoot != null)
        {
            popupRoot.SetActive(false);
        }
    }

    private void Start()
    {
        TrySubscribeToProgress();
    }

    private void OnEnable()
    {
        if (toggleAction != null)
        {
            toggleAction.action.Enable();
        }

        TrySubscribeToProgress();
    }

    private void OnDisable()
    {
        StopHideRoutine();
        UnsubscribeFromProgress();

        if (toggleAction != null)
        {
            toggleAction.action.Disable();
        }
    }

    private void Update()
    {
        if (subscribedProgress == null)
        {
            TrySubscribeToProgress();
        }

        if (enableToggleAction && toggleAction != null && toggleAction.action.WasPressedThisFrame())
        {
            ToggleActiveQuestPopup();
        }

        // Keep text live if open and progress changes without an event
        if (popupRoot != null && popupRoot.activeSelf)
        {
            Quest active = GetCurrentActiveQuest();
            if (active != null)
            {
                currentQuest = active;
                UpdateGoalsText(active);
            }
        }
    }

    public void ToggleActiveQuestPopup()
    {
        if (popupRoot != null && popupRoot.activeSelf)
        {
            CloseWindow();
            return;
        }

        Quest active = GetCurrentActiveQuest();
        if (active != null)
        {
            Initialize(active, false);
        }
    }

    // Compatible with QuestContentsPopupUI.ShowQuestContents(Quest) calls
    public void ShowQuestContents(Quest quest)
    {
        Initialize(quest, autoHideOnInitialGrant);
    }

    public void Initialize(Quest quest)
    {
        Initialize(quest, autoHideOnInitialGrant);
    }

    public void Initialize(Quest quest, bool autoCloseAfterDelay)
    {
        if (quest == null) return;

        bool wasOpen = popupRoot != null && popupRoot.activeSelf;

        currentQuest = quest;
        RebuildContent(quest);

        if (popupRoot != null)
        {
            popupRoot.SetActive(true);
        }

        if (!wasOpen)
        {
            PlaySound(openSound);
        }

        StopHideRoutine();

        if (autoCloseAfterDelay && displayDuration > 0f && isActiveAndEnabled)
        {
            hideRoutine = StartCoroutine(HideAfterDelay());
        }
    }

    public void CloseWindow()
    {
        bool wasOpen = popupRoot != null && popupRoot.activeSelf;

        StopHideRoutine();

        if (popupRoot != null)
        {
            popupRoot.SetActive(false);
        }

        if (wasOpen)
        {
            PlaySound(closeSound);
        }
    }

    public void RefreshUI()
    {
        Quest active = GetCurrentActiveQuest();
        if (active != null)
        {
            currentQuest = active;
            RebuildContent(active);
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip == null) return;

        if (audioSource != null)
        {
            audioSource.PlayOneShot(clip, sfxVolume);
        }
        else
        {
            AudioSource.PlayClipAtPoint(clip, transform.position, sfxVolume);
        }
    }

    private void TrySubscribeToProgress()
    {
        QuestProgress progress = QuestProgress.Instance ?? FindAnyObjectByType<QuestProgress>(FindObjectsInactive.Exclude);
        if (progress == null || progress == subscribedProgress) return;

        UnsubscribeFromProgress();
        subscribedProgress = progress;
        subscribedProgress.onProgressChanged.AddListener(RefreshUI);
    }

    private void UnsubscribeFromProgress()
    {
        if (subscribedProgress != null)
        {
            subscribedProgress.onProgressChanged.RemoveListener(RefreshUI);
            subscribedProgress = null;
        }
    }

    private void StopHideRoutine()
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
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

        return currentQuest;
    }

    private void RebuildContent(Quest quest)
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

        if (iconImage != null)
        {
            iconImage.sprite = quest.information.icon;
            iconImage.enabled = quest.information.icon != null;
        }

        UpdateGoalsText(quest);
    }

    private void UpdateGoalsText(Quest quest)
    {
        if (goalsListText == null || quest == null) return;
        goalsListText.text = BuildGoalsSummary(quest);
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

            string baseText = string.IsNullOrWhiteSpace(goal.GetDescription())
                ? $"Objective {i + 1}"
                : goal.GetDescription().Trim();

            if (sb.Length > 0) sb.AppendLine();

            if (showProgressCounts)
            {
                int required = Mathf.Max(1, goal.requiredAmount);
                int current = Mathf.Clamp(goal.currentAmount, 0, required);
                sb.Append($"{bulletPrefix}{baseText} ({current}/{required})");
            }
            else
            {
                sb.Append($"{bulletPrefix}{baseText}");
            }
        }

        return sb.ToString();
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        CloseWindow();
    }
}
