using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// (CHRIS)
// - Esc pauses and unpauses
// - frees the mouse, since first person keeps it locked and hidden
public class PauseMenu : MonoBehaviour
{
    public GameObject pausePanel;
    public string mainMenuScene = "MainMenu";

    public static bool Paused { get; private set; }   // player scripts check this to ignore input

    bool paused;

    void Start()
    {
        Resume();
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.escapeKey.wasPressedThisFrame && !GameManager.PlayerDead && !GameManager.Loading && !GameManager.CutsceneActive)
        {
            if (paused) Resume(); else Pause();
        }
    }

    public void Pause()
    {
        paused = true;
        Paused = true;
        if (pausePanel != null) pausePanel.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Resume()
    {
        paused = false;
        Paused = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void QuitToMenu()
    {
        Paused = false;
        Time.timeScale = 1f;   // unfreeze or the menu loads frozen
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(mainMenuScene);
        if (GameManager.Instance != null) GameManager.Instance.ShutDown();   // don't carry the player/HUD/manager into the menu
    }
}