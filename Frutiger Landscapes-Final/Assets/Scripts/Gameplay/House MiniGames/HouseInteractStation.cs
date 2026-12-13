using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class HouseInteractStation : MonoBehaviour
{
    [Header("Station Assignment")]
    [SerializeField] private HouseMiniGameSequenceController sequenceController;
    [SerializeField] private HouseMiniGameSequenceController.MiniGameStep requiredStep =
        HouseMiniGameSequenceController.MiniGameStep.TimedChallenge;

    [Header("Player & Input")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private Key interactKey = Key.E;
    [SerializeField] private bool singleUseOnceCompleted = false;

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
    private bool completedOnce;
    private bool wasUnlockedLastCheck;

    private void Awake()
    {
        if (sequenceController == null)
        {
            sequenceController = FindAnyObjectByType<HouseMiniGameSequenceController>(FindObjectsInactive.Exclude);
        }
    }

    private void OnEnable()
    {
        RefreshStationState();
    }

    private void Update()
    {
        if (!playerInRange || completedOnce) return;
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

    [ContextMenu("Debug/Simulate Interact")]
    public bool TryInteract()
    {
        if (completedOnce && singleUseOnceCompleted)
        {
            LogDebug("Station already completed.");
            return false;
        }

        if (sequenceController == null)
        {
            sequenceController = FindAnyObjectByType<HouseMiniGameSequenceController>(FindObjectsInactive.Exclude);
        }

        if (sequenceController == null)
        {
            Debug.LogWarning("[HouseInteractStation] No HouseMiniGameSequenceController found in scene.", this);
            return false;
        }

        if (!sequenceController.IsStepUnlocked(requiredStep))
        {
            LogDebug($"Station locked. Requires {requiredStep}, current step is {sequenceController.CurrentStep}.");
            onLockedInteractAttempted?.Invoke();
            return false;
        }

        if (singleUseOnceCompleted)
        {
            completedOnce = true;
        }

        LogDebug($"Station interacted! Starting {requiredStep}.");
        RefreshStationState();
        onMiniGameStarted?.Invoke();
        return true;
    }

    [ContextMenu("Debug/Reset Station")]
    public void ResetStationState()
    {
        completedOnce = false;
        wasUnlockedLastCheck = false;
        RefreshStationState();
    }

    public void RefreshStationState()
    {
        if (sequenceController == null)
        {
            sequenceController = FindAnyObjectByType<HouseMiniGameSequenceController>(FindObjectsInactive.Exclude);
        }

        bool isUnlocked = !completedOnce &&
                          sequenceController != null &&
                          sequenceController.IsStepUnlocked(requiredStep);

        if (activePromptIndicator != null)
        {
            activePromptIndicator.SetActive(playerInRange && isUnlocked);
        }

        if (lockedIndicator != null)
        {
            lockedIndicator.SetActive(!isUnlocked);
        }

        if (isUnlocked && !wasUnlockedLastCheck)
        {
            onStationUnlocked?.Invoke();
        }
        else if (!isUnlocked && wasUnlockedLastCheck)
        {
            onStationLocked?.Invoke();
        }

        wasUnlockedLastCheck = isUnlocked;
    }

    private void LogDebug(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[HouseInteractStation:{gameObject.name}] {message}", this);
        }
    }
}