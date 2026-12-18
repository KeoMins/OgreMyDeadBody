using System.Collections;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// (CHRIS)
// - sticks around between scenes, holds the player's stats/items and the fade
// - every level scene has one so you can play any level on its own
// - only the first one exists and extras delete themselves
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // player scripts check this so they ignore input while paused or dead
    public static bool PlayerDead { get; private set; }
    public static bool CutsceneActive;   // set by GateCutscene while the camera is flying around
    public static bool InputBlocked => PlayerDead || PauseMenu.Paused || CutsceneActive;

    public Key respawnKey = Key.R;

    // player stats
    public int maxHealth = 100;
    public int currentHealth = 100;
    public int swordLevel = 1;
    public bool hasFlashlight;
    public bool hasTorch;

    // image fade
    public Image fadeImage;
    public float fadeSeconds = 0.75f;

    public static bool Loading { get; private set; }   // true from the start of a fade-out until the fade-in ends

    Health playerHealth;
    GameObject deathScreen;

    void Awake()
    {
        // a level scene already has its own copy (only one may exist)
        if (Instance != null && Instance != this)
        {
            gameObject.SetActive(false);   // so Start() never runs on the extra copy
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // the fade has to draw on top of the pause and death screens
        if (fadeImage != null) fadeImage.canvas.rootCanvas.sortingOrder = 100;
        BuildDeathScreen();
    }

    void Update()
    {
        // the player persists between scenes, so we only have to find it once
        if (playerHealth == null) HookPlayer();

        if (PlayerDead && !Loading)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb[respawnKey].wasPressedThisFrame) ReloadCurrentScene();
        }
    }

    void HookPlayer()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return;
        playerHealth = player.GetComponent<Health>();
        if (playerHealth == null) return;

        playerHealth.OnDeath.AddListener(OnPlayerDied);
        if (playerHealth.IsDead) OnPlayerDied();
    }

    void OnPlayerDied()
    {
        PlayerDead = true;
        Time.timeScale = 0f;   // freezes the skeletons and everything else
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        deathScreen.SetActive(true);
    }

    void BuildDeathScreen()
    {
        deathScreen = new GameObject("DeathScreen");
        deathScreen.transform.SetParent(transform, false);

        Canvas canvas = deathScreen.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        deathScreen.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        Image dim = NewChild("Dim", deathScreen.transform).gameObject.AddComponent<Image>();
        dim.color = new Color(0.25f, 0f, 0f, 0.65f);
        dim.raycastTarget = false;
        Stretch(dim.rectTransform);

        NewText("Title", "You Died", 96, new Color(0.8f, 0.1f, 0.1f), new Vector2(0.5f, 0.55f));
        NewText("Hint", "Press " + respawnKey + " to respawn", 40, Color.white, new Vector2(0.5f, 0.42f));

        deathScreen.SetActive(false);
    }

    void NewText(string name, string text, float size, Color color, Vector2 anchor)
    {
        RectTransform rt = NewChild(name, deathScreen.transform);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = new Vector2(1200f, 150f);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
    }

    static RectTransform NewChild(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    void Start()
    {
        // - only fades in on the first scene
        // - Start never runs again after that, LoadRoutine does the rest
        StartCoroutine(Fade(1f, 0f));
    }

    public void LoadScene(string sceneName)
    {
        if (Loading) return;
        StartCoroutine(LoadRoutine(sceneName, null));
    }

    // death and checkpoints: reloads this scene (mobs respawn, the PlayerSpawnPoint puts the player back)
    public void ReloadCurrentScene()
    {
        if (Loading) return;
        StartCoroutine(LoadRoutine(SceneManager.GetActiveScene().name, () =>
        {
            // runs while the screen is black
            currentHealth = maxHealth;
            PlayerDead = false;
            deathScreen.SetActive(false);
            if (playerHealth != null) playerHealth.Revive();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }));
    }

    IEnumerator LoadRoutine(string sceneName, Action whileBlack)
    {
        Loading = true;

        if(whileBlack == null) AudioManager.Play("Transition", 0.7f);

        if (fadeImage != null) fadeImage.raycastTarget = true;   // block clicks while fading

        yield return Fade(0f, 1f);   // the world stays frozen if we came from a pause or death
        whileBlack?.Invoke();
        // if the player died during a normal scene change, stay frozen under the death screen
        Time.timeScale = (PlayerDead && whileBlack == null) ? 0f : 1f;

        SceneManager.LoadScene(sceneName);
        yield return null;   // let the new scene wake up
        yield return null;

        yield return Fade(1f, 0f);
        Loading = false;
    }

    // used by Quit to Menu: removes everything that normally survives scene loads,
    // so the next Play starts clean
    public void ShutDown()
    {
        PlayerDead = false;
        Loading = false;
        Time.timeScale = 1f;

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) Destroy(player);
        HealthBarHUD hud = FindFirstObjectByType<HealthBarHUD>();
        if (hud != null) Destroy(hud.gameObject);

        Instance = null;
        Destroy(gameObject);
    }

    // unscaled time so the fade still runs while paused
    IEnumerator Fade(float from, float to)
    {
        if (fadeImage == null) yield break;

        float t = 0f;
        Color c = fadeImage.color;

        while (t < fadeSeconds)
        {
            // a big scene load makes the first frames very long, so cap each step or the fade-in gets skipped
            t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            c.a = Mathf.Lerp(from, to, t / fadeSeconds);
            fadeImage.color = c;
            yield return null;
        }

        c.a = to;
        fadeImage.color = c;
        fadeImage.raycastTarget = to > 0.5f;
    }
}