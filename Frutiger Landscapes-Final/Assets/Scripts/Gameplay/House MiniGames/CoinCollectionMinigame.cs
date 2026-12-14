using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class CoinCollectionMiniGame : MonoBehaviour
{
    [Header("Flow")]
    [SerializeField] private bool autoStartOnEnable = false;
    [SerializeField] private bool exitOnWin = true;
    [SerializeField] private GameObject miniGameRoot;

    [Header("Player Movement Lock")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private string playerTag = "Player";

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = true;

    [Header("2 Images + Coin Count")]
    [SerializeField] private Image collectorImage;
    [SerializeField] private Image coinImage;
    [SerializeField] private TMP_Text coinCountLabel;
    [SerializeField] private string coinCountFormat = "Coins: {0} / {1}";

    [Header("Movement & Goal")]
    [SerializeField] [Min(10f)] private float moveSpeed = 350f;
    [SerializeField] [Min(1)] private int coinsToCollect = 5;
    [SerializeField] [Min(1f)] private float pickupDistance = 50f;
    [SerializeField] private Vector2 spawnBoundsHalfSize = new Vector2(220f, 140f);

    [Header("Quest Integration (Optional)")]
    [SerializeField] private string questTitle = "";
    [SerializeField] private int goalIndex = 2;

    [Header("Events")]
    public UnityEvent onMiniGameStarted;
    public UnityEvent onCoinCollected;
    public UnityEvent onMiniGameCompleted;
    public UnityEvent onMiniGameExited;

    private bool isRunning;
    private int collectedCount;
    private bool wasMovementEnabled;

    public bool IsRunning => isRunning;
    public int CollectedCount => collectedCount;

    private void OnEnable()
    {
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
        SetPlayerMovementEnabled(true);
    }

    private void Update()
    {
        if (!isRunning) return;

        MoveCollector();
        CheckCoinPickup();
        UpdateCountText();
    }

    [ContextMenu("Debug/Start Mini-Game")]
    public void StartMiniGame()
    {
        isRunning = true;
        collectedCount = 0;

        SetRootActive(true);
        SetPlayerMovementEnabled(false);

        if (collectorImage != null)
        {
            collectorImage.rectTransform.anchoredPosition = Vector2.zero;
        }

        RespawnCoin();
        UpdateCountText();
        RefreshStationsAndUI();

        LogDebug("Coin collection started.");
        onMiniGameStarted?.Invoke();
    }

    [ContextMenu("Debug/Exit Mini-Game")]
    public void ExitMiniGame()
    {
        isRunning = false;
        SetPlayerMovementEnabled(true);
        SetRootActive(false);
        RefreshStationsAndUI();

        LogDebug("Coin collection exited.");
        onMiniGameExited?.Invoke();
    }

    private void SetPlayerMovementEnabled(bool enabledState)
    {
        if (playerMovement == null && !string.IsNullOrWhiteSpace(playerTag))
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
            if (playerObj != null)
            {
                playerMovement = playerObj.GetComponentInChildren<PlayerMovement>(true);
            }
        }

        if (playerMovement == null) return;

        if (!enabledState)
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
        else if (wasMovementEnabled)
        {
            playerMovement.enabled = true;
            wasMovementEnabled = false;
            LogDebug("Re-enabled PlayerMovement.");
        }
    }

    private void MoveCollector()
    {
        if (collectorImage == null) return;

        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");
        Vector2 dir = new Vector2(x, y).normalized;

        RectTransform rect = collectorImage.rectTransform;
        Vector2 pos = rect.anchoredPosition + dir * moveSpeed * Time.deltaTime;
        pos.x = Mathf.Clamp(pos.x, -spawnBoundsHalfSize.x, spawnBoundsHalfSize.x);
        pos.y = Mathf.Clamp(pos.y, -spawnBoundsHalfSize.y, spawnBoundsHalfSize.y);
        rect.anchoredPosition = pos;
    }

    private void CheckCoinPickup()
    {
        if (collectorImage == null || coinImage == null) return;

        float dist = Vector2.Distance(
            collectorImage.rectTransform.anchoredPosition,
            coinImage.rectTransform.anchoredPosition
        );

        if (dist <= pickupDistance)
        {
            collectedCount++;
            LogDebug($"Collected coin {collectedCount}/{coinsToCollect}");
            onCoinCollected?.Invoke();

            if (collectedCount >= coinsToCollect)
            {
                UpdateCountText();
                CompleteMiniGame();
            }
            else
            {
                RespawnCoin();
            }
        }
    }

    private void RespawnCoin()
    {
        if (coinImage == null) return;

        float rx = Random.Range(-spawnBoundsHalfSize.x, spawnBoundsHalfSize.x);
        float ry = Random.Range(-spawnBoundsHalfSize.y, spawnBoundsHalfSize.y);
        coinImage.rectTransform.anchoredPosition = new Vector2(rx, ry);
        coinImage.gameObject.SetActive(true);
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
        SetPlayerMovementEnabled(true);
        ReportGoalProgress(1);
        RefreshStationsAndUI();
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