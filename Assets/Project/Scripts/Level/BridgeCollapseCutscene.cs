using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// LEVEL SCRIPT (boss room). Put on a trigger box on the middle platform, just past the end of the entry bridge.
// When the player steps in: the camera leaves the player, looks back at the bridge they just crossed,
// the bridge breaks and falls, then the camera returns to the player.
//
// Hook-up: nothing required. BossFight is added automatically: it spawns the Ogre Prefab on the platform, starts the fight
// when the bridge breaks, and opens the exit when the ogre dies. On Bridge Broken / On Cutscene Ended are free for extra hooks.
// Inspector:
//   Bridge        the bridge object (the scene object or the prefab you swap in later). Every renderer under it
//                 becomes a piece that falls; every collider under it is turned off so nobody can walk on it.
//   Camera Point  optional empty object: the camera goes there and looks at the bridge.
//                 Leave empty to place it behind and above the player automatically.
// Player input is frozen during the cutscene (GameManager.CutsceneActive).
[RequireComponent(typeof(Collider))]
public class BridgeCollapseCutscene : MonoBehaviour
{
    public Transform bridge;
    public Transform cameraPoint;
    public UnityEvent onBridgeBroken;
    public UnityEvent onCutsceneEnded;

    [Tooltip("The boss spawned on the middle platform by BossFight. Leave empty if you place an Ogre in the scene yourself.")]
    public GameObject ogrePrefab;

    [Header("Victory screen (shown at the exit once the ogre is dead)")]
    public string winTitle = "You've escaped the ogre's cave!";
    public float winTitleSize = 90f;     // text shrinks to fit if it is too wide for the screen
    public string winHint = "Press Enter to return to the main menu";
    public float winHintSize = 44f;

    [Header("Timing (seconds)")]
    public float travelSeconds = 1.5f;       // camera flight to the bridge and back
    public float pauseBeforeBreak = 0.6f;
    public float breakSeconds = 1.5f;        // pieces let go one after another over this long, from the middle outward
    public float pauseAfterBreak = 1.5f;
    public float removePiecesAfter = 12f;    // fallen pieces are deleted after this long

    [Header("Automatic camera placement")]
    public float distanceBehindPlayer = 2.5f;
    public float cameraHeight = 2.2f;

    bool played;
    Camera cam;
    Transform originalParent;
    Vector3 originalLocalPos;
    Quaternion originalLocalRot;
    readonly List<Renderer> hiddenRenderers = new List<Renderer>();
    readonly List<Light> hiddenLights = new List<Light>();

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void Start()
    {
        // the invisible gate and chasm wall that keep the fight fair (see BossRoomGuards); added here so the scene needs no setup
        if (GetComponent<BossRoomGuards>() == null) gameObject.AddComponent<BossRoomGuards>();
        // the ogre, its health bar, the exit reveal and the win trigger (see BossFight)
        if (GetComponent<BossFight>() == null) gameObject.AddComponent<BossFight>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (played || !other.CompareTag("Player")) return;
        played = true;
        BrazierThrow.StopCrackle();   // the player has crossed the bridge: the brazier's crackle ends
        StartCoroutine(Run(other.transform));
    }

    IEnumerator Run(Transform player)
    {
        cam = Camera.main;
        if (cam == null || bridge == null)   // nothing to fly, just break it
        {
            if (bridge != null) StartCoroutine(BreakBridge());
            onBridgeBroken?.Invoke();
            onCutsceneEnded?.Invoke();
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

        GetTargetPose(player, out Vector3 pos, out Quaternion rot);
        yield return Fly(ct, pos, rot, null);

        yield return new WaitForSeconds(pauseBeforeBreak);
        yield return BreakBridge();
        onBridgeBroken?.Invoke();
        yield return new WaitForSeconds(pauseAfterBreak);

        yield return Fly(ct, Vector3.zero, Quaternion.identity, originalParent);   // back to the player's view
        Restore();
        onCutsceneEnded?.Invoke();
    }

    // Lets the pieces go one by one, middle first. Returns a coroutine that ends when the last one is released.
    IEnumerator BreakBridge()
    {
        foreach (Collider c in bridge.GetComponentsInChildren<Collider>()) c.enabled = false;
        AudioManager.PlayAt("BridgeCollapse", BridgeCenter());

        Vector3 center = BridgeCenter();
        var pieces = new List<Renderer>(bridge.GetComponentsInChildren<Renderer>());
        pieces.Sort((a, b) => (a.bounds.center - center).sqrMagnitude.CompareTo((b.bounds.center - center).sqrMagnitude));

        if (pieces.Count == 0) { bridge.gameObject.SetActive(false); yield break; }

        float gap = breakSeconds / pieces.Count;
        foreach (Renderer r in pieces)
        {
            Drop(r);
            if (gap > 0.0001f) yield return new WaitForSeconds(gap);
        }
    }

    void Drop(Renderer r)
    {
        Transform t = r.transform;
        t.SetParent(null, true);

        MeshFilter mf = r.GetComponent<MeshFilter>();
        if (t.GetComponent<Collider>() == null && mf != null && mf.sharedMesh != null)
        {
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = mf.sharedMesh.bounds.center;
            box.size = mf.sharedMesh.bounds.size;
        }

        var rb = t.gameObject.AddComponent<Rigidbody>();
        rb.mass = 5f;
        rb.AddForce(Random.insideUnitSphere * 0.5f + Vector3.down, ForceMode.VelocityChange);
        rb.AddTorque(Random.insideUnitSphere * 2f, ForceMode.VelocityChange);
        Destroy(t.gameObject, removePiecesAfter);
    }

    Vector3 BridgeCenter()
    {
        var b = new Bounds(bridge.position, Vector3.zero);
        bool first = true;
        foreach (Renderer r in bridge.GetComponentsInChildren<Renderer>())
        {
            if (first) { b = r.bounds; first = false; }
            else b.Encapsulate(r.bounds);
        }
        return b.center;
    }

    void GetTargetPose(Transform player, out Vector3 pos, out Quaternion rot)
    {
        Vector3 center = BridgeCenter();
        if (cameraPoint != null)
        {
            pos = cameraPoint.position;
        }
        else
        {
            Vector3 toBridge = center - player.position;
            toBridge.y = 0f;
            toBridge = toBridge.sqrMagnitude > 0.001f ? toBridge.normalized : -player.forward;
            pos = player.position - toBridge * distanceBehindPlayer + Vector3.up * cameraHeight;   // behind the player, looking back over them
        }
        rot = Quaternion.LookRotation(center - pos);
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

    // Moves the camera to a pose over travelSeconds. With a "follow" parent, the goal is that parent's camera pose.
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
        GameManager.CutsceneActive = false;
    }

    // if the scene is torn down mid-cutscene, give the camera back to the player
    void OnDestroy()
    {
        if (originalParent != null) Restore();
    }
}
