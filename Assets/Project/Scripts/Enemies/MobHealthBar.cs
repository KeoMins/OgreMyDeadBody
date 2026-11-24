using UnityEngine;
using UnityEngine.UI;

// Goes on a mob. A small health bar floats above it, always facing the camera.
// It stays hidden until the mob takes its first hit, and disappears when the mob dies.
// Builds its own world-space Canvas, so no scene setup is needed.
[RequireComponent(typeof(Health))]
public class MobHealthBar : MonoBehaviour
{
    public float gapAboveHead = 0.15f;   // meters between the top of the model and the bar
    public float fallbackHeight = 1.9f;  // used if the model has no renderers
    public float width = 1.1f;    // meters

    GameObject root;
    Image fill;

    void Start()
    {
        Health health = GetComponent<Health>();

        root = new GameObject("HealthBar");
        root.transform.SetParent(transform, false);

        // sit just above the top of the model, whatever its size
        float top = fallbackHeight;
        Bounds b = default; bool found = false;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            if (!found) { b = r.bounds; found = true; } else b.Encapsulate(r.bounds);
        }
        if (found) top = b.max.y - transform.position.y;
        root.transform.localPosition = new Vector3(0f, top + gapAboveHead, 0f);

        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(100f, 12f);
        rect.localScale = Vector3.one * (width / 100f);

        Image back = NewImage("Back", root.transform, new Color(0f, 0f, 0f, 0.75f));
        Stretch(back.rectTransform);
        fill = NewImage("Fill", back.transform, new Color(0.85f, 0.15f, 0.15f, 1f));
        Stretch(fill.rectTransform);

        root.SetActive(false);   // hidden until the first hit
        health.OnHealthChanged.AddListener(OnHealthChanged);
        health.OnDeath.AddListener(() => root.SetActive(false));
    }

    void OnHealthChanged(int current, int max)
    {
        if (current >= max || current <= 0) return;   // only show while it is hurt and alive
        root.SetActive(true);
        fill.rectTransform.anchorMax = new Vector2((float)current / max, 1f);
    }

    void LateUpdate()
    {
        if (root == null || !root.activeSelf || Camera.main == null) return;
        root.transform.rotation = Camera.main.transform.rotation;   // face the camera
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

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }
}
