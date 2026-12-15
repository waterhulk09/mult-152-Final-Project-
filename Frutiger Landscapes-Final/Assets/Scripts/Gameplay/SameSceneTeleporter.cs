using UnityEngine;

public class SameSceneTeleporter : MonoBehaviour
{
    [Tooltip("Empty GameObject placed at the target spot in the same scene")]
    public Transform destinationPoint;

    [Tooltip("Optional delay or cooldown to prevent instant re-triggering")]
    public float cooldownSeconds = 0.5f;

    [Tooltip("Tag used on the player root object")]
    public string playerTag = "Player";

    private float nextAllowedTime;

    private void OnTriggerEnter(Collider other)
    {
        if (Time.time < nextAllowedTime) return;
        if (!other.CompareTag(playerTag) && other.GetComponentInParent<PlayerMovement>() == null) return;
        if (destinationPoint == null) return;

        Transform playerRoot = other.GetComponentInParent<PlayerMovement>() != null
            ? other.GetComponentInParent<PlayerMovement>().transform
            : other.transform.root;

        CharacterController cc = playerRoot.GetComponent<CharacterController>();
        Rigidbody rb = playerRoot.GetComponent<Rigidbody>();
        Animator anim = playerRoot.GetComponentInChildren<Animator>();

        if (cc != null)
        {
            cc.enabled = false;
            playerRoot.SetPositionAndRotation(destinationPoint.position, destinationPoint.rotation);
            cc.enabled = true;
        }
        else
        {
            playerRoot.SetPositionAndRotation(destinationPoint.position, destinationPoint.rotation);
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (anim != null)
        {
            anim.SetFloat("Speed", 0f);
        }

        nextAllowedTime = Time.time + cooldownSeconds;
    }
}