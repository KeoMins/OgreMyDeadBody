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
        AudioManager.Play("MenuOpen");
        paused = true;
        Paused = true;
        if (pausePanel != null) pausePanel.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Resume()
    {
        // Start() calls Resume() to set the initial state, and that shouldn't make a noise
        if (paused) AudioManager.Play("MenuClose", 0.6f);
        paused = false;
        Paused = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void QuitToMenu()
    {
        AudioManager.Play("MenuClick", 0.8f);
        Paused = false;
        Time.timeScale = 1f;   // unfreeze or the menu loads frozen
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(mainMenuScene);
        if (GameManager.Instance != null) GameManager.Instance.ShutDown();   // don't carry the player/HUD/manager into the menu
    }
}