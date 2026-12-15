using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// UI SCRIPT. The "you win" screen. Builds its own Canvas, no scene setup: WinScreen.Show().
// Freezes the player's input (GameManager.CutsceneActive) and waits for Enter, then goes back to the main menu
// and clears everything that normally survives scene loads (same as Quit to Menu in the pause menu).
//
// Look: a dark backdrop with a warm golden glow, drifting embers, a small "VICTORY" line, the title in the game's
// gothic font, a gold divider that draws outward from a diamond, and a softly pulsing hint. Everything fades in one
// after another. All of it is made in code (the glow and embers are generated soft circles), so there is nothing to
// hook up. The two fonts are copies of the main menu's fonts in Resources/Fonts; without them the default font is used.
public class WinScreen : MonoBehaviour
{
    public const string MainMenuScene = "MainMenu";

    static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
    static readonly Color GoldDim = new Color(0.85f, 0.65f, 0.25f);

    // when each part appears (seconds after Show) and how long its fade takes
    const float BackdropFade = 1.2f;
    const float KickerAt = 1.0f, KickerFade = 1.0f;
    const float TitleAt = 1.6f, TitleFade = 1.4f;
    const float DividerAt = 2.6f, DividerSeconds = 1.2f;
    const float HintAt = 3.6f, HintFade = 1.0f;

    static WinScreen current;
    static Sprite softCircle;
    static TMP_FontAsset titleFont, bodyFont;

    float shownAt;
    bool leaving;

    CanvasGroup backdrop, kicker, title, hint, divider;
    RectTransform titleRect, glowRect, leftLine, rightLine, diamond;
    TextMeshProUGUI titleText;
    Image glow;
    readonly List<Mote> motes = new List<Mote>();

    class Mote
    {
        public RectTransform rect;
        public Image image;
        public float speed, sway, swayRate, phase, baseAlpha, x;
    }

    public static void Show(string title = "You've escaped the ogre's cave!", float titleSize = 90f,
                            string hint = "Press Enter to return to the main menu", float hintSize = 44f)
    {
        if (current != null) return;

        GameManager.CutsceneActive = true;   // blocks player input and the pause menu
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        AudioManager.Play("VictoryChime");

        LoadFonts();
        if (softCircle == null) softCircle = MakeSoftCircle();

        var go = new GameObject("WinScreen");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;   // above the HUD and death screen, below the GameManager fade (100)
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);   // the default 800x600 makes big text overflow

