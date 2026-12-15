using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LevelLoadingScreen : MonoBehaviour
{
    public static LevelLoadingScreen Instance { get; private set; }

    [Header("Loading UI")]
    [Tooltip("Root panel or Canvas for the loading screen")]
    public GameObject loadingScreenRoot;

    [Tooltip("Optional progress bar Slider or Fill Image")]
    public Slider progressSlider;

    [Tooltip("Minimum seconds to keep the loading screen visible so quick loads don't flicker")]
    public float minimumDisplayTime = 0.5f;

    private bool isLoading;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (loadingScreenRoot != null)
        {
            loadingScreenRoot.SetActive(false);
        }
    }

    public void LoadLevel(string sceneName)
    {
        if (isLoading || string.IsNullOrWhiteSpace(sceneName)) return;
        StartCoroutine(LoadLevelRoutine(sceneName));
    }

    private IEnumerator LoadLevelRoutine(string sceneName)
    {
        isLoading = true;
        Time.timeScale = 1f;

        if (loadingScreenRoot != null)
        {
            loadingScreenRoot.SetActive(true);
        }

        if (progressSlider != null)
        {
            progressSlider.value = 0f;
        }

        float startTime = Time.unscaledTime;
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        operation.allowSceneActivation = false;

        while (!operation.isDone)
        {
            // Unity async load progress caps around 0.9f until scene activation
            float normalizedProgress = Mathf.Clamp01(operation.progress / 0.9f);

            if (progressSlider != null)
            {
                progressSlider.value = normalizedProgress;
            }

            bool minTimeElapsed = (Time.unscaledTime - startTime) >= minimumDisplayTime;

            if (operation.progress >= 0.9f && minTimeElapsed)
            {
                if (progressSlider != null)
                {
                    progressSlider.value = 1f;
                }

                operation.allowSceneActivation = true;
            }

            yield return null;
        }

        if (loadingScreenRoot != null)
        {
            loadingScreenRoot.SetActive(false);
        }

        isLoading = false;
    }
}