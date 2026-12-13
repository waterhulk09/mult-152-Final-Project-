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

    [Header("Step 2: 2D Book Row Sorting Mechanic")]
    [SerializeField] [Range(3, 8)] private int bookCount = 4;
    [SerializeField] private float bookSpacing = 90f;
    [SerializeField] private float selectedLiftOffset = 18f;
    [SerializeField] private KeyCode prevSlotKey = KeyCode.LeftArrow;
    [SerializeField] private KeyCode nextSlotKey = KeyCode.RightArrow;
    [SerializeField] private KeyCode placeBookKey = KeyCode.Space;
    [SerializeField] private string sortingPromptFormat = "Order 1 -> {0} | Swaps: {1} (Arrows + Space)";

    [Header("Step 2: Book Shelf UI (Optional)")]
    [SerializeField] private RectTransform shelfRowArea;
    [SerializeField] private RectTransform bookItemTemplate;
    [SerializeField] private TMP_Text sortingStatusLabel;
    [SerializeField] private List<Image> shelfSlotHighlights = new List<Image>();
    [SerializeField] private List<Color> bookColors = new List<Color>
    {
        new Color(0.85f, 0.25f, 0.25f),
        new Color(0.25f, 0.65f, 0.35f),
        new Color(0.25f, 0.45f, 0.85f),
        new Color(0.90f, 0.72f, 0.20f),
        new Color(0.68f, 0.32f, 0.85f),
        new Color(0.20f, 0.75f, 0.78f),
        new Color(0.92f, 0.48f, 0.20f),
        new Color(0.55f, 0.58f, 0.65f)
    };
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

    private readonly List<int> currentBookOrder = new List<int>();
    private readonly List<int> previousBookOrder = new List<int>();
    private readonly List<RectTransform> spawnedBookItems = new List<RectTransform>();
    private int selectedShelfSlot;
    private int heldBookIndex = -1;
    private int shuffleCounter;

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
        ClearSpawnedBooks();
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
        ClearSpawnedBooks();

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
        heldBookIndex = -1;
        previousBookOrder.Clear();
        ClearSpawnedCoin();
        ClearSpawnedBooks();

        ResetStationsIfPresent();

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
        ClearSpawnedBooks();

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
        LogDebug("Timed step started.");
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
                LogDebug("Timing hit! Fill: " + Mathf.RoundToInt(fillProgress * 100f) + "%");
            }
            else
            {
                fillProgress = Mathf.Clamp01(fillProgress - missPenalty);
                LogDebug("Timing miss! Fill: " + Mathf.RoundToInt(fillProgress * 100f) + "%");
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
            LogDebug("Ignored CompleteTimedMiniGame() because step is not TimedChallenge.");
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
        heldBookIndex = -1;
        ClearSpawnedCoin();

        SetupRandomizedBookRow();
        UpdateSortingShelfVisuals();

        ApplyStepVisualRoots();
        RefreshAllStationsAndUI();
        LogDebug("Sorting step started with order: " + string.Join(", ", currentBookOrder));
        onSortingStepStarted?.Invoke();
    }

    private void SetupRandomizedBookRow()
    {
        int count = Mathf.Clamp(bookCount, 2, 12);
        currentBookOrder.Clear();
        for (int i = 0; i < count; i++)
        {
            currentBookOrder.Add(i + 1);
        }

        ShuffleBooksFreshly();
        previousBookOrder.Clear();
        previousBookOrder.AddRange(currentBookOrder);
        RebuildBookRowVisuals();
    }

    private void ShuffleBooksFreshly()
    {
        int count = currentBookOrder.Count;
        if (count <= 1) return;

        shuffleCounter++;
       int freshSeed = unchecked((int)(DateTime.UtcNow.Ticks ^ (shuffleCounter * 7919) ^ GetEntityId().GetHashCode()));
        System.Random rng = new System.Random(freshSeed);

        for (int attempt = 0; attempt < 40; attempt++)
        {
            for (int i = count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                int temp = currentBookOrder[i];
                currentBookOrder[i] = currentBookOrder[j];
                currentBookOrder[j] = temp;
            }

            if (!IsBookRowSorted() && !MatchesPreviousOrder())
            {
                return;
            }
        }

        if (IsBookRowSorted() || MatchesPreviousOrder())
        {
            int first = 0;
            int second = (previousBookOrder.Count == count && currentBookOrder[0] == previousBookOrder[0] && currentBookOrder[1] == previousBookOrder[1])
                ? count - 1
                : 1;
            int tmp = currentBookOrder[first];
            currentBookOrder[first] = currentBookOrder[second];
            currentBookOrder[second] = tmp;
        }
    }

    private bool MatchesPreviousOrder()
    {
        if (previousBookOrder.Count != currentBookOrder.Count) return false;
        for (int i = 0; i < currentBookOrder.Count; i++)
        {
            if (currentBookOrder[i] != previousBookOrder[i])
            {
                return false;
            }
        }
        return true;
    }

    private bool IsBookRowSorted()
    {
        for (int i = 0; i < currentBookOrder.Count; i++)
        {
            if (currentBookOrder[i] != i + 1)
            {
                return false;
            }
        }
        return true;
    }

    private int CountBooksInCorrectSpot()
    {
        int inPlace = 0;
        for (int i = 0; i < currentBookOrder.Count; i++)
        {
            if (currentBookOrder[i] == i + 1)
            {
                inPlace++;
            }
        }
        return inPlace;
    }

    private void RebuildBookRowVisuals()
    {
        ClearSpawnedBooks();
        if (shelfRowArea == null || bookItemTemplate == null) return;

        int count = currentBookOrder.Count;
        float totalWidth = (count - 1) * bookSpacing;
        float startX = -totalWidth * 0.5f;

        for (int i = 0; i < count; i++)
        {
            RectTransform bookRect = Instantiate(bookItemTemplate, shelfRowArea);
            bookRect.gameObject.SetActive(true);
            bookRect.anchoredPosition = new Vector2(startX + i * bookSpacing, 0f);
            spawnedBookItems.Add(bookRect);
        }
    }

    private void ClearSpawnedBooks()
    {
        for (int i = 0; i < spawnedBookItems.Count; i++)
        {
            if (spawnedBookItems[i] != null)
            {
                Destroy(spawnedBookItems[i].gameObject);
            }
        }
        spawnedBookItems.Clear();
    }

    private void UpdateSortingShelfMechanic()
    {
        int slots = Mathf.Max(2, currentBookOrder.Count);
        selectedShelfSlot = Mathf.Clamp(selectedShelfSlot, 0, slots - 1);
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
            if (heldBookIndex < 0)
            {
                heldBookIndex = selectedShelfSlot;
                LogDebug("Picked up book #" + currentBookOrder[heldBookIndex] + " at slot " + (heldBookIndex + 1));
                UpdateSortingShelfVisuals();
            }
            else if (heldBookIndex == selectedShelfSlot)
            {
                heldBookIndex = -1;
                LogDebug("Put book back down.");
                UpdateSortingShelfVisuals();
            }
            else
            {
                int first = heldBookIndex;
                int second = selectedShelfSlot;
                int temp = currentBookOrder[first];
                currentBookOrder[first] = currentBookOrder[second];
                currentBookOrder[second] = temp;
                heldBookIndex = -1;

                sortedCount++;
                LogDebug("Swapped slots " + (first + 1) + " and " + (second + 1) + ". Order: " + string.Join(", ", currentBookOrder));

                if (IsBookRowSorted())
                {
                    UpdateSortingShelfVisuals();
                    RegisterSortedItem(true);
                }
                else if (failOnWrongSort && CountBooksInCorrectSpot() == 0)
                {
                    RegisterSortedItem(false);
                }
                else
                {
                    UpdateSortingShelfVisuals();
                }
            }
        }
    }

    private void UpdateSortingShelfVisuals()
    {
        int totalBooks = currentBookOrder.Count;
        int inPlace = CountBooksInCorrectSpot();

        if (sortingStatusLabel != null)
        {
            string heldText = heldBookIndex >= 0 ? " | Holding #" + currentBookOrder[heldBookIndex] : "";
            sortingStatusLabel.text = string.Format(sortingPromptFormat, totalBooks, sortedCount) + " (" + inPlace + "/" + totalBooks + " in spot" + heldText + ")";
        }

        float totalWidth = totalBooks > 1 ? (totalBooks - 1) * bookSpacing : 0f;
        float startX = -totalWidth * 0.5f;

        for (int i = 0; i < spawnedBookItems.Count && i < totalBooks; i++)
        {
            RectTransform bookRect = spawnedBookItems[i];
            if (bookRect == null) continue;

            bool isSelected = i == selectedShelfSlot;
            bool isHeld = i == heldBookIndex;
            float lift = isHeld ? selectedLiftOffset * 1.4f : (isSelected ? selectedLiftOffset : 0f);
            bookRect.anchoredPosition = new Vector2(startX + i * bookSpacing, lift);

            int bookNumber = currentBookOrder[i];
            Image bookImg = GetEntity<Image>(bookRect);
            if (bookImg != null && bookColors.Count > 0)
            {
                Color baseCol = bookColors[(bookNumber - 1) % bookColors.Count];
                bookImg.color = isHeld ? Color.Lerp(baseCol, Color.white, 0.35f) : baseCol;
            }

            TMP_Text label = GetEntity<TMP_Text>(bookRect, includeChildren: true);
            if (label != null)
            {
                label.text = bookNumber.ToString();
            }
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
            LogDebug("Ignored RegisterSortedItem() because step is not SortingChallenge.");
            return;
        }

        if (!isCorrect)
        {
            LogDebug("Wrong sort registered.");
            if (failOnWrongSort)
            {
                sortedCount = 0;
                heldBookIndex = -1;
                SetupRandomizedBookRow();
                RefreshAllStationsAndUI();
            }
            UpdateSortingShelfVisuals();
            return;
        }

        ReportGoalProgress(sortingGoalIndex, 1);
        RefreshAllStationsAndUI();
        LogDebug("Book row sorted! Advancing to collection step.");
        onSortingStepCompleted?.Invoke();
        BeginCollectionStep();
    }

    [ContextMenu("Debug/Begin Collection Step")]
    public void BeginCollectionStep()
    {
        currentStep = MiniGameStep.CollectionChallenge;
        collectedCount = 0;
        timerRunning = false;
        collectorAnchoredPos = Vector2.zero;
        ClearSpawnedBooks();

        if (collectorMarker != null)
        {
            collectorMarker.anchoredPosition = collectorAnchoredPos;
        }

        SpawnNextCoinInArea();
        UpdateCollectionVisuals();

        ApplyStepVisualRoots();
        RefreshAllStationsAndUI();
        LogDebug("Collection step started.");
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
            collectionStatusLabel.text = "Coins: " + collectedCount + "/" + Mathf.Max(1, requiredCollectedItems) + " (WASD / Arrows)";
        }
    }

    [ContextMenu("Debug/Register Collected Item")]
    public void RegisterCollectedItem()
    {
        if (currentStep != MiniGameStep.CollectionChallenge)
        {
            LogDebug("Ignored RegisterCollectedItem() because step is not CollectionChallenge.");
            return;
        }

        collectedCount = Mathf.Min(collectedCount + 1, Mathf.Max(1, requiredCollectedItems));
        ReportGoalProgress(collectionGoalIndex, 1);
        RefreshAllStationsAndUI();
        LogDebug("Collected item registered (" + collectedCount + "/" + requiredCollectedItems + ").");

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
        ClearSpawnedBooks();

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

    private void ResetStationsIfPresent()
    {
        foreach (HouseInteractStation station in FindObjectsByType<HouseInteractStation>(FindObjectsInactive.Include))
        {
            station.ResetStationState();
        }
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
            Debug.Log("[HouseMiniGameSequence] " + message, this);
        }
    }
}