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
        RefreshStationState();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!string.IsNullOrEmpty(playerTag) && !other.CompareTag(playerTag)) return;

        playerInRange = false;
        if (activePromptIndicator != null)
        {
            activePromptIndicator.SetActive(false);
        }
    }

    public bool TryInteract()
    {
        if (completedOnce && singleUseOnceCompleted) return false;

        if (sequenceController == null)
        {
            sequenceController = FindAnyObjectByType<HouseMiniGameSequenceController>(FindObjectsInactive.Exclude);
        }

        if (sequenceController == null)
        {
            Debug.LogWarning("[HouseInteractStation] No HouseMiniGameSequenceController found in scene.", this);
            return false;
        }

        if (sequenceController.IsTutorialAlreadyCompleted())
        {
            onLockedInteractAttempted?.Invoke();
            RefreshStationState();
            return false;
        }

        if (!sequenceController.IsStepUnlocked(requiredStep))
        {
            onLockedInteractAttempted?.Invoke();
            return false;
        }

        if (singleUseOnceCompleted)
        {
            completedOnce = true;
        }

        RefreshStationState();
        onMiniGameStarted?.Invoke();
        return true;
    }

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
                          !sequenceController.IsTutorialAlreadyCompleted() &&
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
}