using UnityEngine;
using UnityEngine.SceneManagement;

// (CHRIS)
// title screen, also unfreezes in case we got here from a pause
public class MainMenu : MonoBehaviour
{
    public string firstLevelScene = "StartRoom";
    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void PlayGame()
    {
        AudioManager.Play("MenuClick", 0.8f);
        SceneManager.LoadScene(firstLevelScene);
    }

    public void QuitGame()
    {
    #if UNITY_EDITOR
        // Application.Quit does nothing in the editor, so stop play mode instead
        UnityEditor.EditorApplication.isPlaying = false;
    #else
        Application.Quit();
    #endif
    }
}