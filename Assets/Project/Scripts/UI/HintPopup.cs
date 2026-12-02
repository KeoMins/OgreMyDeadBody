using System.Collections;
using TMPro;
using UnityEngine;

// UI SCRIPT. Shows a short message at the bottom of the screen, holds it, then fades it out.
//
// No scene setup needed: HintPopup.Show("...") creates its own Canvas + TextMeshPro text the first
// time it is called. Requires TMP Essential Resources (Window > TextMeshPro > Import TMP Essential Resources).
public class HintPopup : MonoBehaviour
{
    const float HoldSeconds = 5f;
    const float FadeSeconds = 1f;

    static HintPopup instance;

    CanvasGroup group;
    TextMeshProUGUI label;
    Coroutine routine;

    public static void Show(string message)
    {
        Show(message, HoldSeconds);
    }

    // same, but the message stays fully visible for holdSeconds before it fades out
    public static void Show(string message, float holdSeconds)
    {
        if (instance == null) instance = Create();
        instance.Display(message, holdSeconds);
    }

    // Builds the popup and renders the text once while invisible, so the font and glyph
    // atlas setup doesn't hitch the first time the message really shows.
    public static void Preload(string message)
    {
        if (instance == null) instance = Create();
        instance.label.text = message;
        instance.label.ForceMeshUpdate();
    }

    public static void Hide()
    {
        if (instance != null) instance.Clear();
    }

    static HintPopup Create()
    {
        var go = new GameObject("HintPopup");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        go.AddComponent<UnityEngine.UI.CanvasScaler>().uiScaleMode =
            UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;

        var popup = go.AddComponent<HintPopup>();
        popup.group = go.AddComponent<CanvasGroup>();
        popup.group.alpha = 0f;
        popup.group.blocksRaycasts = false;
        popup.group.interactable = false;

        var textGo = new GameObject("Message");
        textGo.transform.SetParent(go.transform, false);
        popup.label = textGo.AddComponent<TextMeshProUGUI>();
        popup.label.alignment = TextAlignmentOptions.Center;
        popup.label.fontSize = 36;
        popup.label.color = Color.white;
        popup.label.raycastTarget = false;

        var rect = popup.label.rectTransform;
        rect.anchorMin = new Vector2(0.1f, 0.1f);
        rect.anchorMax = new Vector2(0.9f, 0.25f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        return popup;
    }

    void Display(string message, float holdSeconds)
    {
        label.text = message;
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(HoldThenFade(holdSeconds));
    }

    void Clear()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        group.alpha = 0f;
    }

    IEnumerator HoldThenFade(float holdSeconds)
    {
        group.alpha = 1f;
        yield return new WaitForSeconds(holdSeconds);

        for (float t = 0f; t < FadeSeconds; t += Time.deltaTime)
        {
            group.alpha = 1f - t / FadeSeconds;
            yield return null;
        }

        group.alpha = 0f;
        routine = null;
    }
}
