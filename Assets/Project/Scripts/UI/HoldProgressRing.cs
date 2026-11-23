using UnityEngine;
using UnityEngine.UI;

// UI SCRIPT. A circle in the middle of the screen that fills up clockwise while the player holds a key
// (like using a medkit in Fortnite). No scene setup: it builds its own Canvas and draws its own ring sprite.
//
//   HoldProgressRing.SetProgress(this, 0.4f);   // show the ring, 40% full
//   HoldProgressRing.Hide(this);                // hide it (only if "this" is the one showing it)
public class HoldProgressRing : MonoBehaviour
{
    static HoldProgressRing instance;
    static object currentOwner;

    GameObject ringRoot;
    Image fill;

    public static void SetProgress(object owner, float progress01)
    {
        if (instance == null) instance = Create();
        currentOwner = owner;
        instance.ringRoot.SetActive(true);
        instance.fill.fillAmount = Mathf.Clamp01(progress01);
    }

    public static void Hide(object owner)
    {
        if (instance == null || currentOwner != owner) return;
        currentOwner = null;
        instance.ringRoot.SetActive(false);
    }

    static HoldProgressRing Create()
    {
        var go = new GameObject("HoldProgressRing");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        go.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        var ring = go.AddComponent<HoldProgressRing>();

        Sprite sprite = MakeRingSprite(256, 0.82f, 0.98f);

        ring.ringRoot = new GameObject("Ring");
        ring.ringRoot.transform.SetParent(go.transform, false);
        var rootRect = ring.ringRoot.AddComponent<RectTransform>();
        rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = new Vector2(110f, 110f);

        Image back = NewImage("Back", ring.ringRoot.transform, sprite, new Color(0f, 0f, 0f, 0.55f));
        back.type = Image.Type.Simple;

        ring.fill = NewImage("Fill", ring.ringRoot.transform, sprite, new Color(1f, 1f, 1f, 1f));
        ring.fill.type = Image.Type.Filled;
        ring.fill.fillMethod = Image.FillMethod.Radial360;
        ring.fill.fillOrigin = (int)Image.Origin360.Top;
        ring.fill.fillClockwise = true;
        ring.fill.fillAmount = 0f;

        ring.ringRoot.SetActive(false);
        return ring;
    }

    static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        var rect = img.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return img;
    }

    // A white ring: inner/outer radius are fractions of the half-size, with soft edges.
    static Sprite MakeRingSprite(int size, float inner, float outer)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float half = size / 2f;
        float edge = 1.5f / half;   // about 1.5 pixels of softness
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                float a = Mathf.Clamp01((d - (inner - edge)) / edge) * Mathf.Clamp01(((outer + edge) - d) / edge);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
