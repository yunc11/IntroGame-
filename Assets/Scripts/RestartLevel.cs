using UnityEngine;
using UnityEngine.SceneManagement;

public class RestartLevel : MonoBehaviour
{
    public void RestartCurrentScene()
    {
        Time.timeScale = 1f;
        Scene current = SceneManager.GetActiveScene();
        if (current.buildIndex < 0)
        {
            Debug.LogError($"RestartLevel: '{current.name}' is not in Build Settings. " +
                           "Add it via File > Build Settings > Add Open Scenes.");
            return;
        }
        SceneManager.LoadScene(current.buildIndex);
    }
}
