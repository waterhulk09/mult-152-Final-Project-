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
        RefreshContinueButton();
    }

    public void RefreshContinueButton()
    {
        if (continueButton != null)
        {
            continueButton.interactable = saveSystem != null && saveSystem.HasSaveFile();
        }
    }

    // Hook this up to your Play button's OnClick() event
    public void OnClickPlayButton()
    {
        if (string.IsNullOrEmpty(gameplaySceneName)) return;

        if (saveSystem != null && !saveSystem.HasSaveFile())
        {
            saveSystem.SaveGame();

            if (saveFileMenuUI != null)
            {
                saveFileMenuUI.RefreshUI();
            }

            RefreshContinueButton();
        }

        Time.timeScale = 1f;

        if (LevelLoadingScreen.Instance != null)
        {
            LevelLoadingScreen.Instance.LoadLevel(gameplaySceneName);
        }
        else
        {
            SceneManager.LoadScene(gameplaySceneName);
        }
    }

    public void OnClickContinueOrLoad()
    {
        if (saveSystem == null || !saveSystem.HasSaveFile() || string.IsNullOrEmpty(gameplaySceneName))
        {
            RefreshContinueButton();
            return;
        }

        Time.timeScale = 1f;

        if (LevelLoadingScreen.Instance != null)
        {
            LevelLoadingScreen.Instance.LoadLevel(gameplaySceneName);
        }
        else
        {
            SceneManager.LoadScene(gameplaySceneName);
        }
    }

    public void OnClickStartNewGame()
    {
        if (string.IsNullOrEmpty(gameplaySceneName)) return;

        if (saveSystem != null && !saveSystem.HasSaveFile())
        {
            saveSystem.SaveGame();
        }

        Time.timeScale = 1f;

        if (LevelLoadingScreen.Instance != null)
        {
            LevelLoadingScreen.Instance.LoadLevel(gameplaySceneName);
        }
        else
        {
            SceneManager.LoadScene(gameplaySceneName);
        }
    }
}