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
            promptTimer -= Time.deltaTime;
            if (promptTimer <= 0f)
            {
                lockedPromptText.gameObject.SetActive(false);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isTransitioning || !other.CompareTag(playerTag)) return;

        if (IsQuestComplete())
        {
            onExitUnlocked?.Invoke();
            isTransitioning = true;

            if (transitionDelay > 0f)
            {
                Invoke(nameof(LoadNextScene), transitionDelay);
            }
            else
            {
                LoadNextScene();
            }
        }
        else
        {
            ShowLockedFeedback();
            onExitBlocked?.Invoke();
        }
    }

    private void LoadNextScene()
    {
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }

    private void ShowLockedFeedback()
    {
        if (lockedPromptText != null)
        {
            lockedPromptText.text = lockedMessage;
            lockedPromptText.gameObject.SetActive(true);
            promptTimer = promptDuration;
        }
        else
        {
            Debug.Log(lockedMessage);
        }
    }

    private bool IsQuestComplete()
    {
        QuestProgress progress = QuestProgress.Instance ?? FindAnyObjectByType<QuestProgress>();

        if (!string.IsNullOrEmpty(requiredQuestTitle))
        {
            if (questManager == null || questManager.activeQuests == null)
                return false;

            foreach (Quest quest in questManager.activeQuests)
            {
                if (quest == null || quest.information.title != requiredQuestTitle)
                    continue;

                if (progress != null)
                {
                    progress.EvaluateQuestCompletion(quest);
                }

                return quest.completed;
            }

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
                foreach (Quest quest in questManager.activeQuests)
                {
                    if (quest != null && !quest.completed)
                        return false;
                }
                return true;
            }
        }

        return false;
    }
}