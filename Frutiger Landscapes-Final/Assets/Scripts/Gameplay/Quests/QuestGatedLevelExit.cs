using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class QuestGatedLevelExit : MonoBehaviour
{
    [Header("Gate Requirements")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private QuestManager questManager;
    [SerializeField] private string requiredQuestTitle = "";
    [SerializeField] private bool requireAllActiveQuestsComplete = true;

    [Header("Level Transition")]
    [SerializeField] private string nextSceneName = "Level_02";
    [SerializeField] private float transitionDelay = 0f;

    [Header("Locked Feedback")]
    [SerializeField] private TMP_Text lockedPromptText;
    [SerializeField] private string grabQuestMessage = "Accept the quest first before using this exit!";
    [SerializeField] private string lockedMessage = "Complete the quest before entering the exit!";
    [SerializeField] private float promptDuration = 2.5f;
    [SerializeField] private UnityEvent onExitBlocked;
    [SerializeField] private UnityEvent onExitUnlocked;

    private float promptTimer;
    private bool isTransitioning;

    private void Awake()
    {
        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>();
        }
    }

    private void Update()
    {
        if (lockedPromptText != null && promptTimer > 0f)
        {
            promptTimer -= Time.unscaledDeltaTime;
            if (promptTimer <= 0f)
            {
                lockedPromptText.gameObject.SetActive(false);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isTransitioning || !other.CompareTag(playerTag)) return;

        if (CanExitLevel(out string blockReason))
        {
            onExitUnlocked?.Invoke();
            isTransitioning = true;

            if (transitionDelay > 0f)
            {
                StartCoroutine(DelayedLoadNextScene());
            }
            else
            {
                LoadNextScene();
            }
        }
        else
        {
            ShowLockedFeedback(blockReason);
            onExitBlocked?.Invoke();
        }
    }

    private IEnumerator DelayedLoadNextScene()
    {
        yield return new WaitForSecondsRealtime(transitionDelay);
        LoadNextScene();
    }

    private void LoadNextScene()
    {
        if (string.IsNullOrEmpty(nextSceneName))
        {
            isTransitioning = false;
            return;
        }

        Time.timeScale = 1f;

        if (LevelLoadingScreen.Instance != null)
        {
            LevelLoadingScreen.Instance.LoadLevel(nextSceneName);
        }
        else
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }

    private void ShowLockedFeedback(string message)
    {
        string textToShow = string.IsNullOrEmpty(message) ? lockedMessage : message;

        if (lockedPromptText != null)
        {
            lockedPromptText.text = textToShow;
            lockedPromptText.gameObject.SetActive(true);
            promptTimer = promptDuration;
        }
        else
        {
            Debug.Log(textToShow);
        }
    }

    private bool CanExitLevel(out string blockReason)
    {
        blockReason = lockedMessage;
        QuestProgress progress = QuestProgress.Instance != null
            ? QuestProgress.Instance
            : FindAnyObjectByType<QuestProgress>();

        int activeCount = (questManager != null && questManager.activeQuests != null)
            ? questManager.activeQuests.Count
            : -1;

        Debug.Log($"[Gate] qm={(questManager != null)} | activeCount={activeCount} | req='{requiredQuestTitle}'");

        if (questManager != null && questManager.activeQuests != null)
        {
            foreach (Quest q in questManager.activeQuests)
            {
                string qTitle = q != null ? q.information.title : "<null>";
                bool qCompleted = q != null && q.completed;
                Debug.Log($"[Gate] quest={(q != null ? q.name : "null")} | title='{qTitle}' | completed={qCompleted}");
            }
        }

        if (!string.IsNullOrEmpty(requiredQuestTitle))
        {
            if (questManager == null || questManager.activeQuests == null)
            {
                blockReason = grabQuestMessage;
                return false;
            }

            string targetTitle = requiredQuestTitle.Trim();

            foreach (Quest quest in questManager.activeQuests)
            {
                if (quest == null)
                    continue;

                string actualTitle = quest.information.title;
                if (string.IsNullOrWhiteSpace(actualTitle))
                    continue;

                if (!string.Equals(actualTitle.Trim(), targetTitle, System.StringComparison.OrdinalIgnoreCase))
                    continue;

                // Quest has been accepted/grabbed; now check completion
                if (progress != null)
                {
                    progress.EvaluateQuestCompletion(quest);
                }

                if (!quest.completed)
                {
                    blockReason = lockedMessage;
                    return false;
                }

                return true;
            }

            // Required quest is not in activeQuests, meaning it wasn't grabbed yet
            blockReason = grabQuestMessage;
            return false;
        }

        if (requireAllActiveQuestsComplete)
        {
            if (progress != null)
            {
                return progress.AreAllQuestsCompleted();
            }

            if (questManager != null && questManager.activeQuests != null)
            {
                if (questManager.activeQuests.Count == 0)
                {
                    blockReason = grabQuestMessage;
                    return false;
                }

                foreach (Quest quest in questManager.activeQuests)
                {
                    if (quest != null && !quest.completed)
                    {
                        blockReason = lockedMessage;
                        return false;
                    }
                }
                return true;
            }
        }

        return false;
    }
}
