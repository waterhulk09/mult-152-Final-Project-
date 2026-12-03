using UnityEngine;

public class PlayerCameraManager : MonoBehaviour
{
    [Header("Camera")]
    public GameObject thirdPersonCamera;

    [Header("Cursor")]
    public bool lockCursorOnStart = true;

    private void Start()
    {
        if (lockCursorOnStart)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        if (thirdPersonCamera != null)
        {
            thirdPersonCamera.SetActive(true);
        }
    }

    public bool IsThirdPerson()
    {
        return true;
    }
}