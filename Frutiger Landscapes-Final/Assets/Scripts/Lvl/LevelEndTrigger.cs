using UnityEngine;

public class LevelEndTrigger : MonoBehaviour
{
    public SceneLoader sceneLoader;

    [Tooltip("Set to -1 to advance to the next build index, or set to 0 to jump straight to Main Menu.")]
    public int overrideSceneIndex = -1;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (sceneLoader == null)
            {
                Debug.LogWarning("LevelEndTrigger: SceneLoader reference is missing.", this);
                return;
            }

            if (overrideSceneIndex >= 0)
            {
                sceneLoader.LoadSceneByIndex(overrideSceneIndex);
            }
            else
            {
                sceneLoader.LoadNextScene();
            }
        }
    }
}