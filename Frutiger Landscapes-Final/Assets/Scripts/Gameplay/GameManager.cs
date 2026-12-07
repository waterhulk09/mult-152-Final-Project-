using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [Header("GM Settings")]
    public static GameManager Instance;
    public GameObject loseScreen;
    public SaveSystem saveSystem;

    [Header("Cursor & Pause Toggle")]
    [Tooltip("Unlock cursor and freeze time automatically when this scene starts (good for menus).")]
    public bool unlockOnStart = false;

    [Tooltip("Key to toggle cursor visibility/lock and pause/unpause gameplay.")]
    public Key toggleKey = Key.Tab;

    [Header("Optional Camera Pin")]
    [Tooltip("Optional: Drag your camera Transform here to pin its position while unlocked/paused.")]
    public Transform cameraToLock;

    public bool lockCameraRotationToo = true;

    private bool isCursorUnlocked;
    private Vector3 lockedCamPos;
    private Quaternion lockedCamRot;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (unlockOnStart)
        {
            UnlockCursorAndPause();
        }
        else
        {
            LockCursorAndResume();
        }
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
        {
            ToggleCursorAndPause();
        }
    }

    private void LateUpdate()
    {
        if (isCursorUnlocked && cameraToLock != null)
        {
            cameraToLock.position = lockedCamPos;
            if (lockCameraRotationToo)
            {
                cameraToLock.rotation = lockedCamRot;
            }
        }
    }

    public void ToggleCursorAndPause()
    {
        if (isCursorUnlocked)
        {
            LockCursorAndResume();
        }
        else
        {
            UnlockCursorAndPause();
        }
    }

    public void UnlockCursorAndPause()
    {
        CaptureCameraTransform();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
        isCursorUnlocked = true;
    }

    public void LockCursorAndResume()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Time.timeScale = 1f;
        isCursorUnlocked = false;
    }

    public void GameOver()
    {
        if (loseScreen != null)
        {
            loseScreen.SetActive(true);
        }

        CaptureCameraTransform();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
        isCursorUnlocked = true;
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        isCursorUnlocked = false;

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void SaveGame()
    {
        if (saveSystem != null)
        {
            saveSystem.SaveGame();
        }
    }

    public void LoadGame()
    {
        if (saveSystem != null)
        {
            saveSystem.LoadGame();
        }
    }

    public void DeleteSave()
    {
        if (saveSystem != null)
        {
            saveSystem.DeleteSave();
        }
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        isCursorUnlocked = false;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void CaptureCameraTransform()
    {
        if (cameraToLock != null)
        {
            lockedCamPos = cameraToLock.position;
            lockedCamRot = cameraToLock.rotation;
        }
    }
}