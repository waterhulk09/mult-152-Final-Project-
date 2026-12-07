using System;
using System.Reflection;
using UnityEngine;

public class DeathByCollision : MonoBehaviour
{
    [Header("Hazard Detection")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool detectCollisions = true;
    [SerializeField] private bool detectTriggers = true;
    [SerializeField] private float minImpactSpeed = 0f;

    [Header("Death & Respawn")]
    [SerializeField] private bool autoRespawn = true;
    [SerializeField] private bool notifyGameManager = false;
    [SerializeField] private bool destroyHazardOnHit = false;

    [Header("Optional Feedback")]
    [SerializeField] private GameObject deathEffectPrefab;
    [SerializeField] private AudioClip deathSound;

    private bool hasTriggeredDeath;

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

        if (notifyGameManager)
        {
            NotifyGameManagerLose();
        }

        if (autoRespawn && PlayerRespawn.Instance != null)
        {
            PlayerRespawn.Instance.Respawn();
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
        object gm = TryGetSingletonOrInstance("GameManager") ?? FindAnyObjectByType<MonoBehaviour>();

        string[] loseMethods = { "TriggerLose", "GameOver", "LoseGame", "ShowLoseScreen", "PlayerDied", "OnPlayerDeath" };
        foreach (string methodName in loseMethods)
        {
            if (TryInvokeMethod(gm, methodName))
                return;
        }
    }

    private static object TryGetSingletonOrInstance(string typeName)
    {
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = asm.GetType(typeName);
            if (t == null) continue;

            PropertyInfo instProp = t.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (instProp != null) return instProp.GetValue(null);

            FieldInfo instField = t.GetField("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (instField != null) return instField.GetValue(null);

            return FindAnyObjectByType(t) as UnityEngine.Object;
        }
        return null;
    }

    private static bool TryInvokeMethod(object target, string methodName)
    {
        if (target == null) return false;
        MethodInfo method = target.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null,
            Type.EmptyTypes,
            null
        );

        if (method != null)
        {
            method.Invoke(target, null);
            return true;
        }
        return false;
    }

    public void ResetTrap()
    {
        hasTriggeredDeath = false;
    }
}