using System.Collections;
using UnityEngine;

public class PlayerRespawn : MonoBehaviour
{
    public static PlayerRespawn Instance { get; private set; }

    [Header("Spawn Target")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Transform currentSpawnPoint;
    [SerializeField] private float respawnDelay = 0.25f;

    [Header("Optional Effects")]
    [SerializeField] private GameObject respawnEffectPrefab;
    [SerializeField] private AudioClip respawnSound;
    [SerializeField] private bool resetHazardsOnRespawn = true;

    private Vector3 fallbackPosition;
    private Quaternion fallbackRotation;
    private bool isRespawning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }
        }

        if (currentSpawnPoint != null)
        {
            fallbackPosition = currentSpawnPoint.position;
            fallbackRotation = currentSpawnPoint.rotation;
        }
        else if (playerTransform != null)
        {
            fallbackPosition = playerTransform.position;
            fallbackRotation = playerTransform.rotation;
        }
    }

    public void SetSpawnPoint(Transform newSpawnPoint)
    {
        if (newSpawnPoint == null) return;

        currentSpawnPoint = newSpawnPoint;
        fallbackPosition = newSpawnPoint.position;
        fallbackRotation = newSpawnPoint.rotation;
    }

    public void Respawn()
    {
        if (!isRespawning)
        {
            StartCoroutine(RespawnRoutine());
        }
    }

    public void RespawnImmediate()
    {
        if (playerTransform == null) return;

        if (!playerTransform.gameObject.activeSelf)
        {
            playerTransform.gameObject.SetActive(true);
        }

        Vector3 targetPos = currentSpawnPoint != null ? currentSpawnPoint.position : fallbackPosition;
        Quaternion targetRot = currentSpawnPoint != null ? currentSpawnPoint.rotation : fallbackRotation;

        CharacterController controller = playerTransform.GetComponent<CharacterController>();
        if (controller != null)
        {
            controller.enabled = false;
        }

        Rigidbody rb = playerTransform.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        playerTransform.SetPositionAndRotation(targetPos, targetRot);

        if (controller != null)
        {
            controller.enabled = true;
        }

        if (respawnEffectPrefab != null)
        {
            Instantiate(respawnEffectPrefab, targetPos, Quaternion.identity);
        }

        if (respawnSound != null)
        {
            AudioSource.PlayClipAtPoint(respawnSound, targetPos);
        }

        if (resetHazardsOnRespawn)
        {
            DeathByCollision[] traps = FindObjectsByType<DeathByCollision>();
            foreach (DeathByCollision trap in traps)
            {
                if (trap != null)
                {
                    trap.ResetTrap();
                }
            }
        }
    }

    private IEnumerator RespawnRoutine()
    {
        isRespawning = true;

        if (respawnDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(respawnDelay);
        }

        RespawnImmediate();
        isRespawning = false;
    }
}