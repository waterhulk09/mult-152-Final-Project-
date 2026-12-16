using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class TimedMiniGame : MonoBehaviour
{
    [Header("Flow")]
    [SerializeField] private bool autoStartOnEnable = false;
    [SerializeField] private bool exitOnWin = true;
    [SerializeField] private GameObject miniGameRoot;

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
    [SerializeField] private KeyCode timingActionKey = KeyCode.A;
    [SerializeField] private string timingPromptText = "Press A";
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
    private float remainingTime;
    private float markerNormalized;
    private int markerDirection = 1;
    private float fillProgress;

    public bool IsRunning => isRunning;
    public float RemainingTime => remainingTime;
    public float TimedDurationSeconds => timedDurationSeconds;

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

    private void Update()
    {
        if (!isRunning) return;

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            isRunning = false;
            LogDebug("Timed mini-game failed (time ran out).");
            onMiniGameFailed?.Invoke();

            if (resetTimedOnFail)
            {
                StartMiniGame();
                return;
            }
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

        if (promptLabel != null)
        {
            promptLabel.text = timingPromptText;
        }

        SetRootActive(true);
        PositionTargetZone();
        UpdateTimingBarVisuals();
        RefreshStationsAndUI();

        LogDebug("Timed mini-game started.");
        onMiniGameStarted?.Invoke();
    }

    [ContextMenu("Debug/Exit Mini-Game")]
    public void ExitMiniGame()
    {
        isRunning = false;
        SetRootActive(false);
        RefreshStationsAndUI();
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
        UpdateTimingBarVisuals();
        SetRootActive(false);
        RefreshStationsAndUI();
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

    private void RandomizeTargetZone()
    {
        float minSafe = Mathf.Clamp(Mathf.Min(randomMinCenter, randomMaxCenter), targetHalfWidth + 0.02f, 0.98f - targetHalfWidth);
        float maxSafe = Mathf.Clamp(Mathf.Max(randomMinCenter, randomMaxCenter), minSafe, 0.98f - targetHalfWidth);

        float nextCenter = Random.Range(minSafe, maxSafe);

        // Avoid picking almost the exact same spot back-to-back when the range allows it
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
        LogDebug("Timed mini-game completed.");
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
            Debug.Log("[TimedMiniGame] " + message, this);
        }
    }
}
