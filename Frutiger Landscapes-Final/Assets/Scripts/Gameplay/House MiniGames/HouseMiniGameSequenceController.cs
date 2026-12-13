using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class HouseMiniGameSequenceController : MonoBehaviour
{
    public enum MiniGameStep
    {
        None = 0,
        TimedChallenge = 1,
        SortingChallenge = 2,
        CollectionChallenge = 3,
        Completed = 4
    }

    [Header("Sequence Flow")]
    [SerializeField] private bool autoStartOnEnable = false;
    [SerializeField] private MiniGameStep currentStep = MiniGameStep.None;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = true;

    [Header("Step 1: Timed Mini-Game")]
    [SerializeField] private float timedDurationSeconds = 30f;
    [SerializeField] private bool resetTimedOnFail = true;

    [Header("Step 1: Timing Bar Test Mechanic")]
    [SerializeField] private float markerSpeed = 1.2f;
    [SerializeField] [Range(0.05f, 0.95f)] private float targetCenter = 0.7f;
    [SerializeField] [Range(0.02f, 0.25f)] private float targetHalfWidth = 0.08f;
    [SerializeField] [Range(0.05f, 1f)] private float fillPerHit = 0.25f;
    [SerializeField] [Range(0f, 0.5f)] private float missPenalty = 0.1f;
    [SerializeField] private KeyCode timingActionKey = KeyCode.A;
    [SerializeField] private string timingPromptText = "Press A";
    [SerializeField] private string progressLabelFormat = "Progress: {0:P0}";

    [Header("Step 1: Timing Bar UI (Optional)")]
    [SerializeField] private RectTransform barTrack;
    [SerializeField] private RectTransform yellowMarker;
    [SerializeField] private RectTransform redTargetZone;
    [SerializeField] private Image greenFillImage;
    [SerializeField] private TMP_Text promptLabel;
    [SerializeField] private TMP_Text progressLabel;

    [Header("Step 2: Sorting Mini-Game")]
    [SerializeField] private int requiredSortedItems = 4;
    [SerializeField] private bool failOnWrongSort = false;

    [Header("Step 2: Book Shelf Test Mechanic")]
    [SerializeField] [Min(2)] private int shelfSlotCount = 3;
    [SerializeField] private KeyCode prevSlotKey = KeyCode.LeftArrow;
    [SerializeField] private KeyCode nextSlotKey = KeyCode.RightArrow;
    [SerializeField] private KeyCode placeBookKey = KeyCode.Space;
    [SerializeField] private string sortingPromptFormat = "Book {0} -> Slot {1} (Arrows + Space)";

    [Header("Step 2: Book Shelf UI (Optional)")]
    [SerializeField] private TMP_Text sortingStatusLabel;
    [SerializeField] private List<Image> shelfSlotHighlights = new List<Image>();
    [SerializeField] private Color selectedSlotColor = Color.yellow;
    [SerializeField] private Color unselectedSlotColor = Color.white;

    [Header("Step 3: Collection Mini-Game")]
    [SerializeField] private int requiredCollectedItems = 3;

    [Header("Step 3: 2D Coin Collector Test Mechanic")]
    [SerializeField] private float collectorSpeed = 350f;
    [SerializeField] private float pickupRadius = 45f;
    [SerializeField] private float spawnPadding = 32f;

    [Header("Step 3: 2D Coin Collector UI (Optional)")]
    [SerializeField] private RectTransform collectionArea;
    [SerializeField] private RectTransform collectorMarker;
    [SerializeField] private RectTransform coinTemplate;
    [SerializeField] private TMP_Text collectionStatusLabel;

    [Header("Optional Step Root Objects (Leave None If Unused)")]
    [SerializeField] private GameObject timedStepRoot;
    [SerializeField] private GameObject sortingStepRoot;
    [SerializeField] private GameObject collectionStepRoot;

    [Header("Quest Integration (Optional)")]
    [SerializeField] private string questTitle = "";
    [SerializeField] private int timedGoalIndex = 0;
    [SerializeField] private int sortingGoalIndex = 1;
    [SerializeField] private int collectionGoalIndex = 2;

    [Header("Events")]
    public UnityEvent onSequenceStarted;
    public UnityEvent onTimedStepStarted;
    public UnityEvent onTimedStepCompleted;
    public UnityEvent onTimedStepFailed;
    public UnityEvent onSortingStepStarted;
    public UnityEvent onSortingStepCompleted;
    public UnityEvent onCollectionStepStarted;
    public UnityEvent onCollectionStepCompleted;
    public UnityEvent onSequenceCompleted;

    private float remainingTime;
    private bool timerRunning;
    private int sortedCount;
    private int collectedCount;

    private float markerNormalized;
    private int markerDirection = 1;
    private float fillProgress;

    private int selectedShelfSlot;
    private int targetShelfSlot;

    private RectTransform activeCoinInstance;
    private Vector2 collectorAnchoredPos;
    private Vector2 coinAnchoredPos;

    public MiniGameStep CurrentStep => currentStep;
    public float RemainingTime => remainingTime;
    public float TimedDurationSeconds => timedDurationSeconds;
    public bool IsTimerRunning => timerRunning;
    public int SortedCount => sortedCount;
    public int RequiredSortedItems => requiredSortedItems;
    public int CollectedCount => collectedCount;
    public int RequiredCollectedItems => requiredCollectedItems;

    private void OnEnable()
    {
        if (autoStartOnEnable && currentStep == MiniGameStep.None)
        {
            StartSequence();
        }
        else
        {
            ApplyStepVisualRoots();
        }
    }

    private void OnDisable()
    {
        ClearSpawnedCoin();
    }

    private void Update()
    {
        if (currentStep == MiniGameStep.TimedChallenge)
        {
            if (timerRunning)
            {
                remainingTime -= Time.deltaTime;
                if (remainingTime <= 0f)
                {
                    remainingTime = 0f;
                    timerRunning = false;
                    LogDebug("Timed step failed (time ran out).");
                    onTimedStepFailed?.Invoke();

                    if (resetTimedOnFail)
                    {
                        BeginTimedStep();
                        return;
                    }
                }
            }

            UpdateTimingBarMechanic();
        }
        else if (currentStep == MiniGameStep.SortingChallenge)
        {
            UpdateSortingShelfMechanic();
        }
        else if (currentStep == MiniGameStep.CollectionChallenge)
        {
            UpdateCoinCollectionMechanic();
        }
    }

    [ContextMenu("Debug/Start Sequence")]
    public void StartSequence()
    {
        sortedCount = 0;
        collectedCount = 0;
        remainingTime = timedDurationSeconds;
        timerRunning = false;
        ClearSpawnedCoin();

        LogDebug("Sequence started.");
        onSequenceStarted?.Invoke();
        BeginTimedStep();
    }

    [ContextMenu("Debug/Reset Sequence")]
    public void ResetSequenceForNewGame()
    {
        currentStep = MiniGameStep.None;
        remainingTime = timedDurationSeconds;
        timerRunning = false;
        sortedCount = 0;
        collectedCount = 0;
        fillProgress = 0f;
        markerNormalized = 0f;
        markerDirection = 1;
        selectedShelfSlot = 0;
        ClearSpawnedCoin();

        foreach (HouseInteractStation station in FindObjectsByType<HouseInteractStation>(FindObjectsInactive.Include))
        {
            station.ResetStationState();
        }

        UpdateTimingBarVisuals();
        UpdateSortingShelfVisuals();
        ApplyStepVisualRoots();
        RefreshAllStationsAndUI();
        LogDebug("Sequence reset to None.");
    }

    [ContextMenu("Debug/Begin Timed Step")]
    public void BeginTimedStep()
    {
        currentStep = MiniGameStep.TimedChallenge;
        remainingTime = timedDurationSeconds;
        timerRunning = true;
        ClearSpawnedCoin();

        fillProgress = 0f;
        markerNormalized = 0f;
        markerDirection = 1;
        if (promptLabel != null)
        {
            promptLabel.text = timingPromptText;
        }

        PositionTargetZone();
        UpdateTimingBarVisuals();

        ApplyStepVisualRoots();
        RefreshAllStationsAndUI();
        LogDebug($"Timed step started ({timedDurationSeconds}s).");
        onTimedStepStarted?.Invoke();
    }

    private void UpdateTimingBarMechanic()
    {
        markerNormalized += markerDirection * markerSpeed * Time.deltaTime;
        if (markerNormalized >= 1f)
        {
            markerNormalized = 1f;
            markerDirection = -1;
        }
        else if (markerNormalized <= 0f)
        {
            markerNormalized = 0f;
            markerDirection = 1;
        }

        if (Input.GetKeyDown(timingActionKey))
        {
            bool hitTarget = Mathf.Abs(markerNormalized - targetCenter) <= targetHalfWidth;
            if (hitTarget)
            {
                fillProgress = Mathf.Clamp01(fillProgress + fillPerHit);
                LogDebug($"Timing hit! Fill: {fillProgress:P0}");
            }
            else
            {
                fillProgress = Mathf.Clamp01(fillProgress - missPenalty);
                LogDebug($"Timing miss! Fill: {fillProgress:P0}");
            }

            if (fillProgress >= 1f)
            {
                UpdateTimingBarVisuals();
                CompleteTimedMiniGame();
                return;
            }
        }

        UpdateTimingBarVisuals();
    }

    private void PositionTargetZone()
    {
        if (barTrack == null || redTargetZone == null) return;

        float width = barTrack.rect.width;
        float x = (targetCenter - 0.5f) * width;
        redTargetZone.anchoredPosition = new Vector2(x, redTargetZone.anchoredPosition.y);
        SizeDeltaX(redTargetZone, targetHalfWidth * 2f * width);
    }

    private void UpdateTimingBarVisuals()
    {
        if (greenFillImage != null)
        {
            greenFillImage.fillAmount = fillProgress;
        }

        if (progressLabel != null)
        {
            progressLabel.text = string.Format(progressLabelFormat, fillProgress);
        }

        if (barTrack != null && yellowMarker != null)
        {
            float x = (markerNormalized - 0.5f) * barTrack.rect.width;
            yellowMarker.anchoredPosition = new Vector2(x, yellowMarker.anchoredPosition.y);
        }
    }

    private static void SizeDeltaX(RectTransform target, float width)
    {
        Vector2 size = target.sizeDelta;
        size.x = Mathf.Max(4f, width);
        target.sizeDelta = size;
    }

    [ContextMenu("Debug/Complete Timed Mini-Game")]
    public void CompleteTimedMiniGame()
    {
        if (currentStep != MiniGameStep.TimedChallenge)
        {
            LogDebug($"Ignored CompleteTimedMiniGame() because currentStep is {currentStep}.");
            return;
        }

        timerRunning = false;
        ReportGoalProgress(timedGoalIndex, 1);
        LogDebug("Timed step completed.");
        onTimedStepCompleted?.Invoke();
        BeginSortingStep();
    }

    [ContextMenu("Debug/Begin Sorting Step")]
    public void BeginSortingStep()
    {
        currentStep = MiniGameStep.SortingChallenge;
        sortedCount = 0;
        timerRunning = false;
        selectedShelfSlot = 0;
        ClearSpawnedCoin();
        PickNextTargetShelfSlot();
        UpdateSortingShelfVisuals();

        ApplyStepVisualRoots();
        RefreshAllStationsAndUI();
        LogDebug($"Sorting step started (0/{requiredSortedItems}).");
        onSortingStepStarted?.Invoke();
    }

    private void UpdateSortingShelfMechanic()
    {
        int slots = Mathf.Max(2, shelfSlotCount);
        bool slotChanged = false;

        if (Input.GetKeyDown(prevSlotKey))
        {
            selectedShelfSlot = (selectedShelfSlot - 1 + slots) % slots;
            slotChanged = true;
        }
        else if (Input.GetKeyDown(nextSlotKey))
        {
            selectedShelfSlot = (selectedShelfSlot + 1) % slots;
            slotChanged = true;
        }

        if (slotChanged)
        {
            UpdateSortingShelfVisuals();
        }

        if (Input.GetKeyDown(placeBookKey))
        {
            bool isCorrect = selectedShelfSlot == targetShelfSlot;
            RegisterSortedItem(isCorrect);
            if (currentStep == MiniGameStep.SortingChallenge)
            {
                PickNextTargetShelfSlot();
                UpdateSortingShelfVisuals();
            }
        }
    }

    private void PickNextTargetShelfSlot()
    {
        int slots = Mathf.Max(2, shelfSlotCount);
        targetShelfSlot = UnityEngine.Random.Range(0, slots);
    }

    private void UpdateSortingShelfVisuals()
    {
        if (sortingStatusLabel != null)
        {
            sortingStatusLabel.text = string.Format(
                sortingPromptFormat,
                sortedCount + 1,
                targetShelfSlot + 1
            ) + $" [{sortedCount}/{Mathf.Max(1, requiredSortedItems)}]";
        }

        for (int i = 0; i < shelfSlotHighlights.Count; i++)
        {
            Image slotImage = shelfSlotHighlights[i];
            if (slotImage == null) continue;
            slotImage.color = (i == selectedShelfSlot) ? selectedSlotColor : unselectedSlotColor;
        }
    }

    [ContextMenu("Debug/Register Correct Sorted Item")]
    public void DebugRegisterCorrectSortedItem()
    {
        RegisterSortedItem(true);
    }

    public void RegisterSortedItem(bool isCorrect)
    {
        if (currentStep != MiniGameStep.SortingChallenge)
        {
            LogDebug($"Ignored RegisterSortedItem() because currentStep is {currentStep}.");
            return;
        }

        if (!isCorrect)
        {
            LogDebug("Wrong sort registered.");
            if (failOnWrongSort)
            {
                sortedCount = 0;
                RefreshAllStationsAndUI();
            }
            UpdateSortingShelfVisuals();
            return;
        }

        sortedCount = Mathf.Min(sortedCount + 1, Mathf.Max(1, requiredSortedItems));
        ReportGoalProgress(sortingGoalIndex, 1);
        RefreshAllStationsAndUI();
        LogDebug($"Sorted item registered ({sortedCount}/{requiredSortedItems}).");

        if (sortedCount >= Mathf.Max(1, requiredSortedItems))
        {
            LogDebug("Sorting step completed.");
            onSortingStepCompleted?.Invoke();
            BeginCollectionStep();
        }
        else
        {
            UpdateSortingShelfVisuals();
        }
    }

    [ContextMenu("Debug/Begin Collection Step")]
    public void BeginCollectionStep()
    {
        currentStep = MiniGameStep.CollectionChallenge;
        collectedCount = 0;
        timerRunning = false;
        collectorAnchoredPos = Vector2.zero;

        if (collectorMarker != null)
        {
            collectorMarker.anchoredPosition = collectorAnchoredPos;
        }

        SpawnNextCoinInArea();
        UpdateCollectionVisuals();

        ApplyStepVisualRoots();
        RefreshAllStationsAndUI();
        LogDebug($"Collection step started (0/{requiredCollectedItems}).");
        onCollectionStepStarted?.Invoke();
    }

    private void UpdateCoinCollectionMechanic()
    {
        float moveX = 0f;
        float moveY = 0f;

        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) moveX -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) moveX += 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) moveY += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) moveY -= 1f;

        Vector2 moveDir = new Vector2(moveX, moveY);
        if (moveDir.sqrMagnitude > 1f)
        {
            moveDir.Normalize();
        }

        collectorAnchoredPos += moveDir * collectorSpeed * Time.deltaTime;

        if (collectionArea != null)
        {
            float halfW = Mathf.Max(10f, collectionArea.rect.width * 0.5f - spawnPadding);
            float halfH = Mathf.Max(10f, collectionArea.rect.height * 0.5f - spawnPadding);
            collectorAnchoredPos.x = Mathf.Clamp(collectorAnchoredPos.x, -halfW, halfW);
            collectorAnchoredPos.y = Mathf.Clamp(collectorAnchoredPos.y, -halfH, halfH);
        }

        if (collectorMarker != null)
        {
            collectorMarker.anchoredPosition = collectorAnchoredPos;
        }

        if (activeCoinInstance != null && Vector2.Distance(collectorAnchoredPos, coinAnchoredPos) <= pickupRadius)
        {
            RegisterCollectedItem();
            if (currentStep == MiniGameStep.CollectionChallenge)
            {
                SpawnNextCoinInArea();
                UpdateCollectionVisuals();
            }
        }
    }

    private void SpawnNextCoinInArea()
    {
        ClearSpawnedCoin();

        if (collectionArea == null || coinTemplate == null)
        {
            coinAnchoredPos = Vector2.zero;
            return;
        }

        float halfW = Mathf.Max(10f, collectionArea.rect.width * 0.5f - spawnPadding);
        float halfH = Mathf.Max(10f, collectionArea.rect.height * 0.5f - spawnPadding);

        coinAnchoredPos = new Vector2(
            UnityEngine.Random.Range(-halfW, halfW),
            UnityEngine.Random.Range(-halfH, halfH)
        );

        activeCoinInstance = Instantiate(coinTemplate, collectionArea);
        activeCoinInstance.gameObject.SetActive(true);
        activeCoinInstance.anchoredPosition = coinAnchoredPos;
    }

    private void ClearSpawnedCoin()
    {
        if (activeCoinInstance != null)
        {
            Destroy(activeCoinInstance.gameObject);
            activeCoinInstance = null;
        }
    }

    private void UpdateCollectionVisuals()
    {
        if (collectionStatusLabel != null)
        {
            collectionStatusLabel.text = $"Coins: {collectedCount}/{Mathf.Max(1, requiredCollectedItems)} (WASD / Arrows)";
        }
    }

    [ContextMenu("Debug/Register Collected Item")]
    public void RegisterCollectedItem()
    {
        if (currentStep != MiniGameStep.CollectionChallenge)
        {
            LogDebug($"Ignored RegisterCollectedItem() because currentStep is {currentStep}.");
            return;
        }

        collectedCount = Mathf.Min(collectedCount + 1, Mathf.Max(1, requiredCollectedItems));
        ReportGoalProgress(collectionGoalIndex, 1);
        RefreshAllStationsAndUI();
        LogDebug($"Collected item registered ({collectedCount}/{requiredCollectedItems}).");

        if (collectedCount >= Mathf.Max(1, requiredCollectedItems))
        {
            CompleteSequence();
        }
        else
        {
            UpdateCollectionVisuals();
        }
    }

    [ContextMenu("Debug/Complete Sequence")]
    public void CompleteSequence()
    {
        if (currentStep == MiniGameStep.Completed) return;

        currentStep = MiniGameStep.Completed;
        timerRunning = false;
        ClearSpawnedCoin();

        if (!string.IsNullOrWhiteSpace(questTitle) && QuestProgress.Instance != null)
        {
            QuestProgress.Instance.SetQuestCompleted(questTitle, true);
        }

        ApplyStepVisualRoots();
        RefreshAllStationsAndUI();
        LogDebug("All mini-games completed!");
        onCollectionStepCompleted?.Invoke();
        onSequenceCompleted?.Invoke();
    }

    public bool IsStepUnlocked(MiniGameStep step)
    {
        return currentStep == step;
    }

    private void ReportGoalProgress(int goalIndex, int amount)
    {
        if (string.IsNullOrWhiteSpace(questTitle) || goalIndex < 0) return;

        QuestProgress progress = QuestProgress.Instance ?? FindAnyObjectByType<QuestProgress>(FindObjectsInactive.Exclude);
        if (progress != null)
        {
            progress.AddProgress(questTitle, goalIndex, amount);
        }
    }

    private void ApplyStepVisualRoots()
    {
        if (timedStepRoot != null)
            timedStepRoot.SetActive(currentStep == MiniGameStep.TimedChallenge);

        if (sortingStepRoot != null)
            sortingStepRoot.SetActive(currentStep == MiniGameStep.SortingChallenge);

        if (collectionStepRoot != null)
            collectionStepRoot.SetActive(currentStep == MiniGameStep.CollectionChallenge);
    }

    private void RefreshAllStationsAndUI()
    {
        foreach (HouseInteractStation station in FindObjectsByType<HouseInteractStation>(FindObjectsInactive.Exclude))
        {
            station.RefreshStationState();
        }

        QuestProgress progress = QuestProgress.Instance ?? FindAnyObjectByType<QuestProgress>(FindObjectsInactive.Exclude);
        if (progress != null)
        {
            progress.onProgressChanged?.Invoke();
        }

        foreach (QuestProgressUI ui in FindObjectsByType<QuestProgressUI>(FindObjectsInactive.Exclude))
        {
            ui.RefreshUI();
        }
    }

    private void LogDebug(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[HouseMiniGameSequence] {message}", this);
        }
    }
}