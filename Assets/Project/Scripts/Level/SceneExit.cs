using UnityEngine;
using UnityEngine.SceneManagement;

// LEVEL SCRIPT (Keo). Goes on a trigger (Box Collider, Is Trigger ON). Loads the next scene when the player walks in.
// The scene must be in File > Build Profiles (Build Settings) scene list.
public class SceneExit : MonoBehaviour
{
    public string sceneName = "MobRoom";

    bool loading;

    // (CHRIS)
    void OnTriggerEnter(Collider other)
    {
        if (loading || !other.CompareTag("Player")) return;
        loading = true;

        // go through the GameManager so we get the fade
        // falls back to a straight load if there's no GameManager in the scene
        if (GameManager.Instance != null)
            GameManager.Instance.LoadScene(sceneName);
        else
            SceneManager.LoadScene(sceneName);
    }
}
