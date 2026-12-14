using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HouseMiniGameUI : MonoBehaviour
{
    [Header("Standalone Mini-Game References (Optional - Auto-Found)")]
    [SerializeField] private TimedMiniGame timedMiniGame;
    [SerializeField] private GridSortingMiniGame gridSortingMiniGame;
    [SerializeField] private CoinCollectionMiniGame coinCollectionMiniGame;

    [Header("Mini-Game UI Panels")]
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
    [SerializeField] private int requiredCollectedFallback = 3;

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
        ResolveMiniGameReferences();
    }

    private void Start()
    {
        CloseAllPanels();
        RefreshAllUI();
    }

    private void Update()
    {
        if (timedMiniGame != null && timedMiniGame.IsRunning)
        {
            UpdateTimerUI();
        }

        if (gridSortingMiniGame != null && gridSortingMiniGame.IsRunning)
        {
            UpdateSortingUI();
        }

        if (coinCollectionMiniGame != null && coinCollectionMiniGame.IsRunning)
        {
            UpdateCollectionUI();
        }
    }

    private void ResolveMiniGameReferences()
    {
        if (timedMiniGame == null)
        {
            timedMiniGame = FindAnyObjectByType<TimedMiniGame>(FindObjectsInactive.Include);
        }

        if (gridSortingMiniGame == null)
        {
            gridSortingMiniGame = FindAnyObjectByType<GridSortingMiniGame>(FindObjectsInactive.Include);
        }

        if (coinCollectionMiniGame == null)
        {
            coinCollectionMiniGame = FindAnyObjectByType<CoinCollectionMiniGame>(FindObjectsInactive.Include);
        }
    }

    public void OpenTimedPanel()
    {
        SetActivePanel(timedPanel);
        UpdateTimerUI();
    }

    public void OpenSortingPanel()
    {
        SetActivePanel(sortingPanel);
        UpdateSortingUI();
    }

    public void OpenCollectionPanel()
    {
        SetActivePanel(collectionPanel);
        UpdateCollectionUI();
    }

    public void OpenCompletedPanel()
    {
        SetActivePanel(completedPanel);
    }

    public void CloseAllPanels()
    {
        SetActivePanel(null);
    }

    private void SetActivePanel(GameObject activePanel)
    {
        if (timedPanel != null) timedPanel.SetActive(timedPanel == activePanel);
        if (sortingPanel != null) sortingPanel.SetActive(sortingPanel == activePanel);
        if (collectionPanel != null) collectionPanel.SetActive(collectionPanel == activePanel);
        if (completedPanel != null) completedPanel.SetActive(completedPanel == activePanel);
    }

    public void RefreshAllUI()
    {
        UpdateTimerUI();
        UpdateSortingUI();
        UpdateCollectionUI();
    }

    private void UpdateTimerUI()
    {
        if (timedMiniGame == null) return;

        float timeLeft = Mathf.Max(0f, timedMiniGame.RemainingTime);

        TMP_Text activeTimerText = timerText != null ? timerText : GetEntity<TMP_Text>(timerSlider, includeChildren: true);
        if (activeTimerText != null)
        {
            activeTimerText.text = $"{timeLeft:0.0}s";
        }

        if (timerSlider != null)
        {
            float duration = Mathf.Max(0.01f, timedMiniGame.TimedDurationSeconds);
            timerSlider.value = Mathf.Clamp01(timeLeft / duration);
        }
    }

    private void UpdateSortingUI()
    {
        if (gridSortingMiniGame == null || sortingProgressText == null) return;
        sortingProgressText.text = $"Swaps: {gridSortingMiniGame.SwapCount}";
    }

    private void UpdateCollectionUI()
    {
        if (coinCollectionMiniGame == null || collectionProgressText == null) return;
        int targetCount = Mathf.Max(1, requiredCollectedFallback);
        collectionProgressText.text = $"Collected: {coinCollectionMiniGame.CollectedCount} / {targetCount}";
    }

    // --- Optional UI Button OnClick() helpers ---

    public void OnTimedWinButtonClicked()
    {
        if (timedMiniGame == null) return;
        timedMiniGame.CompleteMiniGame();
    }

    public void OnCollectButtonClicked()
    {
        if (coinCollectionMiniGame == null) return;
        UpdateCollectionUI();
    }
}