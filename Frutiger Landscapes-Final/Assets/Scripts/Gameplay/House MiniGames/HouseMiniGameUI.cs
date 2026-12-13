using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HouseMiniGameUI : MonoBehaviour
{
    [Header("Controller Reference")]
    [SerializeField] private HouseMiniGameSequenceController sequenceController;

    [Header("Mini-Game UI Panels (Step Roots)")]
    [SerializeField] private GameObject timedPanel;
    [SerializeField] private GameObject sortingPanel;
    [SerializeField] private GameObject collectionPanel;
    [SerializeField] private GameObject completedPanel;

    [Header("Step 1: Timed Mini-Game UI")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private Slider timerSlider;

    [Header("Step 2: Sorting Mini-Game UI")]
    [SerializeField] private TMP_Text sortingProgressText;

    [Header("Step 3: Collection Mini-Game UI")]
    [SerializeField] private TMP_Text collectionProgressText;

    private static T GetEntity<T>(Component target, bool includeChildren = false) where T : Component
    {
        if (target == null) return null;
        GameObject entity = target.gameObject;
        if (entity == null) return null;

        if (entity.TryGetComponent(out T direct))
        {
            return direct;
        }

        return includeChildren ? entity.GetComponentInChildren<T>(true) : null;
    }

    private void Awake()
    {
        if (sequenceController == null)
        {
            sequenceController = FindAnyObjectByType<HouseMiniGameSequenceController>(FindObjectsInactive.Exclude);
        }
    }

    private void Start()
    {
        RefreshAllUI();
    }

    private void Update()
    {
        if (sequenceController == null) return;

        if (sequenceController.CurrentStep == HouseMiniGameSequenceController.MiniGameStep.TimedChallenge)
        {
            UpdateTimerUI();
        }
    }

    public void OpenPanelForCurrentStep()
    {
        if (sequenceController == null) return;

        var step = sequenceController.CurrentStep;
        if (timedPanel != null) timedPanel.SetActive(step == HouseMiniGameSequenceController.MiniGameStep.TimedChallenge);
        if (sortingPanel != null) sortingPanel.SetActive(step == HouseMiniGameSequenceController.MiniGameStep.SortingChallenge);
        if (collectionPanel != null) collectionPanel.SetActive(step == HouseMiniGameSequenceController.MiniGameStep.CollectionChallenge);
        if (completedPanel != null) completedPanel.SetActive(step == HouseMiniGameSequenceController.MiniGameStep.Completed);

        RefreshAllUI();
    }

    public void CloseAllPanels()
    {
        if (timedPanel != null) timedPanel.SetActive(false);
        if (sortingPanel != null) sortingPanel.SetActive(false);
        if (collectionPanel != null) collectionPanel.SetActive(false);
        if (completedPanel != null) completedPanel.SetActive(false);
    }

    public void RefreshAllUI()
    {
        UpdateTimerUI();
        UpdateSortingUI();
        UpdateCollectionUI();
    }

    private void UpdateTimerUI()
    {
        if (sequenceController == null) return;

        float timeLeft = Mathf.Max(0f, sequenceController.RemainingTime);

        TMP_Text activeTimerText = timerText != null ? timerText : GetEntity<TMP_Text>(timerSlider, includeChildren: true);
        if (activeTimerText != null)
        {
            activeTimerText.text = $"{timeLeft:0.0}s";
        }

        if (timerSlider != null)
        {
            float duration = Mathf.Max(0.01f, sequenceController.TimedDurationSeconds);
            timerSlider.value = Mathf.Clamp01(timeLeft / duration);
        }
    }

    private void UpdateSortingUI()
    {
        if (sequenceController == null || sortingProgressText == null) return;
        sortingProgressText.text = $"Swaps / Sorted: {sequenceController.SortedCount} / {sequenceController.RequiredSortedItems}";
    }

    private void UpdateCollectionUI()
    {
        if (sequenceController == null || collectionProgressText == null) return;
        collectionProgressText.text = $"Collected: {sequenceController.CollectedCount} / {sequenceController.RequiredCollectedItems}";
    }

    // --- Wire these directly to UI Button OnClick() events ---

    public void OnTimedWinButtonClicked()
    {
        if (sequenceController == null) return;
        sequenceController.CompleteTimedMiniGame();
        OpenPanelForCurrentStep();
    }

    public void OnSortGoodButtonClicked()
    {
        if (sequenceController == null) return;
        sequenceController.RegisterSortedItem(true);
        OpenPanelForCurrentStep();
    }

    public void OnSortBadButtonClicked()
    {
        if (sequenceController == null) return;
        sequenceController.RegisterSortedItem(false);
        UpdateSortingUI();
    }

    public void OnCollectButtonClicked()
    {
        if (sequenceController == null) return;
        sequenceController.RegisterCollectedItem();
        OpenPanelForCurrentStep();
    }
}