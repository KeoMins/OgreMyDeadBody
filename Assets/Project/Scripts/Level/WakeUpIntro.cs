using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// LEVEL SCRIPT (Keo). Wake-up intro for the StartRoom: the screen starts black, the eyes open and blink a few
// times, the camera looks up from lying down, sits up, then stands. The player can't do anything until it ends.
//
// Setup: put it on any object in the StartRoom. No other wiring needed.
//
// It plays once per game: after dying and respawning in the StartRoom it is skipped. (Quit to Menu and Play again
// starts a fresh game, so it plays again.) Tick Play Every Time to always play it.
public class WakeUpIntro : MonoBehaviour
{
    public bool playEveryTime = false;

    [Header("Overall speed")]
    [Tooltip("1 = about 7 seconds. Lower is faster.")]
    public float durationScale = 1f;

    [Header("Camera heights above the floor (meters)")]
    public float lyingHeight = 0.4f;
    public float sittingHeight = 1.0f;

    [Header("Temporary light so the animation can be seen")]
    public Color lightColor = new Color(0.85f, 0.9f, 1f);
    public float lightIntensity = 4f;
    public float lightRange = 9f;
    [Tooltip("The light fades out over the last part of the intro (seconds, before Duration Scale).")]
    public float lightFadeSeconds = 1.8f;

    // one point on the timeline. Values are blended smoothly from one key to the next.
    // height code: 0 = lying, 1 = sitting, -1 = standing
    struct Key
    {
        public float time, open, height, forward, pitch, yaw, roll;
        public Key(float time, float open, float height, float forward, float pitch, float yaw, float roll)
        { this.time = time; this.open = open; this.height = height; this.forward = forward; this.pitch = pitch; this.yaw = yaw; this.roll = roll; }
    }

    // open: 0 = eyes shut, 1 = fully open. pitch negative = looking up.
    static readonly Key[] keys =
    {
        new Key(0.0f, 0.00f, 0f, 0.00f, -78f, -10f, 18f),   // lying down, eyes shut
        new Key(1.0f, 0.00f, 0f, 0.00f, -78f, -10f, 18f),
        new Key(1.6f, 0.25f, 0f, 0.00f, -78f,  -8f, 18f),   // eyes crack open, blurry
        new Key(2.1f, 0.00f, 0f, 0.00f, -78f,  -8f, 18f),   // ...and shut again
        new Key(2.6f, 0.00f, 0f, 0.00f, -77f,  -6f, 17f),
        new Key(3.1f, 0.65f, 0f, 0.00f, -72f,   6f, 14f),   // open wider
        new Key(3.5f, 0.10f, 0f, 0.00f, -72f,   6f, 14f),   // blink
        new Key(4.1f, 1.00f, 0f, 0.00f, -66f,   0f,  9f),   // eyes open
        new Key(4.8f, 1.00f, 1f, 0.15f, -45f, -12f,  5f),   // starts sitting up
        new Key(5.5f, 1.00f, 1f, 0.25f, -22f,  10f,  2f),   // sitting, looking around
        new Key(6.2f, 1.00f, -1f, 0.00f,   0f,   0f,  0f),   // stands up
    };

    static GameManager playedFor;   // the GameManager (game session) the intro has already played in

    Canvas canvas;
    Light introLight;
    RectTransform topLid, bottomLid;

