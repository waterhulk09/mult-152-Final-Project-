using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SaveFileMenuUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SaveSystem saveSystem;

    [Header("UI Display")]
    [SerializeField] private TMP_Text saveSummaryText;
    [SerializeField] private TMP_Text rawJsonPreviewText;
    [SerializeField] private TMP_Text statusFeedbackText;

    [Header("Buttons")]
    [SerializeField] private Button loadButton;
    [SerializeField] private Button deleteButton;
    [SerializeField] private GameObject rawJsonPanel;

    private bool armedForDelete;

    private void Awake()
    {
        if (saveSystem == null)
        {
            saveSystem = FindAnyObjectByType<SaveSystem>();
        }
    }

    private void OnEnable()
    {
        armedForDelete = false;
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (saveSystem == null)
        {
            saveSystem = FindAnyObjectByType<SaveSystem>();
        }

        bool exists = saveSystem != null && saveSystem.HasSaveFile();

        if (saveSummaryText != null)
        {
            saveSummaryText.text = exists
                ? saveSystem.GetSaveSummaryText()
                : "Save Slot: Empty\nNo save file found.";
        }

        if (rawJsonPreviewText != null)
        {
            rawJsonPreviewText.text = exists
                ? saveSystem.GetRawSaveJson()
                : "{}";
        }

        if (loadButton != null)
        {
            loadButton.interactable = exists;
        }

        if (deleteButton != null)
        {
            deleteButton.interactable = exists;
        }
    }

    public void OnClickLoadSave()
    {
        if (saveSystem == null || !saveSystem.HasSaveFile())
        {
            SetStatus("No save file to load.");
            RefreshUI();
            return;
        }

        Time.timeScale = 1f;
        saveSystem.LoadGame();
        SetStatus("Save loaded.");
        RefreshUI();
    }

    public void OnClickDeleteSave()
    {
        if (saveSystem == null || !saveSystem.HasSaveFile())
        {
            SetStatus("No save file to delete.");
            RefreshUI();
            return;
        }

        // Two-click guard so accidental clicks don't wipe progress immediately
        if (!armedForDelete)
        {
            armedForDelete = true;
            SetStatus("Click Delete again to confirm removal.");
            return;
        }

        saveSystem.DeleteSave();
        armedForDelete = false;
        SetStatus("Save file deleted.");
        RefreshUI();
    }

    public void OnClickToggleRawJson()
    {
        if (rawJsonPanel != null)
        {
            rawJsonPanel.SetActive(!rawJsonPanel.activeSelf);
            RefreshUI();
        }
    }

    private void SetStatus(string message)
    {
        if (statusFeedbackText != null)
        {
            statusFeedbackText.text = message;
        }
        else
        {
            Debug.Log(message);
        }
    }
}