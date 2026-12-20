using UnityEngine;
using UnityEngine.Events;

public class Pickup : MonoBehaviour
{
    [Header("Quest Target")]
    [SerializeField] private string questTitle = "";
    [SerializeField] private int goalIndex = 0;
    [SerializeField] private string goalDescriptionKeyword = "";
    [SerializeField] private int amount = 1;

    [Header("Detection")]
    [SerializeField] private string playerTag = "Player";

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 1f;
    [SerializeField] [Range(0f, 0.25f)] private float pitchRandomness = 0.06f;
    [SerializeField] private AudioClip pickupSound;

    [Header("Optional Events")]
    public UnityEvent<int> onPickedUp;

    private bool pickedUp;

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (pickedUp || !other.CompareTag(playerTag)) return;
        pickedUp = true;

        Debug.Log("Picked up!");

        PlayPickupSound();

        QuestProgress progress = QuestProgress.Instance ?? FindAnyObjectByType<QuestProgress>();
        if (progress != null)
        {
            if (!string.IsNullOrEmpty(goalDescriptionKeyword) && string.IsNullOrEmpty(questTitle))
            {
                progress.AddProgressByDescription(goalDescriptionKeyword, amount);
            }
            else
            {
                progress.AddProgress(questTitle, goalIndex, amount);
            }
        }

        onPickedUp?.Invoke(amount);
        Destroy(gameObject);
    }

    private void PlayPickupSound()
    {
        if (pickupSound == null) return;

        // If an external AudioSource (e.g. on the Player or a manager) is assigned, use it with pitch variation.
        if (audioSource != null && audioSource.gameObject != gameObject)
        {
            float originalPitch = audioSource.pitch;
            audioSource.pitch = 1f + Random.Range(-pitchRandomness, pitchRandomness);
            audioSource.PlayOneShot(pickupSound, sfxVolume);
            audioSource.pitch = originalPitch;
        }
        else
        {
            // Safe fallback so the sound finishes playing after Destroy(gameObject).
            AudioSource.PlayClipAtPoint(pickupSound, transform.position, sfxVolume);
        }
    }
}

