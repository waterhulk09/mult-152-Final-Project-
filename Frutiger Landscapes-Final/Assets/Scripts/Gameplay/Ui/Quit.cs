using UnityEngine;
using UnityEngine.InputSystem;

public class QuitApplication : MonoBehaviour
{
    [Header("Optional Key Shortcut")]
    [SerializeField] private bool quitOnKeyPress = false;
    [SerializeField] private Key quitKey = Key.Escape;

    private void Update()
    {
        if (!quitOnKeyPress || Keyboard.current == null) return;

        if (Keyboard.current[quitKey].wasPressedThisFrame)
        {
            QuitGame();
        }
    }

    public void QuitGame()
    {
        Debug.Log("[QuitApplication] Exiting game.", this);

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
