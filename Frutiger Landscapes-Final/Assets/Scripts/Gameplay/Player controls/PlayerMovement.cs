using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 3f;
    public float runSpeed = 6f;
    public float rotationSpeed = 15f;

    [Header("Run Toggle")]
    [Tooltip("If true, pressing Sprint toggles running on/off. If false, holding Sprint runs.")]
    public bool toggleRunMode = false;
    [Tooltip("If true when Toggle Run Mode is enabled, stopping movement turns running back off.")]
    public bool resetToggleWhenStopped = false;

    [Header("References")]
    [Tooltip("Assign your 3rd-person camera transform. Falls back to Camera.main if left empty.")]
    public Transform cameraTransform;

    [Header("Input Actions")]
    public InputActionReference moveAction;
    public InputActionReference sprintAction;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 0.8f;
    [SerializeField] [Range(0f, 0.25f)] private float pitchRandomness = 0.06f;
    [SerializeField] private float walkStepInterval = 0.48f;
    [SerializeField] private float runStepInterval = 0.30f;
    [SerializeField] private AudioClip walkStepSound;
    [SerializeField] private AudioClip runStepSound;

    private Rigidbody rb;
    private Vector2 moveInput;
    private bool isSprinting;
    private bool runToggledOn;
    private float stepTimer;

    private Animator animator;
    [SerializeField] private float animationDampTime = 0.1f;

    public bool IsRunningActive => isSprinting;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponent<Animator>();

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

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
        moveInput = Vector2.zero;
        isSprinting = false;
        runToggledOn = false;
        stepTimer = 0f;

        moveAction?.action?.Disable();
        sprintAction?.action?.Disable();
    }

    void Update()
    {
        if (moveAction != null && moveAction.action != null)
        {
            moveInput = moveAction.action.ReadValue<Vector2>();
        }

        bool hasMoveInput = moveInput.magnitude > 0.05f;

        if (sprintAction != null && sprintAction.action != null)
        {
            if (toggleRunMode)
            {
                if (sprintAction.action.WasPressedThisFrame())
                {
                    runToggledOn = !runToggledOn;
                }

                if (resetToggleWhenStopped && !hasMoveInput)
                {
                    runToggledOn = false;
                }

                isSprinting = runToggledOn;
            }
            else
            {
                runToggledOn = false;
                isSprinting = sprintAction.action.IsPressed();
            }
        }

        if (animator != null)
        {
            float targetAnimationSpeed = 0f;

            if (hasMoveInput)
            {
                targetAnimationSpeed = isSprinting ? 1.0f : 0.5f;
            }

            animator.SetFloat("Speed", targetAnimationSpeed, animationDampTime, Time.deltaTime);
        }

        HandleFootsteps(hasMoveInput);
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

    private void HandleFootsteps(bool hasMoveInput)
    {
        if (!hasMoveInput)
        {
            stepTimer = 0f;
            return;
        }

        float interval = isSprinting ? runStepInterval : walkStepInterval;
        stepTimer -= Time.deltaTime;

        if (stepTimer <= 0f)
        {
            stepTimer = Mathf.Max(0.05f, interval);
            AudioClip clip = isSprinting && runStepSound != null ? runStepSound : walkStepSound;
            PlayFootstep(clip);
        }
    }

    private void PlayFootstep(AudioClip clip)
    {
        if (clip == null) return;

        if (audioSource != null)
        {
            float originalPitch = audioSource.pitch;
            audioSource.pitch = 1f + Random.Range(-pitchRandomness, pitchRandomness);
            audioSource.PlayOneShot(clip, sfxVolume);
            audioSource.pitch = originalPitch;
        }
        else
        {
            AudioSource.PlayClipAtPoint(clip, transform.position, sfxVolume);
        }
    }
}
