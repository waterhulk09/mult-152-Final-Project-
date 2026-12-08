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

    [Header("Optional Events")]
    public UnityEvent<int> onPickedUp;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        Debug.Log("Picked up!");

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
}