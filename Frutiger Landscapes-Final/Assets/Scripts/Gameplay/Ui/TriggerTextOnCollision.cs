using System.Collections;
using TMPro;
using UnityEngine;

public class TriggerTextOnCollision : MonoBehaviour
{
    [Header("Text & Display")]
    [SerializeField] private TMP_Text targetText;
    [SerializeField] [TextArea] private string message = "Interact or inspect here.";
    [SerializeField] private GameObject textRoot;
    [SerializeField] private float displayDuration = 3f;
    [SerializeField] private bool hideOnExit = true;
    [SerializeField] private bool triggerOnce = false;

    [Header("Detection")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool supportTriggers = true;
    [SerializeField] private bool supportCollisions = true;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 1f;
    [SerializeField] [Range(0f, 0.25f)] private float pitchRandomness = 0.06f;
    [SerializeField] private AudioClip triggerSound;

    private bool hasTriggered;
    private Coroutine hideRoutine;

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        SetTextVisible(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!supportTriggers) return;
        if (other.CompareTag(playerTag))
        {
            ShowMessage();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!supportTriggers || !hideOnExit) return;
        if (other.CompareTag(playerTag))
        {
            HideMessage();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!supportCollisions) return;
        if (collision.collider.CompareTag(playerTag))
        {
            ShowMessage();
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (!supportCollisions || !hideOnExit) return;
        if (collision.collider.CompareTag(playerTag))
        {
            HideMessage();
        }
    }

    public void ShowMessage()
    {
        if (triggerOnce && hasTriggered) return;
        hasTriggered = true;

        if (targetText != null)
        {
            targetText.text = message;
        }

        SetTextVisible(true);
        PlayTriggerSound();

        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        if (displayDuration > 0f && isActiveAndEnabled)
        {
            hideRoutine = StartCoroutine(HideAfterDelay());
        }
    }

    public void HideMessage()
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }

        SetTextVisible(false);
    }

    private void SetTextVisible(bool visible)
    {
        if (textRoot != null)
        {
            textRoot.SetActive(visible);
        }
        else if (targetText != null)
        {
            targetText.gameObject.SetActive(visible);
        }
    }

    private void PlayTriggerSound()
    {
        if (triggerSound == null) return;

        if (audioSource != null)
        {
            float originalPitch = audioSource.pitch;
            audioSource.pitch = 1f + Random.Range(-pitchRandomness, pitchRandomness);
            audioSource.PlayOneShot(triggerSound, sfxVolume);
            audioSource.pitch = originalPitch;
        }
        else
        {
            AudioSource.PlayClipAtPoint(triggerSound, transform.position, sfxVolume);
        }
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        HideMessage();
    }
}
