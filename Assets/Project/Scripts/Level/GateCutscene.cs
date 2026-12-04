using System.Collections;
using UnityEngine;

// LEVEL SCRIPT (Keo). Zelda-style cutscene: when the last mob dies, the camera flies from the player to
// the gate, the gate opens, then the camera flies back to the player.
//
// Hook-up: AllMobsDeadTrigger > On All Mobs Dead  ->  GateCutscene.Play()
// Inspector:
//   Gate          the SwingGate to open
//   Barrier       the GateBarrier zone to unlock (optional)
//   Camera Point  optional empty object: the camera goes there and looks at the gate.
//                 Leave empty to place the camera automatically on the player's side of the gate.
// Player input is frozen during the cutscene (GameManager.CutsceneActive).
public class GateCutscene : MonoBehaviour
{
    public SwingGate gate;
    public GateBarrier barrier;
    public Transform cameraPoint;

    [Header("Timing (seconds)")]
    public float travelSeconds = 1.5f;      // camera flight to the gate and back
    public float pauseBeforeOpen = 0.5f;
    public float pauseAfterOpen = 1.0f;

    [Header("Automatic camera placement")]
    public float extraDistance = 2f;        // added to the gate's width to get the camera distance
    public float cameraHeight = 2f;         // how high above the gate's middle the camera sits

    [Header("Temporary light so the gate is visible")]
    public Color lightColor = new Color(1f, 0.88f, 0.7f);
    public float lightIntensity = 40f;
    public float lightRange = 30f;
    [Tooltip("If on, the light stays lit after the cutscene so the opened gate is easy to see.")]
    public bool keepLightOn = true;
    [Tooltip("Brightness the light settles at after the camera returns to the player (if Keep Light On).")]
    public float lightIntensityAfter = 40f;

    bool playing;
    Camera cam;
    Transform originalParent;
    Vector3 originalLocalPos;
    Quaternion originalLocalRot;

    // things on the camera (held sword/flashlight models, the flashlight beam) that are hidden during the cutscene
    readonly System.Collections.Generic.List<Renderer> hiddenRenderers = new System.Collections.Generic.List<Renderer>();
    readonly System.Collections.Generic.List<Light> hiddenLights = new System.Collections.Generic.List<Light>();
    Light cutsceneLight;

    public void Play()
    {
        if (playing) return;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        playing = true;
        cam = Camera.main;

        if (cam == null || gate == null)   // nothing to fly, just open it
        {
            if (barrier != null) barrier.Unlock();
            if (gate != null) { AudioManager.PlayAt("GateOpening", gate.transform.position); gate.Open(); }
            yield break;
        }

        GameManager.CutsceneActive = true;
        HintPopup.Hide();

        Transform ct = cam.transform;
        originalParent = ct.parent;
        originalLocalPos = ct.localPosition;
        originalLocalRot = ct.localRotation;
        HideHeldItems(ct);
        ct.SetParent(null, true);

        GetTargetPose(out Vector3 targetPos, out Quaternion targetRot);
        CreateLight(targetPos);
        yield return Fly(ct, targetPos, targetRot, null);

        yield return new WaitForSeconds(pauseBeforeOpen);
        if (barrier != null) barrier.Unlock();
        AudioManager.PlayAt("GateOpening", gate.transform.position);
        gate.Open();
        yield return null;                       // let the leaves start moving
        while (gate.IsMoving) yield return null;
        yield return new WaitForSeconds(pauseAfterOpen);

        // fly back to wherever the player's camera is now (the light fades out on the way)
        StartCoroutine(FadeLight(keepLightOn ? lightIntensityAfter : 0f, travelSeconds));
        yield return Fly(ct, Vector3.zero, Quaternion.identity, originalParent);

        Restore();
        playing = false;
    }

    // the sword and flashlight are children of the camera, so they would fly along with it
    void HideHeldItems(Transform camTransform)
    {
        foreach (Renderer r in camTransform.GetComponentsInChildren<Renderer>())
            if (r.enabled) { r.enabled = false; hiddenRenderers.Add(r); }
        foreach (Light l in camTransform.GetComponentsInChildren<Light>())
            if (l.enabled) { l.enabled = false; hiddenLights.Add(l); }
    }

    void ShowHeldItems()
    {
        foreach (Renderer r in hiddenRenderers) if (r != null) r.enabled = true;
        foreach (Light l in hiddenLights) if (l != null) l.enabled = true;
        hiddenRenderers.Clear();
        hiddenLights.Clear();
    }

