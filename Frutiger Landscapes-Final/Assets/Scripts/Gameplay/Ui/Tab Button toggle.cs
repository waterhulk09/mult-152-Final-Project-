using UnityEngine;
using UnityEngine.InputSystem;

public class TabButtonToggle : MonoBehaviour
{
    [Header("UI Reference")]
    [SerializeField] private GameObject targetButtonObject;

    [Header("Options")]
    [SerializeField] private bool startHidden = true;

    private void Start()
    {
        if (targetButtonObject != null)
        {
            targetButtonObject.SetActive(!startHidden);
        }
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
        {
            ToggleButton();
        }
    }

    public void ToggleButton()
    {
        if (targetButtonObject == null) return;

        bool nextState = !targetButtonObject.activeSelf;
        targetButtonObject.SetActive(nextState);
    }

    public void SetButtonVisible(bool isVisible)
    {
        if (targetButtonObject != null)
        {
            targetButtonObject.SetActive(isVisible);
        }
    }
}