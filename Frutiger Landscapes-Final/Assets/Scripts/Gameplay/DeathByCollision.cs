using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class DeathByCollision : MonoBehaviour
{
    [Header("Hazard Detection")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool detectCollisions = true;
    [SerializeField] private bool detectTriggers = true;
    [SerializeField] private float minImpactSpeed = 0f;

    [Header("Death & Respawn")]
    [SerializeField] private bool autoRespawn = true;
    [SerializeField] private float rearmDelay = 0.5f;
    [SerializeField] private bool notifyGameManager = false;
    [SerializeField] private bool destroyHazardOnHit = false;

    [Header("Optional Feedback")]
    [SerializeField] private GameObject deathEffectPrefab;
    [SerializeField] private AudioClip deathSound;
    public UnityEvent onPlayerKilled;

    private bool hasTriggeredDeath;
    private Coroutine rearmRoutine;

    private void OnDisable()
    {
        if (rearmRoutine != null)
        {
            StopCoroutine(rearmRoutine);
            rearmRoutine = null;
        }
        hasTriggeredDeath = false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!detectCollisions || hasTriggeredDeath) return;

        if (minImpactSpeed > 0f && collision.relativeVelocity.magnitude < minImpactSpeed)
            return;

        if (collision.gameObject.CompareTag(playerTag))
        {
            TriggerDeath(collision.gameObject);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!detectTriggers || hasTriggeredDeath) return;

        if (other.CompareTag(playerTag))
        {
            TriggerDeath(other.gameObject);
        }
    }

    private void TriggerDeath(GameObject player)
    {
        hasTriggeredDeath = true;

        if (deathEffectPrefab != null)
        {
            Instantiate(deathEffectPrefab, player.transform.position, Quaternion.identity);
        }

        if (deathSound != null)
        {
            AudioSource.PlayClipAtPoint(deathSound, transform.position);
        }

        onPlayerKilled?.Invoke();

        if (notifyGameManager)
        {
            NotifyGameManagerLose();
        }

        if (autoRespawn && PlayerRespawn.Instance != null)
        {
            PlayerRespawn.Instance.Respawn();
            ScheduleRearm();
        }
        else if (!notifyGameManager)
        {
            player.SetActive(false);
        }

        if (destroyHazardOnHit)
        {
            Destroy(gameObject);
        }
    }

    private void NotifyGameManagerLose()
    {
        GameManager gm = FindAnyObjectByType<GameManager>(FindObjectsInactive.Exclude);
        if (gm == null) return;

        // Call whichever lose/game-over method your GameManager defines
        gm.SendMessage("GameOver", SendMessageOptions.DontRequireReceiver);
        gm.SendMessage("TriggerLose", SendMessageOptions.DontRequireReceiver);
        gm.SendMessage("LoseGame", SendMessageOptions.DontRequireReceiver);
        gm.SendMessage("ShowLoseScreen", SendMessageOptions.DontRequireReceiver);
        gm.SendMessage("PlayerDied", SendMessageOptions.DontRequireReceiver);
        gm.SendMessage("OnPlayerDeath", SendMessageOptions.DontRequireReceiver);
    }

    private void ScheduleRearm()
    {
        if (rearmRoutine != null)
        {
            StopCoroutine(rearmRoutine);
        }

        if (gameObject.activeInHierarchy && rearmDelay >= 0f)
        {
            rearmRoutine = StartCoroutine(RearmAfterDelay());
        }
    }

    private IEnumerator RearmAfterDelay()
    {
        if (rearmDelay > 0f)
        {
            yield return new WaitForSeconds(rearmDelay);
        }
        hasTriggeredDeath = false;
        rearmRoutine = null;
    }

    public void ResetTrap()
    {
        if (rearmRoutine != null)
        {
            StopCoroutine(rearmRoutine);
            rearmRoutine = null;
        }
        hasTriggeredDeath = false;
    }
}