    IEnumerator Start()
    {
        if (!playEveryTime && GameManager.Instance != null && playedFor == GameManager.Instance) yield break;

        // lock input and cover the screen right away, so nothing shows before the animation starts
        GameManager.CutsceneActive = true;
        BuildLids();
        SetOpen(0f);

        // the player may be created or moved to the spawn point during the first frames
        PlayerMovement pm = null;
        for (int i = 0; i < 120 && pm == null; i++)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) pm = p.GetComponent<PlayerMovement>();
            yield return null;
        }
        if (pm == null || pm.cameraHolder == null) { Finish(null, default, default); yield break; }
        yield return null;
        yield return null;

        playedFor = GameManager.Instance;

        Transform holder = pm.cameraHolder;
        CreateLight(pm.transform);
        Vector3 startPos = holder.localPosition;
        Quaternion startRot = holder.localRotation;

        // how high the eyes are above the floor when standing
        float eyeAboveFloor = StandingEyeHeight(pm, holder);

        // turn each key's height code into meters above the floor
        float[] heights = new float[keys.Length];
        for (int i = 0; i < keys.Length; i++)
            heights[i] = keys[i].height == 0f ? lyingHeight : keys[i].height == 1f ? sittingHeight : eyeAboveFloor;

        float scale = Mathf.Max(0.1f, durationScale);
        float end = keys[keys.Length - 1].time * scale;

        for (float t = 0f; t < end; t += Time.deltaTime)
        {
            Evaluate(t / scale, heights, out float open, out float height, out float fwd, out float pitch, out float yaw, out float roll);

            float breathe = Mathf.Sin(t * 2.2f) * 0.012f * (1f - Mathf.Clamp01((t / scale - 4.5f)));   // gentle bobbing while lying
            Vector3 pos = startPos;
            pos.y -= (eyeAboveFloor - height) - breathe;
            holder.localPosition = pos + startRot * Vector3.forward * fwd;
            holder.localRotation = startRot * Quaternion.Euler(pitch, yaw, roll);
            SetOpen(open);

            // dim light stays on, then fades out as the player stands up
            if (introLight != null)
                introLight.intensity = lightIntensity * Mathf.Clamp01((end - t) / (lightFadeSeconds * scale));
            yield return null;
        }

        Finish(holder, startPos, startRot);
    }

    static float StandingEyeHeight(PlayerMovement pm, Transform holder)
    {
        CharacterController cc = pm.GetComponent<CharacterController>();
        float feetY = cc != null
            ? pm.transform.position.y + cc.center.y * pm.transform.lossyScale.y - cc.height * 0.5f * pm.transform.lossyScale.y
            : pm.transform.position.y;
        return Mathf.Max(0.8f, holder.position.y - feetY);
    }

    // blend between the two keys around "time"
    static void Evaluate(float time, float[] heights, out float open, out float height, out float fwd, out float pitch, out float yaw, out float roll)
    {
        int i = 0;
        while (i < keys.Length - 2 && time > keys[i + 1].time) i++;
        Key a = keys[i], b = keys[i + 1];
        float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a.time, b.time, time));

        open = Mathf.Lerp(a.open, b.open, k);
        fwd = Mathf.Lerp(a.forward, b.forward, k);
        pitch = Mathf.Lerp(a.pitch, b.pitch, k);
        yaw = Mathf.Lerp(a.yaw, b.yaw, k);
        roll = Mathf.Lerp(a.roll, b.roll, k);

        height = Mathf.Lerp(heights[i], heights[i + 1], k);
    }

    void Finish(Transform holder, Vector3 pos, Quaternion rot)
    {
        if (holder != null)
        {
            holder.localPosition = pos;
            holder.localRotation = rot;
        }
        SetOpen(1f);
        if (canvas != null) Destroy(canvas.gameObject);
        if (introLight != null) Destroy(introLight.gameObject);
        GameManager.CutsceneActive = false;
    }

    // if the scene is torn down mid-intro, don't leave the player locked
    void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
        if (introLight != null) Destroy(introLight.gameObject);
        if (GameManager.CutsceneActive && !GameManager.Loading) GameManager.CutsceneActive = false;
    }

    // a soft light just above and in front of the player's head (moves with the player, removed when the intro ends)
    void CreateLight(Transform player)
    {
        var go = new GameObject("WakeUpIntroLight");
        go.transform.SetParent(player, false);
        go.transform.localPosition = new Vector3(0f, 1.4f, 0.6f);
        introLight = go.AddComponent<Light>();
        introLight.type = LightType.Point;
        introLight.color = lightColor;
        introLight.intensity = lightIntensity;
        introLight.range = lightRange;
        introLight.shadows = LightShadows.None;
    }

    // two black eyelids (top and bottom) that slide apart
    void BuildLids()
    {
        var go = new GameObject("WakeUpEyelids");
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;   // above the HUD, below the scene fade (100)
        go.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        topLid = NewLid("TopLid", go.transform);
        bottomLid = NewLid("BottomLid", go.transform);
    }

    static RectTransform NewLid(string name, Transform parent)
    {
        var lid = new GameObject(name, typeof(RectTransform), typeof(Image));
        lid.transform.SetParent(parent, false);
        var img = lid.GetComponent<Image>();
        img.color = Color.black;
        img.raycastTarget = false;
        var rt = (RectTransform)lid.transform;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    void SetOpen(float open)
    {
        if (topLid == null) return;
        open = Mathf.Clamp01(open);
        // closed: the lids meet in the middle (each covers half the screen). open: they are off screen.
        topLid.anchorMin = new Vector2(0f, 0.5f + open * 0.5f);
        topLid.anchorMax = new Vector2(1f, 1f);
        bottomLid.anchorMin = new Vector2(0f, 0f);
        bottomLid.anchorMax = new Vector2(1f, 0.5f - open * 0.5f);
        topLid.offsetMin = topLid.offsetMax = bottomLid.offsetMin = bottomLid.offsetMax = Vector2.zero;
    }
}
