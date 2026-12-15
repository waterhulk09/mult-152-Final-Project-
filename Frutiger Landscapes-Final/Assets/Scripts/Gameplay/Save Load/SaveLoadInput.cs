using UnityEngine;
using UnityEngine.InputSystem;

public class SaveLoadInput : MonoBehaviour
{
    [SerializeField] private SaveSystem saveSystem;
    [SerializeField] private SaveFileMenuUI saveFileMenuUI;

    private InputAction saveAction;
    private InputAction loadAction;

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

        var actions = InputSystem.actions;
        if (actions != null)
        {
            saveAction = actions.FindAction("Player/Save", throwIfNotFound: false);
            loadAction = actions.FindAction("Player/Load", throwIfNotFound: false);
        }
    }

    private void OnEnable()
    {
        if (saveAction != null)
        {
            saveAction.performed += OnSavePerformed;
            saveAction.Enable();
        }

        if (loadAction != null)
        {
            loadAction.performed += OnLoadPerformed;
            loadAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (saveAction != null)
        {
            saveAction.performed -= OnSavePerformed;
            saveAction.Disable();
        }

        if (loadAction != null)
        {
            loadAction.performed -= OnLoadPerformed;
            loadAction.Disable();
        }
    }

    private void OnSavePerformed(InputAction.CallbackContext ctx)
    {
        Save();
    }

    private void OnLoadPerformed(InputAction.CallbackContext ctx)
    {
        Load();
    }

    public void Save()
    {
        if (saveSystem != null)
        {
            saveSystem.SaveGame();
        }

        RefreshSaveUI();
    }

    public void Load()
    {
        Time.timeScale = 1f;

        if (saveSystem != null)
        {
            saveSystem.LoadGame();
        }

        RefreshSaveUI();
    }

    private void RefreshSaveUI()
    {
        if (saveFileMenuUI != null && saveFileMenuUI.isActiveAndEnabled)
        {
            saveFileMenuUI.RefreshUI();
        }
    }
}