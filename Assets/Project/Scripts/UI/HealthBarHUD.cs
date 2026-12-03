using UnityEngine;
using UnityEngine.UI;

// UI SCRIPT. A simple health bar in the bottom-left corner. Builds its own Canvas, no scene setup.
// Create it with HealthBarHUD.Create(health). It follows Health.OnHealthChanged.
// The bottom bar is the first 100 health. If max health goes above 100 (the puzzle room reward), a second bar
// appears right above it for the extra health. Damage drains the top bar first.
public class HealthBarHUD : MonoBehaviour
{
    static readonly Color FullColor = new Color(0.15f, 0.7f, 0.2f, 1f);     // green at full health
    static readonly Color HurtColor = new Color(0.8f, 0.1f, 0.1f, 1f);     // red otherwise

    const int BaseBar = 100;   // health covered by the bottom bar

    Image fill;
    Image bonusBack;           // the second bar, created the first time max health goes above BaseBar
    Image bonusFill;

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
        // bottom bar: the first BaseBar health (or all of it when max is that low)
        int baseMax = Mathf.Min(max, BaseBar);
        int baseCur = Mathf.Min(current, baseMax);
        SetBar(fill, baseCur, baseMax);

        // top bar: everything above BaseBar
        int extraMax = max - BaseBar;
        if (extraMax > 0)
        {
            if (bonusBack == null) CreateBonusBar();
            bonusBack.gameObject.SetActive(true);
            SetBar(bonusFill, Mathf.Clamp(current - BaseBar, 0, extraMax), extraMax);
        }
        else if (bonusBack != null)
        {
            bonusBack.gameObject.SetActive(false);
        }
    }

    static void SetBar(Image bar, int current, int max)
    {
        float t = max > 0 ? (float)current / max : 0f;
        bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);
        bar.color = (max > 0 && current >= max) ? FullColor : HurtColor;
    }

    // same size as the first bar, sitting just above it
    void CreateBonusBar()
    {
        bonusBack = NewImage("BonusBack", transform, new Color(0f, 0f, 0f, 0.6f));
        bonusBack.rectTransform.anchorMin = new Vector2(0.03f, 0.075f);
        bonusBack.rectTransform.anchorMax = new Vector2(0.28f, 0.105f);
        bonusBack.rectTransform.offsetMin = bonusBack.rectTransform.offsetMax = Vector2.zero;

        bonusFill = NewImage("BonusFill", bonusBack.transform, HurtColor);
        bonusFill.rectTransform.anchorMin = Vector2.zero;
        bonusFill.rectTransform.anchorMax = Vector2.one;
        bonusFill.rectTransform.offsetMin = bonusFill.rectTransform.offsetMax = Vector2.zero;
    }
}
