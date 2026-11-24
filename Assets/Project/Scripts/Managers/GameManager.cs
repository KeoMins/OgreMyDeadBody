using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// (CHRIS)
// - sticks around between scenes, holds the player's stats/items and the fade
// - every level scene has one so you can play any level on its own
// - only the first one exists and extras delete themselves
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // player stats
    public int maxHealth = 100;
    public int currentHealth = 100;
    public int swordLevel = 1;
    public bool hasFlashlight;
    public bool hasTorch;

    // image fade
    public Image fadeImage;
    public float fadeSeconds = 0.75f;

    void Awake()
    {
        // a level scene already has its own copy (only one may exist)
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        // - only fades in on the first scene
        // - Start never runs again after that, LoadRoutine does the rest
        StartCoroutine(Fade(1f, 0f));
    }

    public void LoadScene(string sceneName)
    {
        StartCoroutine(LoadRoutine(sceneName));
    }

    // death and checkpoints: drop the player back at the start of this area
    public void ReloadCurrentScene()
    {
        currentHealth = maxHealth;
        LoadScene(SceneManager.GetActiveScene().name);
    }

    IEnumerator LoadRoutine(string sceneName)
    {
        Time.timeScale = 1f;            // unfreeze if we came from a pause
        fadeImage.raycastTarget = true; // block clicks while fading

        yield return Fade(0f, 1f);
        SceneManager.LoadScene(sceneName);
        yield return null;              // let the new scene wake up
        yield return Fade(1f, 0f);
    }

    // unscaled time so the fade still runs while paused
    IEnumerator Fade(float from, float to)
    {
        if (fadeImage == null) yield break;

        float t = 0f;
        Color c = fadeImage.color;

        while (t < fadeSeconds)
        {
            t += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(from, to, t / fadeSeconds);
            fadeImage.color = c;
            yield return null;
        }

        c.a = to;
        fadeImage.color = c;
        fadeImage.raycastTarget = to > 0.5f;
    }
}