    // a light in front of the gate (on the camera's side), so the gate can be seen in the dark
    void CreateLight(Vector3 cameraPos)
    {
        Vector3 center = GateCenter(out _);
        Vector3 toCam = cameraPos - center;
        toCam.y = 0f;

        var go = new GameObject("GateCutsceneLight");
        go.transform.position = center + toCam.normalized * 4f + Vector3.up * 2.5f;
        cutsceneLight = go.AddComponent<Light>();
        cutsceneLight.type = LightType.Point;
        cutsceneLight.color = lightColor;
        cutsceneLight.intensity = 0f;   // fades in as the camera flies over
        StartCoroutine(FadeLight(lightIntensity, travelSeconds));
        cutsceneLight.range = lightRange;
        cutsceneLight.shadows = LightShadows.None;
    }

    IEnumerator FadeLight(float target, float seconds)
    {
        if (cutsceneLight == null) yield break;
        float start = cutsceneLight.intensity;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            if (cutsceneLight == null) yield break;
            cutsceneLight.intensity = Mathf.Lerp(start, target, t / seconds);
            yield return null;
        }
        if (cutsceneLight != null) cutsceneLight.intensity = target;
    }

    // Moves the camera to a pose over travelSeconds. With a "follow" parent, the goal is that parent's
    // camera pose (recomputed each frame, so it still works if something moves).
    IEnumerator Fly(Transform ct, Vector3 pos, Quaternion rot, Transform follow)
    {
        Vector3 startPos = ct.position;
        Quaternion startRot = ct.rotation;

        for (float t = 0f; t < travelSeconds; t += Time.deltaTime)
        {
            if (follow != null)
            {
                pos = follow.TransformPoint(originalLocalPos);
                rot = follow.rotation * originalLocalRot;
            }
            float k = Mathf.SmoothStep(0f, 1f, t / travelSeconds);
            ct.SetPositionAndRotation(Vector3.Lerp(startPos, pos, k), Quaternion.Slerp(startRot, rot, k));
            yield return null;
        }
    }

    void GetTargetPose(out Vector3 pos, out Quaternion rot)
    {
        if (cameraPoint != null)
        {
            // look at the gate from the camera point
            pos = cameraPoint.position;
            Vector3 look = GateCenter(out _);
            rot = Quaternion.LookRotation(look - pos);
            return;
        }

        Vector3 center = GateCenter(out Bounds b);

        // stand straight in front of the gate (along its normal), on the player's side
        Transform player = GameObject.FindWithTag("Player")?.transform;
        Vector3 normal = gate.transform.right;   // the gate is flat in its local Y/Z plane, so X points through it
        normal.y = 0f;
        normal.Normalize();
        if (player != null && Vector3.Dot(normal, player.position - center) < 0f) normal = -normal;

        float distance = Mathf.Max(b.size.x, b.size.z) + extraDistance;
        pos = center + normal * distance + Vector3.up * cameraHeight;

        // don't put the camera inside a wall (the gate itself and the player don't count)
        Vector3 dir = pos - center;
        RaycastHit[] hits = Physics.RaycastAll(center, dir.normalized, dir.magnitude, ~0, QueryTriggerInteraction.Ignore);
        float nearest = dir.magnitude;
        foreach (RaycastHit h in hits)
        {
            if (h.transform.IsChildOf(gate.transform) || (player != null && h.transform.IsChildOf(player))) continue;
            nearest = Mathf.Min(nearest, h.distance - 0.5f);
        }
        pos = center + dir.normalized * Mathf.Max(nearest, 1f);

        rot = Quaternion.LookRotation(center - pos);
    }

    // middle of the gate, a bit below the top so the fence is what you look at
    Vector3 GateCenter(out Bounds bounds)
    {
        bounds = new Bounds(gate.transform.position, Vector3.zero);
        foreach (Renderer r in gate.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
        Vector3 c = bounds.center;
        c.y = bounds.min.y + bounds.size.y * 0.35f;
        return c;
    }

    void Restore()
    {
        if (cam != null && originalParent != null)
        {
            cam.transform.SetParent(originalParent, false);
            cam.transform.localPosition = originalLocalPos;
            cam.transform.localRotation = originalLocalRot;
        }
        originalParent = null;
        ShowHeldItems();
        if (cutsceneLight != null && !keepLightOn) Destroy(cutsceneLight.gameObject);
        GameManager.CutsceneActive = false;
    }

    // if the scene is torn down mid-cutscene, give the camera back to the player
    void OnDestroy()
    {
        if (playing) Restore();
    }
}
