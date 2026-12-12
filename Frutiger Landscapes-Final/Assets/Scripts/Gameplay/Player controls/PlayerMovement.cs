using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 3f;
    public float runSpeed = 6f;
    public float rotationSpeed = 15f;

    [Header("References")]
    [Tooltip("Assign your 3rd-person camera transform. Falls back to Camera.main if left empty.")]
    public Transform cameraTransform;

    [Header("Input Actions")]
    public InputActionReference moveAction;
    public InputActionReference sprintAction;

    private Rigidbody rb;
    private Vector2 moveInput;
    private bool isSprinting;

    private Animator animator;
    [SerializeField] private float animationDampTime = 0.1f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    void OnEnable()
    {
        moveAction?.action?.Enable();
        sprintAction?.action?.Enable();
    }

    void OnDisable()
    {
        moveAction?.action?.Disable();
        sprintAction?.action?.Disable();
    }

    void Update()
    {
        if (moveAction != null && moveAction.action != null)
        {
            moveInput = moveAction.action.ReadValue<Vector2>();
        }

        if (sprintAction != null && sprintAction.action != null)
        {
            isSprinting = sprintAction.action.IsPressed();
        }

        if (animator != null)
        {
            float inputMagnitude = moveInput.magnitude;
            float targetAnimationSpeed = 0f;

            if (inputMagnitude > 0.05f)
            {
                targetAnimationSpeed = isSprinting ? 1.0f : 0.5f;
            }

            animator.SetFloat("Speed", targetAnimationSpeed, animationDampTime, Time.deltaTime);
        }
    }

    void FixedUpdate()
    {
        Transform activeCam = cameraTransform != null
            ? cameraTransform
            : (Camera.main != null ? Camera.main.transform : null);

        Vector3 forward = activeCam != null ? activeCam.forward : Vector3.forward;
        Vector3 right = activeCam != null ? activeCam.right : Vector3.right;

        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 moveDirection = (forward * moveInput.y + right * moveInput.x);
        if (moveDirection.sqrMagnitude > 1f)
        {
            moveDirection.Normalize();
        }

        float currentSpeed = isSprinting ? runSpeed : walkSpeed;

        Vector3 targetVelocity = moveDirection * currentSpeed;
        targetVelocity.y = rb.linearVelocity.y;
        rb.linearVelocity = targetVelocity;

        if (moveDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime));
        }
    }
}