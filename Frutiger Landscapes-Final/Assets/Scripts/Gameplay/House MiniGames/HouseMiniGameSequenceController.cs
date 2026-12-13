using System;
using UnityEngine;
using UnityEngine.Events;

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

    [Header("Step 2: Sorting Mini-Game")]
    [SerializeField] private int requiredSortedItems = 4;
    [SerializeField] private bool failOnWrongSort = false;

    [Header("Step 3: Collection Mini-Game")]
    [SerializeField] private int requiredCollectedItems = 3;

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

    private void Update()
    {
        if (!timerRunning || currentStep != MiniGameStep.TimedChallenge) return;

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
            }
        }
    }

    [ContextMenu("Debug/Start Sequence")]
    public void StartSequence()
    {
        sortedCount = 0;
        collectedCount = 0;
        remainingTime = timedDurationSeconds;
        timerRunning = false;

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

        foreach (HouseInteractStation station in FindObjectsByType<HouseInteractStation>(FindObjectsInactive.Include))
        {
            station.ResetStationState();
        }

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
        ApplyStepVisualRoots();
        RefreshAllStationsAndUI();
        LogDebug($"Timed step started ({timedDurationSeconds}s).");
        onTimedStepStarted?.Invoke();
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
        ApplyStepVisualRoots();
        RefreshAllStationsAndUI();
        LogDebug($"Sorting step started (0/{requiredSortedItems}).");
        onSortingStepStarted?.Invoke();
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
    }

    [ContextMenu("Debug/Begin Collection Step")]
    public void BeginCollectionStep()
    {
        currentStep = MiniGameStep.CollectionChallenge;
        collectedCount = 0;
        timerRunning = false;
        ApplyStepVisualRoots();
        RefreshAllStationsAndUI();
        LogDebug($"Collection step started (0/{requiredCollectedItems}).");
        onCollectionStepStarted?.Invoke();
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
    }

    [ContextMenu("Debug/Complete Sequence")]
    public void CompleteSequence()
    {
        if (currentStep == MiniGameStep.Completed) return;

        currentStep = MiniGameStep.Completed;
        timerRunning = false;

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