using TMPro;
using UnityEngine;
using UnityEngine.UI;

// UI SCRIPT. A boss health bar across the top of the screen. Builds its own Canvas, no scene setup.
// Create it with BossHealthBar.Create(health, "NAME"). It follows Health.OnHealthChanged.
// One bar; it slides down smoothly because the ogre loses its health a chunk at a time.
// It is not DontDestroyOnLoad, so it goes away with the scene.
public class BossHealthBar : MonoBehaviour
{
    Image fill;
    float shown = 1f;    // what the bar currently displays
    float target = 1f;   // where it is heading

    public static BossHealthBar Create(Health health, string bossName)
    {
        var go = new GameObject("BossHealthBar");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        go.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        var bar = go.AddComponent<BossHealthBar>();

        Image back = NewImage("Back", go.transform, new Color(0f, 0f, 0f, 0.7f));
        back.rectTransform.anchorMin = new Vector2(0.25f, 0.9f);
        back.rectTransform.anchorMax = new Vector2(0.75f, 0.93f);
        back.rectTransform.offsetMin = back.rectTransform.offsetMax = Vector2.zero;

        bar.fill = NewImage("Fill", back.transform, new Color(0.7f, 0.08f, 0.08f, 1f));
        bar.fill.rectTransform.anchorMin = Vector2.zero;
        bar.fill.rectTransform.anchorMax = Vector2.one;
        bar.fill.rectTransform.offsetMin = bar.fill.rectTransform.offsetMax = Vector2.zero;

        RectTransform label = new GameObject("Name", typeof(RectTransform)).GetComponent<RectTransform>();
        label.SetParent(go.transform, false);
        label.anchorMin = new Vector2(0.25f, 0.935f);
        label.anchorMax = new Vector2(0.75f, 0.975f);
        label.offsetMin = label.offsetMax = Vector2.zero;
        var tmp = label.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = bossName;
        tmp.fontSize = 32;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        health.OnHealthChanged.AddListener(bar.Refresh);
        bar.Refresh(health.CurrentHealth, health.maxHealth);
        return bar;
    }

    // removes the bar after a delay (lets the player see it empty)
    public void Hide(float delay)
    {
        Destroy(gameObject, delay);
    }

    void Refresh(int current, int max)
    {
        target = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
        if (shown < target) shown = target;   // only drain smoothly, never lag behind a refill
    }

    void Update()
    {
        shown = Mathf.MoveTowards(shown, target, 0.5f * Time.unscaledDeltaTime);
        fill.rectTransform.anchorMax = new Vector2(shown, 1f);
    }

    static Image NewImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }
}
