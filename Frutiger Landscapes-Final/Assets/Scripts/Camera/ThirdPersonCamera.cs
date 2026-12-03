using UnityEngine;
using UnityEngine.InputSystem;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("References")]
    public Transform target;
    public InputActionReference lookAction;

    [Header("Camera Settings")]
    public float rotationSpeed = 120f;
    public float lookAtHeight = 1.5f;
    public Vector3 offset = new Vector3(0f, 3f, -6f);

    [Header("Pitch Limits")]
    public float minPitch = -30f;
    public float maxPitch = 60f;

    [Header("Collision")]
    public LayerMask wallLayers = ~0;
    public float sphereRadius = 0.25f;
    public float minDistance = 0.6f;

    private float currentYaw;
    private float currentPitch = 20f;

    private void OnEnable()
    {
        if (lookAction != null && lookAction.action != null)
        {
            lookAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (lookAction != null && lookAction.action != null)
        {
            lookAction.action.Disable();
        }
    }

    private void Start()
    {
        if (target != null)
        {
            currentYaw = target.eulerAngles.y;
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector2 lookInput = (lookAction != null && lookAction.action != null)
            ? lookAction.action.ReadValue<Vector2>()
            : Vector2.zero;

        currentYaw += lookInput.x * rotationSpeed * Time.deltaTime;
        currentPitch -= lookInput.y * rotationSpeed * Time.deltaTime;
        currentPitch = Mathf.Clamp(currentPitch, minPitch, maxPitch);

        Quaternion rotation = Quaternion.Euler(currentPitch, currentYaw, 0f);
        Vector3 rotatedOffset = rotation * offset;

        Vector3 pivot = target.position + Vector3.up * lookAtHeight;
        Vector3 desiredPosition = target.position + rotatedOffset;
        Vector3 direction = desiredPosition - pivot;
        float maxDistance = direction.magnitude;

        if (maxDistance > 0.001f && Physics.SphereCast(
                pivot,
                sphereRadius,
                direction.normalized,
                out RaycastHit hit,
                maxDistance,
                wallLayers,
                QueryTriggerInteraction.Ignore))
        {
            float safeDistance = Mathf.Clamp(hit.distance - 0.1f, minDistance, maxDistance);
            transform.position = pivot + direction.normalized * safeDistance;
        }
        else
        {
            transform.position = desiredPosition;
        }

        transform.LookAt(pivot);
    }
}