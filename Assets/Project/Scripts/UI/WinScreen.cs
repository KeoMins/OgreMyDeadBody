using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// UI SCRIPT. The "you win" screen. Builds its own Canvas, no scene setup: WinScreen.Show().
// Freezes the player's input (GameManager.CutsceneActive) and waits for Enter, then goes back to the main menu
// and clears everything that normally survives scene loads (same as Quit to Menu in the pause menu).
public class WinScreen : MonoBehaviour
{
    public const string MainMenuScene = "MainMenu";
    const float FadeSeconds = 1.5f;

    static WinScreen current;

    CanvasGroup group;
    float shownAt;
    bool leaving;

    public static void Show(string title = "You've escaped the ogre's cave!", float titleSize = 90f,
                            string hint = "Press Enter to return to the main menu", float hintSize = 32f)
    {
        if (current != null) return;

        GameManager.CutsceneActive = true;   // blocks player input and the pause menu
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        AudioManager.Play("VictoryChime");

        var go = new GameObject("WinScreen");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;   // above the HUD and death screen, below the GameManager fade (100)
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);   // the default 800x600 makes big text overflow

        var ws = go.AddComponent<WinScreen>();
        ws.group = go.AddComponent<CanvasGroup>();
        ws.group.alpha = 0f;
        ws.shownAt = Time.unscaledTime;
        current = ws;

        Image dim = NewChild("Dim", go.transform).gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.8f);
        Stretch(dim.rectTransform);

        NewText(go.transform, "Title", title, titleSize, new Color(1f, 0.85f, 0.3f), new Vector2(0.5f, 0.55f));
        NewText(go.transform, "Hint", hint, hintSize, new Color(0.8f, 0.8f, 0.8f), new Vector2(0.5f, 0.4f));
    }

    void OnDestroy()
    {
        if (current == this) current = null;
    }

    void Update()
    {
        float t = (Time.unscaledTime - shownAt) / FadeSeconds;
        group.alpha = Mathf.Clamp01(t);

        if (leaving || t < 1f) return;
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            ReturnToMenu();
    }

    void ReturnToMenu()
    {
        leaving = true;
        GameManager.CutsceneActive = false;   // static, so it would still be set on the next Play
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(MainMenuScene);
        if (GameManager.Instance != null) GameManager.Instance.ShutDown();
    }

    static void NewText(Transform parent, string name, string text, float size, Color color, Vector2 anchor)
    {
        RectTransform rt = NewChild(name, parent);
        rt.anchorMin = new Vector2(0.05f, anchor.y);   // stretches across 90% of the screen, so the text always fits
        rt.anchorMax = new Vector2(0.95f, anchor.y);
        rt.sizeDelta = new Vector2(0f, 200f);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.enableAutoSizing = true;   // shrinks to fit instead of running off the screen
        tmp.fontSizeMin = 20f;
        tmp.fontSizeMax = size;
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
}