        var ws = go.AddComponent<WinScreen>();
        ws.shownAt = Time.unscaledTime;
        current = ws;
        ws.Build(go.transform, title, titleSize, hint, hintSize);
    }

    void Build(Transform root, string titleString, float titleSize, string hintString, float hintSize)
    {
        // backdrop: nearly black, with a warm glow behind the title
        RectTransform dimRt = NewChild("Dim", root);
        Image dim = dimRt.gameObject.AddComponent<Image>();
        dim.color = new Color(0.03f, 0.02f, 0.02f, 0.9f);
        dim.raycastTarget = false;
        Stretch(dimRt);
        backdrop = dimRt.gameObject.AddComponent<CanvasGroup>();

        glowRect = NewChild("Glow", dimRt);
        glow = glowRect.gameObject.AddComponent<Image>();
        glow.sprite = softCircle;
        glow.color = new Color(1f, 0.62f, 0.18f, 0.28f);
        glow.raycastTarget = false;
        SetCentered(glowRect, new Vector2(0.5f, 0.55f), new Vector2(1500f, 800f));

        // embers drifting up
        for (int i = 0; i < 36; i++) motes.Add(MakeMote(dimRt));

        // "VICTORY"
        TextMeshProUGUI kick = NewText(root, "Kicker", "VICTORY", 38f, GoldDim, new Vector2(0.5f, 0.69f), bodyFont, 220f);
        kick.characterSpacing = 28f;
        kicker = kick.gameObject.AddComponent<CanvasGroup>();

        // the title
        titleText = NewText(root, "Title", titleString, titleSize, Gold, new Vector2(0.5f, 0.57f), titleFont, 220f);
        titleText.outlineWidth = 0.18f;
        titleText.outlineColor = new Color32(60, 25, 0, 255);
        titleRect = titleText.rectTransform;
        title = titleText.gameObject.AddComponent<CanvasGroup>();

        // divider: two thin lines growing outward from a diamond
        RectTransform divRt = NewChild("Divider", root);
        SetCentered(divRt, new Vector2(0.5f, 0.455f), new Vector2(900f, 20f));
        divider = divRt.gameObject.AddComponent<CanvasGroup>();
        leftLine = MakeLine(divRt, true);
        rightLine = MakeLine(divRt, false);
        diamond = NewChild("Diamond", divRt);
        Image d = diamond.gameObject.AddComponent<Image>();
        d.color = Gold;
        d.raycastTarget = false;
        diamond.sizeDelta = new Vector2(16f, 16f);
        diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);

        // the hint
        TextMeshProUGUI h = NewText(root, "Hint", hintString, hintSize, new Color(0.88f, 0.84f, 0.76f), new Vector2(0.5f, 0.34f), bodyFont, 200f);
        hint = h.gameObject.AddComponent<CanvasGroup>();

        backdrop.alpha = kicker.alpha = title.alpha = divider.alpha = hint.alpha = 0f;
        leftLine.sizeDelta = rightLine.sizeDelta = new Vector2(0f, 2f);
    }

    void OnDestroy()
    {
        if (current == this) current = null;
    }

    void Update()
    {
        float t = Time.unscaledTime - shownAt;

        backdrop.alpha = Mathf.Clamp01(t / BackdropFade);
        kicker.alpha = Ramp(t, KickerAt, KickerFade);
        title.alpha = Ramp(t, TitleAt, TitleFade);

        // the title settles in: starts slightly large with wide letter spacing, ends at normal size
        float tk = Ease(Ramp(t, TitleAt, TitleFade + 0.6f));
        titleRect.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, tk);
        titleText.characterSpacing = Mathf.Lerp(14f, 0f, tk);

        // the divider draws outward from the middle
        divider.alpha = Ramp(t, DividerAt, 0.4f);
        float dk = Ease(Ramp(t, DividerAt, DividerSeconds));
        leftLine.sizeDelta = rightLine.sizeDelta = new Vector2(380f * dk, 2f);
        leftLine.anchoredPosition = new Vector2(-14f - 190f * dk, 0f);
        rightLine.anchoredPosition = new Vector2(14f + 190f * dk, 0f);
        diamond.localScale = Vector3.one * Mathf.Lerp(0f, 1f, Ease(Ramp(t, DividerAt, 0.6f)));

        // the hint fades in, then pulses gently
        float pulse = 0.75f + 0.25f * Mathf.Sin(t * 2.2f);
        hint.alpha = Ramp(t, HintAt, HintFade) * (t > HintAt + HintFade ? pulse : 1f);

        // the glow breathes
        glow.color = new Color(1f, 0.62f, 0.18f, 0.24f + 0.06f * Mathf.Sin(t * 0.9f));
        glowRect.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(t * 0.6f));

        UpdateMotes(t);

        if (leaving || t < HintAt + 0.5f) return;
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

    // ---------- embers ----------

    Mote MakeMote(Transform parent)
    {
        var m = new Mote();
        m.rect = NewChild("Ember", parent);
        m.image = m.rect.gameObject.AddComponent<Image>();
        m.image.sprite = softCircle;
        m.image.raycastTarget = false;
        m.rect.anchorMin = m.rect.anchorMax = Vector2.zero;   // positioned in reference-resolution pixels from the bottom left
        float size = Random.Range(6f, 20f);
        m.rect.sizeDelta = new Vector2(size, size);
        m.x = Random.Range(0f, 1920f);
        m.speed = Random.Range(25f, 70f);
        m.sway = Random.Range(10f, 40f);
        m.swayRate = Random.Range(0.4f, 1.1f);
        m.phase = Random.Range(0f, 100f);
        m.baseAlpha = Random.Range(0.25f, 0.7f);
        m.image.color = Color.Lerp(new Color(1f, 0.55f, 0.15f), new Color(1f, 0.85f, 0.4f), Random.value);
        return m;
    }

    void UpdateMotes(float t)
    {
        foreach (Mote m in motes)
        {
            // rise and wrap round to the bottom; start at a random height so the screen is already full
            float y = Mathf.Repeat(m.phase * 53f + t * m.speed, 1180f) - 50f;
            float x = m.x + Mathf.Sin(t * m.swayRate + m.phase) * m.sway;
            m.rect.anchoredPosition = new Vector2(x, y);
            float edge = Mathf.Clamp01(Mathf.Min(y + 50f, 1130f - y) / 250f);   // fade near the top and bottom
            float twinkle = 0.7f + 0.3f * Mathf.Sin(t * 2f + m.phase * 3f);
            Color c = m.image.color;
            c.a = m.baseAlpha * edge * twinkle;
            m.image.color = c;
        }
    }

    // ---------- helpers ----------

    static float Ramp(float t, float start, float duration) => Mathf.Clamp01((t - start) / duration);
    static float Ease(float k) => k * k * (3f - 2f * k);

    RectTransform MakeLine(Transform parent, bool left)
    {
        RectTransform rt = NewChild(left ? "LineLeft" : "LineRight", parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = Gold;
        img.raycastTarget = false;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        return rt;
    }

    static void LoadFonts()
    {
        if (titleFont == null)
        {
            Font f = Resources.Load<Font>("Fonts/PirataOne-Regular");
            if (f != null) titleFont = TMP_FontAsset.CreateFontAsset(f);
        }
        if (bodyFont == null)
        {
            Font f = Resources.Load<Font>("Fonts/EagleLake-Regular");
            if (f != null) bodyFont = TMP_FontAsset.CreateFontAsset(f);
        }
    }

    // a white circle with a soft edge, tinted through Image.color
    static Sprite MakeSoftCircle()
    {
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - d);
                a *= a;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    static TextMeshProUGUI NewText(Transform parent, string name, string text, float size, Color color, Vector2 anchor,
                                   TMP_FontAsset font, float height)
    {
        RectTransform rt = NewChild(name, parent);
        rt.anchorMin = new Vector2(0.05f, anchor.y);   // stretches across 90% of the screen, so the text always fits
        rt.anchorMax = new Vector2(0.95f, anchor.y);
        rt.sizeDelta = new Vector2(0f, height);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.enableAutoSizing = true;   // shrinks to fit instead of running off the screen
        tmp.fontSizeMin = 20f;
        tmp.fontSizeMax = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void SetCentered(RectTransform rt, Vector2 anchor, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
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
