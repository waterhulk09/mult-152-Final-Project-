using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class HouseInteractStation : MonoBehaviour
{
    public enum MiniGameType
    {
        None = 0,
        Timed = 1,
        GridSorting = 2,
        CoinCollection = 3
    }

    [Header("Station Mini-Game Assignment")]
    [SerializeField] private MiniGameType assignedMiniGame = MiniGameType.None;
    [SerializeField] private TimedMiniGame timedMiniGame;
    [SerializeField] private GridSortingMiniGame gridSortingMiniGame;
    [SerializeField] private CoinCollectionMiniGame coinCollectionMiniGame;

    [Header("Unlock & Flow Rules")]
    [SerializeField] private bool startUnlocked = true;
    [SerializeField] private bool singleUseOnceCompleted = false;
    [SerializeField] private bool autoStartAssignedMiniGameOnInteract = false;

    [Header("Player & Input")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private Key interactKey = Key.E;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = true;

    [Header("Optional Visuals")]
    [SerializeField] private GameObject activePromptIndicator;
    [SerializeField] private GameObject lockedIndicator;

    [Header("Events")]
    public UnityEvent onStationUnlocked;
    public UnityEvent onStationLocked;
    public UnityEvent onMiniGameStarted;
    public UnityEvent onLockedInteractAttempted;

    private bool playerInRange;
    private bool isUnlocked;
    private bool completedOnce;
    private bool wasUnlockedLastCheck;

    public bool IsUnlocked => isUnlocked && !completedOnce;
    public bool IsCompletedOnce => completedOnce;

    private void Awake()
    {
        isUnlocked = startUnlocked;
        ResolveMiniGameReferences();
    }

    private void OnEnable()
    {
        ResolveMiniGameReferences();
        RefreshStationState();
    }

    private void Update()
    {
        if (!playerInRange) return;
        if (Keyboard.current == null) return;

        if (Keyboard.current[interactKey].wasPressedThisFrame)
        {
            TryInteract();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!string.IsNullOrEmpty(playerTag) && !other.CompareTag(playerTag)) return;

        playerInRange = true;
        LogDebug("Player entered station trigger.");
        RefreshStationState();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!string.IsNullOrEmpty(playerTag) && !other.CompareTag(playerTag)) return;

        playerInRange = false;
        LogDebug("Player exited station trigger.");
        if (activePromptIndicator != null)
        {
            activePromptIndicator.SetActive(false);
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

    [ContextMenu("Debug/Unlock Station")]
    public void UnlockStation()
    {
        isUnlocked = true;
        RefreshStationState();
    }

    [ContextMenu("Debug/Lock Station")]
    public void LockStation()
    {
        isUnlocked = false;
        RefreshStationState();
    }

    [ContextMenu("Debug/Mark Completed")]
    public void MarkCompleted()
    {
        completedOnce = true;
        RefreshStationState();
    }

    [ContextMenu("Debug/Simulate Interact")]
    public bool TryInteract()
    {
        if (completedOnce && singleUseOnceCompleted)
        {
            LogDebug("Station already completed.");
            return false;
        }

        if (!isUnlocked)
        {
            LogDebug("Station is locked.");
            onLockedInteractAttempted?.Invoke();
            return false;
        }

        if (singleUseOnceCompleted)
        {
            completedOnce = true;
        }

        ResolveMiniGameReferences();

        if (autoStartAssignedMiniGameOnInteract)
        {
            StartAssignedMiniGame();
        }

        LogDebug($"Station interacted! Triggering {assignedMiniGame}.");
        RefreshStationState();
        onMiniGameStarted?.Invoke();
        return true;
    }

    public void StartAssignedMiniGame()
    {
        switch (assignedMiniGame)
        {
            case MiniGameType.Timed:
                timedMiniGame?.StartMiniGame();
                break;
            case MiniGameType.GridSorting:
                gridSortingMiniGame?.StartMiniGame();
                break;
            case MiniGameType.CoinCollection:
                coinCollectionMiniGame?.StartMiniGame();
                break;
        }
    }

    [ContextMenu("Debug/Reset Station")]
    public void ResetStationState()
    {
        completedOnce = false;
        isUnlocked = startUnlocked;
        wasUnlockedLastCheck = false;
        RefreshStationState();
    }

    public void RefreshStationState()
    {
        bool currentlyAvailable = isUnlocked && !(completedOnce && singleUseOnceCompleted);

        if (activePromptIndicator != null)
        {
            activePromptIndicator.SetActive(playerInRange && currentlyAvailable);
        }

        if (lockedIndicator != null)
        {
            lockedIndicator.SetActive(!currentlyAvailable);
        }

        if (currentlyAvailable && !wasUnlockedLastCheck)
        {
            onStationUnlocked?.Invoke();
        }
        else if (!currentlyAvailable && wasUnlockedLastCheck)
        {
            onStationLocked?.Invoke();
        }

        wasUnlockedLastCheck = currentlyAvailable;
    }

    private void LogDebug(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[HouseInteractStation:{gameObject.name}] {message}", this);
        }
    }
}