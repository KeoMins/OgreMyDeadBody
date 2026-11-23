using TMPro;
using UnityEngine;

// UI SCRIPT. Shows a short prompt near the bottom of the screen, like "Press E to pick up sword".
//
// No scene setup needed: InteractPrompt.Show("...") creates its own Canvas + TextMeshPro text the first time.
// Call Hide() when the prompt should go away. Whoever called Show() last owns the text, so pass your own
// "owner" to Hide(owner) to avoid hiding a prompt that another object has since taken over.
public class InteractPrompt : MonoBehaviour
{
    static InteractPrompt instance;
    static object currentOwner;

    TextMeshProUGUI label;

    public static void Show(object owner, string message)
    {
        if (instance == null) instance = Create();
        currentOwner = owner;
        instance.label.text = message;
        instance.label.enabled = true;
    }

    // Only hides if "owner" is the one currently showing the prompt.
    public static void Hide(object owner)
    {
        if (instance == null || currentOwner != owner) return;
        currentOwner = null;
        instance.label.enabled = false;
    }

    // True when the camera is pointing at worldPoint (within roughly 45 degrees).
    public static bool IsLookingAt(Transform cam, Vector3 worldPoint, float minDot = 0.7f)
    {
        if (cam == null) return false;
        Vector3 dir = (worldPoint - cam.position).normalized;
        return Vector3.Dot(cam.forward, dir) >= minDot;
    }

    static InteractPrompt Create()
    {
        var go = new GameObject("InteractPrompt");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        go.AddComponent<UnityEngine.UI.CanvasScaler>().uiScaleMode =
            UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;

        var prompt = go.AddComponent<InteractPrompt>();

        var textGo = new GameObject("Message");
        textGo.transform.SetParent(go.transform, false);
        prompt.label = textGo.AddComponent<TextMeshProUGUI>();
        prompt.label.alignment = TextAlignmentOptions.Center;
        prompt.label.fontSize = 32;
        prompt.label.color = Color.white;
        prompt.label.raycastTarget = false;
        prompt.label.enabled = false;

        var rect = prompt.label.rectTransform;
        rect.anchorMin = new Vector2(0.2f, 0.28f);
        rect.anchorMax = new Vector2(0.8f, 0.38f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        return prompt;
    }
}
