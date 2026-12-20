using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CoinCollectionMiniGame : MonoBehaviour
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
    [Tooltip("Optional extra components to disable while playing.")]
    [SerializeField] private Behaviour[] extraComponentsToDisableWhilePlaying;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 1f;
    [SerializeField] private AudioClip startSound;
    [SerializeField] private AudioClip coinCollectSound;
    [SerializeField] private AudioClip coinExpireSound;
    [SerializeField] private AudioClip completeSound;
    [SerializeField] private AudioClip exitSound;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = true;

    [Header("2 Images + Coin Count")]
    [SerializeField] private Image collectorImage;
    [SerializeField] private Image coinImage;
    [SerializeField] private TMP_Text coinCountLabel;
    [SerializeField] private string coinCountFormat = "Coins: {0} / {1}";

    [Header("Movement & Goal")]
    [Tooltip("Assign MiniGames/MiniMovement here.")]
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] [Min(10f)] private float moveSpeed = 350f;
    [SerializeField] [Min(1)] private int coinsToCollect = 5;
    [SerializeField] [Min(1f)] private float pickupDistance = 50f;
    [SerializeField] private Vector2 spawnBoundsHalfSize = new Vector2(220f, 140f);

    [Header("Coin Spawn & Lifetime")]
    [SerializeField] [Min(0f)] private float minSpawnDistanceFromCollector = 90f;
    [SerializeField] [Min(0f)] private float minSpawnDistanceFromPreviousCoin = 60f;
    [SerializeField] private bool enableCoinLifetime = true;
    [SerializeField] [Min(0.1f)] private float coinLifetimeSeconds = 4f;

    [Header("Quest Integration (Optional)")]
    [SerializeField] private string questTitle = "";
    [SerializeField] private int goalIndex = 2;

    [Header("Events")]
    public UnityEvent onMiniGameStarted;
    public UnityEvent onCoinCollected;
    public UnityEvent onCoinExpired;
    public UnityEvent onMiniGameCompleted;
    public UnityEvent onMiniGameExited;

    private bool isRunning;
    private int collectedCount;
    private bool inputLocked;
    private bool wasMovementEnabled;
    private bool wasJumpEnabled;
    private bool[] previousExtraComponentStates;
    private string previousActionMap;
    private float coinTimer;

    public bool IsRunning => isRunning;
    public int CollectedCount => collectedCount;
    public float CoinRemainingTime => coinTimer;

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    private void OnEnable()
    {
        moveAction?.action?.Enable();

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
        SetPlayerInputAndMovementLocked(false);
        moveAction?.action?.Disable();
    }

    private void Update()
    {
        if (!isRunning) return;

        MoveCollector();
        UpdateCoinLifetime();
        if (!isRunning) return;

        CheckCoinPickup();
        UpdateCountText();
    }

    [ContextMenu("Debug/Start Mini-Game")]
    public void StartMiniGame()
    {
        isRunning = true;
        collectedCount = 0;

        SetRootActive(true);
        SetPlayerInputAndMovementLocked(true);

        if (collectorImage != null)
        {
            collectorImage.rectTransform.anchoredPosition = Vector2.zero;
        }

        RespawnCoin(ignorePreviousCoin: true);
        UpdateCountText();
        RefreshStationsAndUI();

        PlaySound(startSound);
        LogDebug("Coin collection started.");
        onMiniGameStarted?.Invoke();
    }

    [ContextMenu("Debug/Exit Mini-Game")]
    public void ExitMiniGame()
    {
        isRunning = false;
        SetPlayerInputAndMovementLocked(false);
        SetRootActive(false);
        RefreshStationsAndUI();

        PlaySound(exitSound);
        LogDebug("Coin collection exited.");
        onMiniGameExited?.Invoke();
    }

    private void SetPlayerInputAndMovementLocked(bool locked)
    {
        if (!string.IsNullOrWhiteSpace(playerTag) && (playerMovement == null || playerJump == null || playerInput == null))
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
            if (playerObj != null)
            {
                if (playerMovement == null)
                {
                    playerMovement = playerObj.GetComponentInChildren<PlayerMovement>(true);
                }
                if (playerJump == null)
                {
                    playerJump = playerObj.GetComponentInChildren<PlayerJump>(true);
                }
                if (playerInput == null)
                {
                    playerInput = playerObj.GetComponentInChildren<PlayerInput>(true);
                }
            }
        }

        if (locked == inputLocked) return;
        inputLocked = locked;

        if (locked)
        {
            if (playerMovement != null)
            {
                wasMovementEnabled = playerMovement.enabled;
                playerMovement.enabled = false;

                if (playerMovement.TryGetComponent(out Rigidbody rb) && !rb.isKinematic)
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

            if (extraComponentsToDisableWhilePlaying != null && extraComponentsToDisableWhilePlaying.Length > 0)
            {
                previousExtraComponentStates = new bool[extraComponentsToDisableWhilePlaying.Length];
                for (int i = 0; i < extraComponentsToDisableWhilePlaying.Length; i++)
                {
                    Behaviour comp = extraComponentsToDisableWhilePlaying[i];
                    if (comp != null)
                    {
                        previousExtraComponentStates[i] = comp.enabled;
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

            if (extraComponentsToDisableWhilePlaying != null && previousExtraComponentStates != null)
            {
                int count = Mathf.Min(extraComponentsToDisableWhilePlaying.Length, previousExtraComponentStates.Length);
                for (int i = 0; i < count; i++)
                {
                    Behaviour comp = extraComponentsToDisableWhilePlaying[i];
                    if (comp != null)
                    {
                        comp.enabled = previousExtraComponentStates[i];
                    }
                }
            }
            previousExtraComponentStates = null;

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

    private Vector2 ReadMoveInput()
    {
        if (moveAction == null || moveAction.action == null) return Vector2.zero;

        Vector2 actionValue = moveAction.action.ReadValue<Vector2>();
        return Vector2.ClampMagnitude(actionValue, 1f);
    }

    private void MoveCollector()
    {
        if (collectorImage == null) return;

        Vector2 dir = ReadMoveInput();

        RectTransform rect = collectorImage.rectTransform;
        Vector2 pos = rect.anchoredPosition + dir * moveSpeed * Time.deltaTime;
        pos.x = Mathf.Clamp(pos.x, -spawnBoundsHalfSize.x, spawnBoundsHalfSize.x);
        pos.y = Mathf.Clamp(pos.y, -spawnBoundsHalfSize.y, spawnBoundsHalfSize.y);
        rect.anchoredPosition = pos;
    }

    private void UpdateCoinLifetime()
    {
        if (!enableCoinLifetime || coinImage == null || !coinImage.gameObject.activeSelf) return;

        coinTimer -= Time.deltaTime;
        if (coinTimer <= 0f)
        {
            coinImage.gameObject.SetActive(false);
            PlaySound(coinExpireSound);
            LogDebug("Coin expired before pickup; respawning.");
            onCoinExpired?.Invoke();
            RespawnCoin(ignorePreviousCoin: true);
        }
    }

    private void CheckCoinPickup()
    {
        if (collectorImage == null || coinImage == null || !coinImage.gameObject.activeSelf) return;

        float dist = Vector2.Distance(
            collectorImage.rectTransform.anchoredPosition,
            coinImage.rectTransform.anchoredPosition
        );

        if (dist <= pickupDistance)
        {
            collectedCount++;
            PlaySound(coinCollectSound);
            LogDebug($"Collected coin {collectedCount}/{coinsToCollect}");
            onCoinCollected?.Invoke();

            if (collectedCount >= coinsToCollect)
            {
                UpdateCountText();
                CompleteMiniGame();
            }
            else
            {
                RespawnCoin(ignorePreviousCoin: false);
            }
        }
    }

    private void RespawnCoin(bool ignorePreviousCoin = false)
    {
        if (coinImage == null) return;

        Vector2 collectorPos = collectorImage != null ? collectorImage.rectTransform.anchoredPosition : Vector2.zero;
        Vector2 previousCoinPos = coinImage.rectTransform.anchoredPosition;

        float effectiveMinCollectorDist = collectorImage != null
            ? Mathf.Max(minSpawnDistanceFromCollector, pickupDistance * 1.25f)
            : 0f;

        Vector2 bestCandidate = Vector2.zero;
        float bestScore = -1f;
        const int maxAttempts = 30;

        for (int i = 0; i < maxAttempts; i++)
        {
            float rx = Random.Range(-spawnBoundsHalfSize.x, spawnBoundsHalfSize.x);
            float ry = Random.Range(-spawnBoundsHalfSize.y, spawnBoundsHalfSize.y);
            Vector2 candidate = new Vector2(rx, ry);

            float distFromCollector = collectorImage != null ? Vector2.Distance(candidate, collectorPos) : float.MaxValue;
            float distFromPrev = !ignorePreviousCoin ? Vector2.Distance(candidate, previousCoinPos) : float.MaxValue;

            bool farEnoughFromCollector = collectorImage == null || distFromCollector >= effectiveMinCollectorDist;
            bool farEnoughFromPrev = ignorePreviousCoin || distFromPrev >= minSpawnDistanceFromPreviousCoin;

            if (farEnoughFromCollector && farEnoughFromPrev)
            {
                bestCandidate = candidate;
                break;
            }

            float score = distFromCollector + (ignorePreviousCoin ? 0f : distFromPrev * 0.5f);
            if (score > bestScore)
            {
                bestScore = score;
                bestCandidate = candidate;
            }
        }

        coinImage.rectTransform.anchoredPosition = bestCandidate;
        coinImage.gameObject.SetActive(true);
        coinTimer = Mathf.Max(0.1f, coinLifetimeSeconds);
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip == null) return;

        if (audioSource != null)
        {
            audioSource.PlayOneShot(clip, sfxVolume);
        }
        else
        {
            AudioSource.PlayClipAtPoint(clip, transform.position, sfxVolume);
        }
    }

    private void UpdateCountText()
    {
        if (coinCountLabel != null)
        {
            coinCountLabel.text = string.Format(coinCountFormat, collectedCount, coinsToCollect);
        }
    }

    [ContextMenu("Debug/Complete Mini-Game")]
    public void CompleteMiniGame()
    {
        if (!isRunning) return;

        isRunning = false;
        SetPlayerInputAndMovementLocked(false);
        ReportGoalProgress(1);
        RefreshStationsAndUI();
        PlaySound(completeSound);
        LogDebug("Coin collection completed!");
        onMiniGameCompleted?.Invoke();

        if (exitOnWin)
        {
            ExitMiniGame();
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
            Debug.Log("[CoinCollectionMiniGame] " + message, this);
        }
    }
}
