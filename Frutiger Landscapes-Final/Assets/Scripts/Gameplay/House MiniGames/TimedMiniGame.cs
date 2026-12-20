using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TimedMiniGame : MonoBehaviour
{
    [Header("Flow")]
    [SerializeField] private bool autoStartOnEnable = false;
    [SerializeField] private bool exitOnWin = true;
    [SerializeField] private GameObject miniGameRoot;

    [Header("Player Movement & Input Lock")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerJump playerJump;
    [SerializeField] private string playerTag = "Player";
    [Tooltip("Optional PlayerInput component. If assigned, switches action maps while playing.")]
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private string gameplayActionMap = "Gameplay";
    [SerializeField] private string miniGameActionMap = "MiniGames";
    [Tooltip("Movement/jump/look scripts to temporarily disable while playing (e.g., FirstPersonController, CharacterController).")]
    [SerializeField] private Behaviour[] componentsToDisableWhilePlaying;
    [SerializeField] private bool zeroRigidbodyVelocityOnLock = true;
    [SerializeField] private Rigidbody playerRigidbody;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 1f;
    [SerializeField] [Range(0f, 0.25f)] private float pitchRandomness = 0.06f;
    [SerializeField] private AudioClip startSound;
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip missSound;
    [SerializeField] private AudioClip completeSound;
    [SerializeField] private AudioClip failSound;
    [SerializeField] private AudioClip exitSound;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = true;

    [Header("Timed Mini-Game")]
    [SerializeField] private float timedDurationSeconds = 30f;
    [SerializeField] private bool resetTimedOnFail = true;

    [Header("Timing Bar Mechanic")]
    [SerializeField] private float markerSpeed = 1.2f;
    [SerializeField] [Range(0.05f, 0.95f)] private float targetCenter = 0.7f;
    [SerializeField] [Range(0.02f, 0.25f)] private float targetHalfWidth = 0.08f;
    [SerializeField] [Range(0.05f, 1f)] private float fillPerHit = 0.25f;
    [SerializeField] [Range(0f, 0.5f)] private float missPenalty = 0.1f;
    [Tooltip("Assign MiniGames/PromptPress here.")]
    [SerializeField] private InputActionReference timingAction;
    [SerializeField] private string timingPromptText = "Press C / Q";
    [SerializeField] private string progressLabelFormat = "Progress: {0:P0}";

    [Header("Randomize On Each Press")]
    [SerializeField] private bool randomizeOnKeyPress = true;
    [SerializeField] [Range(0.05f, 0.95f)] private float randomMinCenter = 0.15f;
    [SerializeField] [Range(0.05f, 0.95f)] private float randomMaxCenter = 0.85f;
    [SerializeField] private bool randomizeOnMissToo = true;

    [Header("Timing Bar UI (Optional)")]
    [SerializeField] private RectTransform barTrack;
    [SerializeField] private RectTransform yellowMarker;
    [SerializeField] private RectTransform redTargetZone;
    [SerializeField] private Image greenFillImage;
    [SerializeField] private TMP_Text promptLabel;
    [SerializeField] private TMP_Text progressLabel;

    [Header("Quest Integration (Optional)")]
    [SerializeField] private string questTitle = "";
    [SerializeField] private int goalIndex = 0;

    [Header("Events")]
    public UnityEvent onMiniGameStarted;
    public UnityEvent onMiniGameCompleted;
    public UnityEvent onMiniGameFailed;
    public UnityEvent onMiniGameExited;

    private bool isRunning;
    private bool inputLocked;
    private float remainingTime;
    private float markerNormalized;
    private int markerDirection = 1;
    private float fillProgress;
    private bool wasMovementEnabled;
    private bool wasJumpEnabled;
    private bool[] previousComponentStates;
    private string previousActionMap;

    public bool IsRunning => isRunning;
    public float RemainingTime => remainingTime;
    public float TimedDurationSeconds => timedDurationSeconds;

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    private void OnEnable()
    {
        timingAction?.action?.Enable();

        if (autoStartOnEnable)
        {
            StartMiniGame();
        }
        else
        {
            SetRootActive(false);
        }
    }

    private void OnDisable()
    {
        SetPlayerInputLocked(false);
        timingAction?.action?.Disable();
    }

    private void Update()
    {
        if (!isRunning) return;

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            isRunning = false;
            PlaySound(failSound);
            LogDebug("Timed mini-game failed (time ran out).");
            onMiniGameFailed?.Invoke();

            if (resetTimedOnFail)
            {
                StartMiniGame();
                return;
            }

            SetPlayerInputLocked(false);
        }

        UpdateTimingBarMechanic();
    }

    [ContextMenu("Debug/Start Mini-Game")]
    public void StartMiniGame()
    {
        isRunning = true;
        remainingTime = timedDurationSeconds;
        fillProgress = 0f;
        markerNormalized = 0f;
        markerDirection = 1;

        SetPlayerInputLocked(true);

        if (promptLabel != null)
        {
            promptLabel.text = timingPromptText;
        }

        SetRootActive(true);
        PositionTargetZone();
        UpdateTimingBarVisuals();
        RefreshStationsAndUI();

        PlaySound(startSound);
        LogDebug("Timed mini-game started.");
        onMiniGameStarted?.Invoke();
    }

    [ContextMenu("Debug/Exit Mini-Game")]
    public void ExitMiniGame()
    {
        isRunning = false;
        SetPlayerInputLocked(false);
        SetRootActive(false);
        RefreshStationsAndUI();
        PlaySound(exitSound);
        LogDebug("Exited timed mini-game.");
        onMiniGameExited?.Invoke();
    }

    [ContextMenu("Debug/Reset Mini-Game")]
    public void ResetMiniGame()
    {
        isRunning = false;
        remainingTime = timedDurationSeconds;
        fillProgress = 0f;
        markerNormalized = 0f;
        markerDirection = 1;
        SetPlayerInputLocked(false);
        UpdateTimingBarVisuals();
        SetRootActive(false);
        RefreshStationsAndUI();
    }

    private bool WasTimingActionPressedThisFrame()
    {
        return timingAction != null && timingAction.action != null && timingAction.action.WasPressedThisFrame();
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

        if (WasTimingActionPressedThisFrame())
        {
            bool hitTarget = Mathf.Abs(markerNormalized - targetCenter) <= targetHalfWidth;
            if (hitTarget)
            {
                fillProgress = Mathf.Clamp01(fillProgress + fillPerHit);
                PlaySound(hitSound);
                LogDebug("Timing hit! Fill: " + Mathf.RoundToInt(fillProgress * 100f) + "%");
            }
            else
            {
                fillProgress = Mathf.Clamp01(fillProgress - missPenalty);
                PlaySound(missSound);
                LogDebug("Timing miss! Fill: " + Mathf.RoundToInt(fillProgress * 100f) + "%");
            }

            if (fillProgress >= 1f)
            {
                UpdateTimingBarVisuals();
                CompleteMiniGame();
                return;
            }

            if (randomizeOnKeyPress && (hitTarget || randomizeOnMissToo))
            {
                RandomizeTargetZone();
            }
        }

        UpdateTimingBarVisuals();
    }

    private void ResolvePlayerReferences()
    {
        if (string.IsNullOrWhiteSpace(playerTag)) return;
        if (playerMovement != null && playerJump != null && playerInput != null && playerRigidbody != null) return;

        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj == null) return;

        if (playerMovement == null) playerMovement = playerObj.GetComponentInChildren<PlayerMovement>(true);
        if (playerJump == null) playerJump = playerObj.GetComponentInChildren<PlayerJump>(true);
        if (playerInput == null) playerInput = playerObj.GetComponentInChildren<PlayerInput>(true);
        if (playerRigidbody == null) playerRigidbody = playerObj.GetComponentInChildren<Rigidbody>(true);
    }

    private void SetPlayerInputLocked(bool locked)
    {
        if (locked)
        {
            ResolvePlayerReferences();
        }

        if (locked == inputLocked) return;
        inputLocked = locked;

        if (locked)
        {
            if (playerMovement != null)
            {
                wasMovementEnabled = playerMovement.enabled;
                playerMovement.enabled = false;

                if (zeroRigidbodyVelocityOnLock && playerMovement.TryGetComponent(out Rigidbody rb) && !rb.isKinematic)
                {
                    rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                }

                if (playerMovement.TryGetComponent(out Animator anim))
                {
                    anim.SetFloat("Speed", 0f);
                }

                LogDebug("Disabled PlayerMovement.");
            }

            if (playerJump != null)
            {
                wasJumpEnabled = playerJump.enabled;
                playerJump.enabled = false;
                LogDebug("Disabled PlayerJump.");
            }

            if (componentsToDisableWhilePlaying != null && componentsToDisableWhilePlaying.Length > 0)
            {
                previousComponentStates = new bool[componentsToDisableWhilePlaying.Length];
                for (int i = 0; i < componentsToDisableWhilePlaying.Length; i++)
                {
                    Behaviour comp = componentsToDisableWhilePlaying[i];
                    if (comp != null)
                    {
                        previousComponentStates[i] = comp.enabled;
                        comp.enabled = false;
                    }
                }
            }

            if (playerInput != null)
            {
                previousActionMap = playerInput.currentActionMap != null
                    ? playerInput.currentActionMap.name
                    : gameplayActionMap;

                if (!string.IsNullOrWhiteSpace(miniGameActionMap))
                {
                    playerInput.SwitchCurrentActionMap(miniGameActionMap);
                }

                if (playerInput.actions != null && !string.IsNullOrWhiteSpace(gameplayActionMap))
                {
                    var gameplayMap = playerInput.actions.FindActionMap(gameplayActionMap, false);
                    gameplayMap?.Disable();
                }
            }

            if (zeroRigidbodyVelocityOnLock && playerRigidbody != null && !playerRigidbody.isKinematic)
            {
                playerRigidbody.linearVelocity = Vector3.zero;
                playerRigidbody.angularVelocity = Vector3.zero;
            }
        }
        else
        {
            if (playerMovement != null && wasMovementEnabled)
            {
                playerMovement.enabled = true;
                wasMovementEnabled = false;
                LogDebug("Re-enabled PlayerMovement.");
            }

            if (playerJump != null && wasJumpEnabled)
            {
                playerJump.enabled = true;
                wasJumpEnabled = false;
                LogDebug("Re-enabled PlayerJump.");
            }

            if (componentsToDisableWhilePlaying != null && previousComponentStates != null)
            {
                int count = Mathf.Min(componentsToDisableWhilePlaying.Length, previousComponentStates.Length);
                for (int i = 0; i < count; i++)
                {
                    Behaviour comp = componentsToDisableWhilePlaying[i];
                    if (comp != null)
                    {
                        comp.enabled = previousComponentStates[i];
                    }
                }
            }
            previousComponentStates = null;

            if (playerInput != null)
            {
                string restoreMap = !string.IsNullOrWhiteSpace(previousActionMap)
                    ? previousActionMap
                    : gameplayActionMap;

                if (playerInput.actions != null && !string.IsNullOrWhiteSpace(gameplayActionMap))
                {
                    var gameplayMap = playerInput.actions.FindActionMap(gameplayActionMap, false);
                    gameplayMap?.Enable();
                }

                if (!string.IsNullOrWhiteSpace(restoreMap))
                {
                    playerInput.SwitchCurrentActionMap(restoreMap);
                }
            }
            previousActionMap = null;
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip == null) return;

        if (audioSource != null)
        {
            float originalPitch = audioSource.pitch;
            audioSource.pitch = 1f + Random.Range(-pitchRandomness, pitchRandomness);
            audioSource.PlayOneShot(clip, sfxVolume);
            audioSource.pitch = originalPitch;
        }
        else
        {
            AudioSource.PlayClipAtPoint(clip, transform.position, sfxVolume);
        }
    }

    private void RandomizeTargetZone()
    {
        float minSafe = Mathf.Clamp(Mathf.Min(randomMinCenter, randomMaxCenter), targetHalfWidth + 0.02f, 0.98f - targetHalfWidth);
        float maxSafe = Mathf.Clamp(Mathf.Max(randomMinCenter, randomMaxCenter), minSafe, 0.98f - targetHalfWidth);

        float nextCenter = Random.Range(minSafe, maxSafe);

        if (maxSafe - minSafe > 0.1f && Mathf.Abs(nextCenter - targetCenter) < 0.1f)
        {
            nextCenter = nextCenter + 0.2f <= maxSafe ? nextCenter + 0.2f : nextCenter - 0.2f;
            nextCenter = Mathf.Clamp(nextCenter, minSafe, maxSafe);
        }

        targetCenter = nextCenter;
        PositionTargetZone();
    }

    private void PositionTargetZone()
    {
        if (barTrack == null || redTargetZone == null) return;

        float width = barTrack.rect.width;
        float x = (targetCenter - 0.5f) * width;
        redTargetZone.anchoredPosition = new Vector2(x, redTargetZone.anchoredPosition.y);

        Vector2 size = redTargetZone.sizeDelta;
        size.x = Mathf.Max(4f, targetHalfWidth * 2f * width);
        redTargetZone.sizeDelta = size;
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

    [ContextMenu("Debug/Complete Mini-Game")]
    public void CompleteMiniGame()
    {
        if (!isRunning) return;

        isRunning = false;
        ReportGoalProgress(1);
        RefreshStationsAndUI();
        PlaySound(completeSound);
        LogDebug("Timed mini-game completed.");
        onMiniGameCompleted?.Invoke();

        if (exitOnWin)
        {
            ExitMiniGame();
        }
        else
        {
            SetPlayerInputLocked(false);
        }
    }

    private void SetRootActive(bool active)
    {
        if (miniGameRoot != null)
        {
            miniGameRoot.SetActive(active);
        }
    }

    private void ReportGoalProgress(int amount)
    {
        if (string.IsNullOrWhiteSpace(questTitle) || goalIndex < 0) return;

        QuestProgress progress = QuestProgress.Instance ?? FindAnyObjectByType<QuestProgress>(FindObjectsInactive.Exclude);
        if (progress != null)
        {
            progress.AddProgress(questTitle, goalIndex, amount);
        }
    }

    private void RefreshStationsAndUI()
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
            Debug.Log("[TimedMiniGame] " + message, this);
        }
    }
}
