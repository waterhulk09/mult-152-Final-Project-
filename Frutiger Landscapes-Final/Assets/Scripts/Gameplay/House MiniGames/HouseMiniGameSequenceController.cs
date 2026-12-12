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
    [SerializeField] private bool autoStartOnEnable = true;
    [SerializeField] private MiniGameStep currentStep = MiniGameStep.None;

    [Header("Step 1: Timed Mini-Game")]
    [SerializeField] private float timedDurationSeconds = 30f;
    [SerializeField] private bool resetTimedOnFail = true;

    [Header("Step 2: Sorting Mini-Game")]
    [SerializeField] private int requiredSortedItems = 4;
    [SerializeField] private bool failOnWrongSort = false;

    [Header("Step 3: Collection Mini-Game")]
    [SerializeField] private int requiredCollectedItems = 3;

    [Header("Optional Step Root Objects")]
    [SerializeField] private GameObject timedStepRoot;
    [SerializeField] private GameObject sortingStepRoot;
    [SerializeField] private GameObject collectionStepRoot;

    [Header("Quest & Tutorial Save")]
    [SerializeField] private string questTitle = "";
    [SerializeField] private bool isTutorialQuest = false;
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
    public UnityEvent onBlockedBecauseTutorialCompleted;

    private float remainingTime;
    private bool timerRunning;
    private int sortedCount;
    private int collectedCount;

    public MiniGameStep CurrentStep => currentStep;
    public float RemainingTime => remainingTime;
    public int SortedCount => sortedCount;
    public int RequiredSortedItems => requiredSortedItems;
    public int CollectedCount => collectedCount;
    public int RequiredCollectedItems => requiredCollectedItems;

    private void OnEnable()
    {
        if (IsTutorialAlreadyCompleted())
        {
            currentStep = MiniGameStep.Completed;
            timerRunning = false;
            ApplyStepVisualRoots();
            RefreshAllStationsAndUI();
            return;
        }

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
            onTimedStepFailed?.Invoke();

            if (resetTimedOnFail)
            {
                BeginTimedStep();
            }
        }
    }

    public bool IsTutorialAlreadyCompleted()
    {
        if (!isTutorialQuest || string.IsNullOrWhiteSpace(questTitle))
            return false;

        PlayerSave save = GetCurrentPlayerSave();
        return save != null && save.IsTutorialCompleted(questTitle);
    }

    public bool CanStartOrRunSequence()
    {
        if (IsTutorialAlreadyCompleted())
        {
            onBlockedBecauseTutorialCompleted?.Invoke();
            return false;
        }

        return true;
    }

    public void StartSequence()
    {
        if (!CanStartOrRunSequence())
        {
            currentStep = MiniGameStep.Completed;
            timerRunning = false;
            ApplyStepVisualRoots();
            RefreshAllStationsAndUI();
            return;
        }

        sortedCount = 0;
        collectedCount = 0;
        remainingTime = timedDurationSeconds;
        timerRunning = false;

        onSequenceStarted?.Invoke();
        BeginTimedStep();
    }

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
    }

    public void BeginTimedStep()
    {
        if (!CanStartOrRunSequence()) return;

        currentStep = MiniGameStep.TimedChallenge;
        remainingTime = timedDurationSeconds;
        timerRunning = true;
        ApplyStepVisualRoots();
        RefreshAllStationsAndUI();
        onTimedStepStarted?.Invoke();
    }

    public void CompleteTimedMiniGame()
    {
        if (currentStep != MiniGameStep.TimedChallenge) return;

        timerRunning = false;
        ReportGoalProgress(timedGoalIndex, 1);
        onTimedStepCompleted?.Invoke();
        BeginSortingStep();
    }

    public void BeginSortingStep()
    {
        currentStep = MiniGameStep.SortingChallenge;
        sortedCount = 0;
        timerRunning = false;
        ApplyStepVisualRoots();
        RefreshAllStationsAndUI();
        onSortingStepStarted?.Invoke();
    }

    public void RegisterSortedItem(bool isCorrect)
    {
        if (currentStep != MiniGameStep.SortingChallenge) return;

        if (!isCorrect)
        {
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

        if (sortedCount >= Mathf.Max(1, requiredSortedItems))
        {
            onSortingStepCompleted?.Invoke();
            BeginCollectionStep();
        }
    }

    public void BeginCollectionStep()
    {
        currentStep = MiniGameStep.CollectionChallenge;
        collectedCount = 0;
        timerRunning = false;
        ApplyStepVisualRoots();
        RefreshAllStationsAndUI();
        onCollectionStepStarted?.Invoke();
    }

    public void RegisterCollectedItem()
    {
        if (currentStep != MiniGameStep.CollectionChallenge) return;

        collectedCount = Mathf.Min(collectedCount + 1, Mathf.Max(1, requiredCollectedItems));
        ReportGoalProgress(collectionGoalIndex, 1);
        RefreshAllStationsAndUI();

        if (collectedCount >= Mathf.Max(1, requiredCollectedItems))
        {
            CompleteSequence();
        }
    }

    public void CompleteSequence()
    {
        if (currentStep == MiniGameStep.Completed) return;

        currentStep = MiniGameStep.Completed;
        timerRunning = false;

        if (!string.IsNullOrWhiteSpace(questTitle) && QuestProgress.Instance != null)
        {
            QuestProgress.Instance.SetQuestCompleted(questTitle, true);
        }

        if (isTutorialQuest && !string.IsNullOrWhiteSpace(questTitle))
        {
            PlayerSave save = GetCurrentPlayerSave();
            if (save != null)
            {
                save.MarkTutorialCompleted(questTitle);
            }
        }

        ApplyStepVisualRoots();
        RefreshAllStationsAndUI();
        onCollectionStepCompleted?.Invoke();
        onSequenceCompleted?.Invoke();
    }

    public bool IsStepUnlocked(MiniGameStep step)
    {
        if (IsTutorialAlreadyCompleted()) return false;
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

    private PlayerSave GetCurrentPlayerSave()
    {
        // Replace with your manager's active PlayerSave reference if named differently
        // e.g. return GameManager.Instance != null ? GameManager.Instance.currentSave : null;
        return null;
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
}