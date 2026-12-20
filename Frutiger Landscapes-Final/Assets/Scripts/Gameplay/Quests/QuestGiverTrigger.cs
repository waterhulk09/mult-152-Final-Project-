using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class QuestGiverTrigger : MonoBehaviour
{
    [Header("Quest to Grant (Drag & Drop)")]
    [SerializeField] private QuestManager questManager;
    [SerializeField] private Quest questToGive;
    [SerializeField] private QuestContentsPopupUI questContentsPopup;

    [Header("Activation Modes")]
    [SerializeField] private bool grantOnKeyPress = true;
    [Tooltip("Assign Gameplay/Interact here. Falls back to interactKey if left null.")]
    [SerializeField] private InputActionReference interactAction;
    [SerializeField] private Key interactKey = Key.E;
    [SerializeField] private bool grantOnTouch = false;
    [SerializeField] private bool grantOnClick = true;
    [SerializeField] private bool allowReopenPopupOnClick = true;
    [SerializeField] private bool ignoreClicksOverUI = true;
    [SerializeField] private float maxClickDistance = 100f;
    [SerializeField] private LayerMask clickLayerMask = ~0;
    [SerializeField] private bool includeChildCollidersOnClick = true;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 1f;
    [SerializeField] private AudioClip grantSound;
    [SerializeField] private AudioClip tutorialBlockedSound;
    [SerializeField] private AudioClip reopenSound;

    [Header("Tutorial & Save Lock")]
    [SerializeField] private bool isTutorialQuest = false;

    [Header("Player Detection (For Touch & Key Press)")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool disableAfterGrant = false;
    [SerializeField] private GameObject promptIndicator;

    [Header("Events")]
    public UnityEvent onQuestGranted;
    public UnityEvent onTutorialBlocked;

    private bool hasGranted;
    private bool playerInRange;
    private Camera cachedCamera;

    private void Awake()
    {
        ResolveReferences();
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
        cachedCamera = Camera.main;
        UpdatePromptVisual();
    }

    private void OnEnable()
    {
        if (interactAction != null)
        {
            interactAction.action.Enable();
        }
        UpdatePromptVisual();
    }

    private void OnDisable()
    {
        if (interactAction != null)
        {
            interactAction.action.Disable();
        }
    }

    private void Update()
    {
        HandleKeyPressInput();
        HandleClickInput();
    }

    private bool WasInteractPressedThisFrame()
    {
        if (interactAction != null && interactAction.action.WasPressedThisFrame())
        {
            return true;
        }

        Keyboard kb = Keyboard.current;
        return kb != null && kb[interactKey].wasPressedThisFrame;
    }

    private void HandleKeyPressInput()
    {
        if (!grantOnKeyPress || !playerInRange || hasGranted) return;

        if (WasInteractPressedThisFrame())
        {
            TryGrantQuest();
        }
    }

    private void HandleClickInput()
    {
        if (!grantOnClick) return;
        if (hasGranted && !allowReopenPopupOnClick) return;
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;

        if (ignoreClicksOverUI && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        Camera cam = cachedCamera != null ? cachedCamera : Camera.main;
        if (cam == null) return;

        Vector2 screenPos = Mouse.current.position.ReadValue();
        Ray ray = cam.ScreenPointToRay(screenPos);

        if (Physics.Raycast(ray, out RaycastHit hit, maxClickDistance, clickLayerMask, QueryTriggerInteraction.Collide))
        {
            if (IsHitThisQuestGiver(hit.transform))
            {
                if (hasGranted && allowReopenPopupOnClick)
                {
                    OpenQuestDetailsPopup();
                }
                else
                {
                    TryGrantQuest();
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!string.IsNullOrEmpty(playerTag) && !other.CompareTag(playerTag)) return;

        playerInRange = true;
        UpdatePromptVisual();

        if (grantOnTouch && !hasGranted)
        {
            TryGrantQuest();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!string.IsNullOrEmpty(playerTag) && !other.CompareTag(playerTag)) return;

        playerInRange = false;
        UpdatePromptVisual();
    }

    // Can be wired to a UI Button OnClick() to grant or re-open quest details
    public void GrantQuestFromClick()
    {
        if (hasGranted && allowReopenPopupOnClick)
        {
            OpenQuestDetailsPopup();
            return;
        }

        TryGrantQuest();
    }

    public void OpenQuestDetailsPopup()
    {
        if (questToGive == null) return;

        ResolveReferences();
        if (questContentsPopup != null)
        {
            PlaySound(reopenSound);
            questContentsPopup.ShowQuestContents(questToGive);
        }
    }

    public bool TryGrantQuest()
    {
        if (hasGranted)
        {
            if (allowReopenPopupOnClick) OpenQuestDetailsPopup();
            return false;
        }

        if (questToGive == null)
        {
            Debug.LogWarning("[QuestGiverTrigger] No Quest assigned to Quest To Give in the Inspector.", this);
            return false;
        }

        if (IsTutorialAlreadyCompleted())
        {
            hasGranted = true;
            UpdatePromptVisual();
            PlaySound(tutorialBlockedSound);
            onTutorialBlocked?.Invoke();
            return false;
        }

        ResolveReferences();

        if (questManager == null)
        {
            Debug.LogWarning("[QuestGiverTrigger] No QuestManager found in scene.", this);
            return false;
        }

        if (!IsQuestAlreadyActive(questManager, questToGive))
        {
            if (!RegisterQuestInManager(questManager, questToGive))
            {
                Debug.LogWarning($"[QuestGiverTrigger] Could not register quest '{GetQuestTitle(questToGive)}' in QuestManager.", this);
                return false;
            }
        }

        hasGranted = true;
        UpdatePromptVisual();
        NotifyProgressAndUI();
        OpenQuestDetailsPopup();
        PlaySound(grantSound);
        onQuestGranted?.Invoke();

        if (disableAfterGrant)
        {
            gameObject.SetActive(false);
        }

        return true;
    }

    public void ResetGrantStateForNewGame()
    {
        hasGranted = false;
        playerInRange = false;
        if (!gameObject.activeSelf && disableAfterGrant)
        {
            gameObject.SetActive(true);
        }
        UpdatePromptVisual();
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

    private bool IsTutorialAlreadyCompleted()
    {
        if (!isTutorialQuest || questToGive == null) return false;

        PlayerSave save = GetCurrentPlayerSave();
        if (save == null) return false;

        string title = GetQuestTitle(questToGive);
        return save.IsTutorialCompleted(title);
    }

    private void UpdatePromptVisual()
    {
        if (promptIndicator == null) return;

        bool canShow = playerInRange && !hasGranted && !IsTutorialAlreadyCompleted();
        promptIndicator.SetActive(canShow);
    }

    private PlayerSave GetCurrentPlayerSave()
    {
        // Hook this up to your manager's active PlayerSave instance
        // Example: return GameManager.Instance != null ? GameManager.Instance.currentSave : null;
        return null;
    }

    private bool IsHitThisQuestGiver(Transform hitTransform)
    {
        if (hitTransform == null) return false;
        if (hitTransform == transform) return true;
        return includeChildCollidersOnClick && hitTransform.IsChildOf(transform);
    }

    private void ResolveReferences()
    {
        if (questManager == null)
        {
            questManager = FindAnyObjectByType<QuestManager>(FindObjectsInactive.Exclude);
        }

        if (questContentsPopup == null)
        {
            questContentsPopup = FindAnyObjectByType<QuestContentsPopupUI>(FindObjectsInactive.Exclude);
        }
    }

    private static bool IsQuestAlreadyActive(QuestManager manager, Quest targetQuest)
    {
        if (manager.activeQuests == null || targetQuest == null) return false;

        string cleanTarget = GetQuestTitle(targetQuest).Trim();

        foreach (Quest q in manager.activeQuests)
        {
            if (q == null) continue;
            if (q == targetQuest) return true;

            string title = GetQuestTitle(q).Trim();
            if (!string.IsNullOrEmpty(cleanTarget) &&
                string.Equals(title, cleanTarget, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool RegisterQuestInManager(QuestManager manager, Quest questAsset)
    {
        bool registered = false;
        Type managerType = manager.GetType();

        // 1. Call QuestManager's own quest-adding method so internal state/UI hooks fire
        string[] candidateMethods = { "AddQuest", "ActivateQuest", "StartQuest", "AcceptQuest", "SetActiveQuest", "GiveQuest" };
        foreach (string methodName in candidateMethods)
        {
            MethodInfo method = managerType.GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
            );

            if (method == null) continue;

            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length == 1 && parameters[0].ParameterType.IsInstanceOfType(questAsset))
            {
                method.Invoke(manager, new object[] { questAsset });
                registered = true;
                break;
            }
        }

        // 2. Ensure activeQuests list contains the quest
        if (manager.activeQuests != null && !IsQuestAlreadyActive(manager, questAsset))
        {
            manager.activeQuests.Add(questAsset);
            registered = true;
        }

        // 3. Also update single activeQuest / currentQuest field if QuestManager tracks one
        string[] singleQuestFields = { "currentQuest", "activeQuest", "selectedQuest" };
        foreach (string fieldName in singleQuestFields)
        {
            FieldInfo field = managerType.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null && field.FieldType.IsInstanceOfType(questAsset))
            {
                field.SetValue(manager, questAsset);
            }
        }

        return registered;
    }

    private static string GetQuestTitle(Quest q)
    {
        if (q == null) return string.Empty;
        try
        {
            return q.information.title ?? string.Empty;
        }
        catch
        {
            return q.name;
        }
    }

    private static void NotifyProgressAndUI()
    {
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
}
