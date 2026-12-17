using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class QuestGatedTeleport : MonoBehaviour
{
    [Header("Gate Requirements")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private QuestManager questManager;
    [SerializeField] private string requiredQuestTitle = "";
    [SerializeField] private bool requireAllActiveQuestsComplete = true;

    [Header("Teleport Destination")]
    [SerializeField] private Transform destinationPoint;
    [SerializeField] private bool matchDestinationRotation = true;
    [SerializeField] private float groundOffset = 0.05f;
    [SerializeField] private float teleportDelay = 0f;
    [SerializeField] private float cooldown = 0.5f;

    [Header("Locked Feedback")]
    [SerializeField] private TMP_Text lockedPromptText;
    [SerializeField] private string grabQuestMessage = "Accept the quest first before using this door!";
    [SerializeField] private string lockedMessage = "Complete the quest before entering!";
    [SerializeField] private float promptDuration = 2.5f;
    [SerializeField] private UnityEvent onTeleportBlocked;
    [SerializeField] private UnityEvent onTeleportUnlocked;

    private float promptTimer;
    private bool isTeleporting;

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
        if (isTeleporting || !other.CompareTag(playerTag)) return;

        if (CanTeleport(out string blockReason))
        {
            onTeleportUnlocked?.Invoke();
            isTeleporting = true;

            if (teleportDelay > 0f)
            {
                StartCoroutine(DelayedTeleport(other.transform));
            }
            else
            {
                TeleportPlayer(other.transform);
                StartCoroutine(ResetCooldown());
            }
        }
        else
        {
            ShowLockedFeedback(blockReason);
            onTeleportBlocked?.Invoke();
        }
    }

    private IEnumerator DelayedTeleport(Transform playerTransform)
    {
        yield return new WaitForSecondsRealtime(teleportDelay);
        TeleportPlayer(playerTransform);
        yield return ResetCooldown();
    }

    private IEnumerator ResetCooldown()
    {
        yield return new WaitForSecondsRealtime(cooldown);
        isTeleporting = false;
    }

    private void TeleportPlayer(Transform playerTransform)
    {
        if (destinationPoint == null || playerTransform == null) return;

        Vector3 targetPos = destinationPoint.position + Vector3.up * groundOffset;
        Quaternion targetRot = matchDestinationRotation ? destinationPoint.rotation : playerTransform.rotation;

        CharacterController cc = playerTransform.GetComponent<CharacterController>();
        bool hadCcEnabled = false;
        if (cc != null)
        {
            hadCcEnabled = cc.enabled;
            cc.enabled = false;
        }

        Rigidbody rb = playerTransform.GetComponent<Rigidbody>();
        bool wasKinematic = false;
        if (rb != null)
        {
            wasKinematic = rb.isKinematic;
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        playerTransform.SetPositionAndRotation(targetPos, targetRot);

        if (rb != null)
        {
            rb.isKinematic = wasKinematic;
        }

        if (cc != null)
        {
            cc.enabled = hadCcEnabled;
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

    private bool CanTeleport(out string blockReason)
    {
        blockReason = lockedMessage;
        QuestProgress progress = QuestProgress.Instance != null
            ? QuestProgress.Instance
            : FindAnyObjectByType<QuestProgress>();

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

    private void OnDrawGizmosSelected()
    {
        if (destinationPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, destinationPoint.position);
            Gizmos.DrawWireSphere(destinationPoint.position, 0.35f);
        }
    }
}
