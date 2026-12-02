using UnityEngine;
using UnityEngine.UI;

// UI SCRIPT. A simple health bar in the bottom-left corner. Builds its own Canvas, no scene setup.
// Create it with HealthBarHUD.Create(health). It follows Health.OnHealthChanged.
public class HealthBarHUD : MonoBehaviour
{
    static readonly Color FullColor = new Color(0.15f, 0.7f, 0.2f, 1f);     // green at full health
    static readonly Color HurtColor = new Color(0.8f, 0.1f, 0.1f, 1f);     // red otherwise

    Image fill;

    public static HealthBarHUD Create(Health health)
    {
        var go = new GameObject("HealthBarHUD");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        go.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        var hud = go.AddComponent<HealthBarHUD>();
        DontDestroyOnLoad(go);   // follows the persistent Player into the next scene

        var back = NewImage("Back", go.transform, new Color(0f, 0f, 0f, 0.6f));
        back.rectTransform.anchorMin = new Vector2(0.03f, 0.04f);
        back.rectTransform.anchorMax = new Vector2(0.28f, 0.07f);
        back.rectTransform.offsetMin = back.rectTransform.offsetMax = Vector2.zero;

        hud.fill = NewImage("Fill", back.transform, new Color(0.8f, 0.1f, 0.1f, 1f));
        hud.fill.rectTransform.anchorMin = Vector2.zero;
        hud.fill.rectTransform.anchorMax = Vector2.one;
        hud.fill.rectTransform.offsetMin = hud.fill.rectTransform.offsetMax = Vector2.zero;

        health.OnHealthChanged.AddListener(hud.Refresh);
        hud.Refresh(health.CurrentHealth, health.maxHealth);
        return hud;
    }

    static Image NewImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    void Refresh(int current, int max)
    {
        float t = max > 0 ? (float)current / max : 0f;
        fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);
        fill.color = (max > 0 && current >= max) ? FullColor : HurtColor;
    }
}
