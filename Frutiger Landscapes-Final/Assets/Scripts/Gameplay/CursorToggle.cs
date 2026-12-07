using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CursorToggle : MonoBehaviour
{
    [Header("Cursor & Scene Settings")]
    [Tooltip("Unlock cursor and allow movement/camera immediately (good for menus).")]
    public bool unlockOnStart = false;

    [Tooltip("Key to toggle cursor, player movement, and camera lock.")]
    public Key toggleKey = Key.Tab;

    [Header("Gameplay Scripts / Components to Disable When Unlocked")]
    [Tooltip("Drag your player controller, movement script, camera look script, or PlayerInput components here.")]
    public List<Behaviour> componentsToDisable = new List<Behaviour>();

    [Header("Camera Position Lock")]
    [Tooltip("Optional: Drag your camera Transform here to pin its exact position while locked.")]
    public Transform cameraToLock;

    [Tooltip("Also lock camera rotation in addition to position when toggled.")]
    public bool lockCameraRotationToo = true;

    private bool isUnlocked;
    private Vector3 lockedCamPos;
    private Quaternion lockedCamRot;

    private void Start()
    {
        if (unlockOnStart)
        {
            SetGameplayPausedState(false);
        }
        else
        {
            SetGameplayPausedState(false);
        }
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current[toggleKey].wasPressedThisFrame)
        {
            SetGameplayPausedState(!isUnlocked);
        }
    }

    private void LateUpdate()
    {
        // Runs after camera/movement updates so the camera stays pinned while unlocked
        if (isUnlocked && cameraToLock != null)
        {
            cameraToLock.position = lockedCamPos;
            if (lockCameraRotationToo)
            {
                cameraToLock.rotation = lockedCamRot;
            }
        }
    }

    public void SetGameplayPausedState(bool pauseGameplay)
    {
        isUnlocked = pauseGameplay;

        if (isUnlocked)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (cameraToLock != null)
            {
                lockedCamPos = cameraToLock.position;
                lockedCamRot = cameraToLock.rotation;
            }

            SetManagedComponentsEnabled(false);
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            SetManagedComponentsEnabled(true);
        }
    }

    public void UnlockCursor()
    {
        SetGameplayPausedState(true);
    }

    public void LockCursor()
    {
        SetGameplayPausedState(false);
    }

    private void SetManagedComponentsEnabled(bool enabledState)
    {
        foreach (Behaviour comp in componentsToDisable)
        {
            if (comp != null)
            {
                comp.enabled = enabledState;
            }
        }
    }
}