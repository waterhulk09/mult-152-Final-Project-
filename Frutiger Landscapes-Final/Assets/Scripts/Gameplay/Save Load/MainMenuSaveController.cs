using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuSaveController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SaveSystem saveSystem;
    [SerializeField] private SaveFileMenuUI saveFileMenuUI;
    [SerializeField] private Button continueButton;

    [Header("Scene Transition")]
    [SerializeField] private string gameplaySceneName = "StoreLevel";
    [SerializeField] private bool overwriteSaveOnNewGame = false;
    [SerializeField] private bool bypassLoadingScreen = false;

    private bool isTransitioning;

    private void Awake()
    {
        if (saveSystem == null)
        {
            saveSystem = FindAnyObjectByType<SaveSystem>();
        }

        if (saveFileMenuUI == null)
        {
            saveFileMenuUI = FindAnyObjectByType<SaveFileMenuUI>();
        }
    }

    private void OnEnable()
    {
        isTransitioning = false;
        RefreshContinueButton();
    }

    public void RefreshContinueButton()
    {
        if (continueButton != null)
        {
            continueButton.interactable = saveSystem != null && saveSystem.HasSaveFile();
        }
    }

    public void OnClickPlayButton()
    {
        if (isTransitioning || string.IsNullOrWhiteSpace(gameplaySceneName)) return;

        if (saveSystem != null && !saveSystem.HasSaveFile())
        {
            saveSystem.SaveGame();

            if (saveFileMenuUI != null)
            {
                saveFileMenuUI.RefreshUI();
            }

            RefreshContinueButton();
        }

        LoadGameplayScene();
    }

    public void OnClickContinueOrLoad()
    {
        if (isTransitioning) return;

        if (saveSystem == null || !saveSystem.HasSaveFile() || string.IsNullOrWhiteSpace(gameplaySceneName))
        {
            RefreshContinueButton();
            return;
        }

        LoadGameplayScene();
    }

    public void OnClickStartNewGame()
    {
        if (isTransitioning || string.IsNullOrWhiteSpace(gameplaySceneName)) return;

        if (saveSystem != null && (overwriteSaveOnNewGame || !saveSystem.HasSaveFile()))
        {
            saveSystem.SaveGame();

            if (saveFileMenuUI != null)
            {
                saveFileMenuUI.RefreshUI();
            }

            RefreshContinueButton();
        }

        LoadGameplayScene();
    }

    private void LoadGameplayScene()
    {
        if (!Application.CanStreamedLevelBeLoaded(gameplaySceneName))
        {
            Debug.LogError($"[MainMenuSaveController] Scene '{gameplaySceneName}' cannot be loaded. Check Build Settings and scene name.", this);
            return;
        }

        isTransitioning = true;
        Time.timeScale = 1f;

        if (!bypassLoadingScreen && LevelLoadingScreen.Instance != null)
        {
            LevelLoadingScreen.Instance.LoadLevel(gameplaySceneName);
        }
        else
        {
            SceneManager.LoadScene(gameplaySceneName);
        }
    }
}
