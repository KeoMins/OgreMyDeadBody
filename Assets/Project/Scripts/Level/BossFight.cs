using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// LEVEL SCRIPT (boss room). Added automatically next to BridgeCollapseCutscene when the scene starts, so the scene needs no setup
// beyond the "Ogre Prefab" field on BridgeCollapseCutscene.
//
// What it does:
//  1. Gives the middle platform its own NavMesh (RuntimeNavMesh) and puts the ogre on it, switched off.
//     If the scene already has an OgreAI, that one is used instead and nothing is spawned.
//  2. When the bridge breaks, starts the fight (OgreAI.StartFight) and shows the boss health bar.
//     The ogre also waits by itself while GameManager.CutsceneActive is true.
//  3. Puts a gate (two doors) in front of the exit opening.
//  4. When the ogre dies, a cutscene: the camera leaves the player and shows the exit bridge swinging up, then the gate
//     opening (ExitSeal is removed, the chasm wall's exit door opens), then the exit light coming on (ExitOpening glows,
//     ExitLight on). The camera then returns to the player and a WinTrigger is added just inside the exit corridor.
public class BossFight : MonoBehaviour
{
    [Header("Exit reveal")]
    public float revealDelay = 3f;          // lets the death animation play first
    public float bridgeSwingSeconds = 1.5f;
    public float gateOpenSeconds = 3f;
    public float exitLightFadeSeconds = 1.5f;
    public float cameraTravelSeconds = 1.5f;
    public Color exitGlowColor = new Color(1f, 0.93f, 0.7f);
    public string exitHint = "The way out is open.";

    [Header("Fight lighting")]
    public Color fightLightColor = new Color(1f, 0.72f, 0.45f);
    public float fightLightIntensity = 300f;
    public float fightLightRange = 40f;
    public float fightLightHeight = 12f;     // above the platform
    public float fightLightFadeSeconds = 3f;

    BridgeCollapseCutscene cutscene;
    Transform root;                          // the generated "BossRoom" object
    OgreAI ogre;
    Health ogreHealth;
    BossHealthBar bar;
    bool revealed;

    // the exit light and glow are set up when the scene loads, so turning them on later is only a fade
    Material exitGlowMaterial;
    Light exitLight;
    float exitLightIntensity;

    // exit gate and the cutscene camera
    Transform gate;
    readonly List<Transform> gateHinges = new List<Transform>();
    readonly List<int> gateSides = new List<int>();
    Transform camTransform;
    Transform camParent;
    Vector3 camLocalPos;
    Quaternion camLocalRot;
    readonly List<Renderer> hiddenRenderers = new List<Renderer>();
    readonly List<Light> hiddenLights = new List<Light>();

    void Start()
    {
        cutscene = GetComponent<BridgeCollapseCutscene>();
        if (cutscene == null) { Destroy(this); return; }
        root = transform.parent != null ? transform.parent : transform;

        EnsureNavMesh();
        BuildGate();
        PrepareExit();

        ogre = FindFirstObjectByType<OgreAI>();
        if (ogre == null) ogre = SpawnOgre();
        else PlaceOnNavMesh(ogre);           // an ogre placed in the scene woke up before the NavMesh existed
        if (ogre == null)
        {
            Debug.LogWarning("BossFight: no ogre in the scene and no Ogre Prefab set on BridgeCollapseCutscene.");
            return;
        }

        ogre.active = false;                 // wakes up when the bridge breaks
        StartCoroutine(RoarAfter(1.5f));     // a faint, distant roar as the player arrives (after the fade-in)
        ogreHealth = ogre.GetComponent<Health>();
        ogreHealth.OnDeath.AddListener(OnOgreDied);
        cutscene.onBridgeBroken.AddListener(StartFight);        // the ogre waits by itself while the camera is away
        cutscene.onCutsceneEnded.AddListener(ShowBar);           // the bar appears once the camera is back on the player

        // once the fire has reached the bowl the whole room is lit: add a light over the platform so the ogre's details show
        CoalTrailFire fire = FindFirstObjectByType<CoalTrailFire>();
        if (fire != null) fire.onFireReachedBowl.AddListener(() => StartCoroutine(AddFightLight()));
        // the room is lit and the ogre can finally be seen in the middle of it: it roars
        if (fire != null) fire.onFireReachedBowl.AddListener(() => AudioManager.Play("OgreIntroRoar"));
    }

    IEnumerator RoarAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (ogreHealth != null && !ogreHealth.IsDead) AudioManager.Play("OgreIntroRoar", 0.3f);
    }

    IEnumerator AddFightLight()
    {
        Vector3 center = root.position;
        Transform platform = root.Find("Platform");
        Renderer pr = platform != null ? platform.GetComponentInChildren<Renderer>() : null;
        if (pr != null) center = new Vector3(pr.bounds.center.x, pr.bounds.max.y, pr.bounds.center.z);

        var go = new GameObject("FightLight");
        go.transform.SetParent(root, true);
        go.transform.position = center + Vector3.up * fightLightHeight;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = fightLightColor;
        l.range = fightLightRange;
        l.shadows = LightShadows.None;
        l.intensity = 0f;

        // fade in slowly, like the rest of the room brightening
        for (float t = 0f; t < fightLightFadeSeconds; t += Time.deltaTime)
        {
            l.intensity = Mathf.Lerp(0f, fightLightIntensity, t / fightLightFadeSeconds);
            yield return null;
        }
        l.intensity = fightLightIntensity;
    }

    // the ogre can only walk where there is a NavMesh, so the platform gets its own (it is a separate island)
    void EnsureNavMesh()
    {
        if (FindFirstObjectByType<RuntimeNavMesh>() != null) return;
        Transform platform = root.Find("Platform");
        if (platform != null) platform.gameObject.AddComponent<RuntimeNavMesh>();
        else Debug.LogWarning("BossFight: no Platform under the boss room, so the ogre has no NavMesh.");
    }

    // a NavMeshAgent that was enabled before the NavMesh existed never got placed on it: switch it off and on again
    static void PlaceOnNavMesh(OgreAI o)
    {
        NavMeshAgent agent = o.GetComponent<NavMeshAgent>();
        if (agent == null || agent.isOnNavMesh) return;
        Vector3 pos = o.transform.position;
        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 5f, NavMesh.AllAreas)) pos = hit.position;
        agent.enabled = false;
        o.transform.position = pos;
        agent.enabled = true;
        if (!agent.isOnNavMesh) Debug.LogWarning("BossFight: the ogre is not close enough to the platform's NavMesh, so it cannot move.");
    }

    OgreAI SpawnOgre()
    {
        if (cutscene.ogrePrefab == null) return null;

        Transform platform = root.Find("Platform");
        Vector3 spot = root.position;
        if (platform != null)
        {
            Renderer r = platform.GetComponentInChildren<Renderer>();
            if (r != null) spot = new Vector3(r.bounds.center.x, r.bounds.max.y, r.bounds.center.z);

        }

        if (NavMesh.SamplePosition(spot, out NavMeshHit hit, 3f, NavMesh.AllAreas)) spot = hit.position;

        // face the entry bridge, where the player will arrive from
        Vector3 toBridge = cutscene.bridge != null ? cutscene.bridge.position - spot : Vector3.back;
        toBridge.y = 0f;
        Quaternion facing = toBridge.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toBridge) : Quaternion.identity;

        GameObject go = Instantiate(cutscene.ogrePrefab, spot, facing, root);
        go.name = "Ogre";
        return go.GetComponent<OgreAI>();
    }

    void StartFight()
    {
        if (ogre == null || ogreHealth.IsDead) return;
        ogre.StartFight();
    }

    void ShowBar()
    {
        if (ogreHealth == null || ogreHealth.IsDead || bar != null) return;
        bar = BossHealthBar.Create(ogreHealth, "OGRE");
    }

    void OnOgreDied()
    {
        if (revealed) return;
        revealed = true;
        if (bar != null) bar.Hide(revealDelay);

        // taking the seal out rebuilds a big mesh collider, which makes a hitch: do it now, while the death animation plays
        // and nobody is watching the exit, not in the middle of the cutscene
        Transform seal = root.Find("ExitSeal");
        if (seal != null) seal.gameObject.SetActive(false);

        StartCoroutine(RevealExit());
    }

    // The exit cutscene: the camera leaves the player, the exit bridge swings up, the gate opens, the exit light comes on,
    // then the camera returns to the player.
    IEnumerator RevealExit()
    {
        yield return new WaitForSeconds(revealDelay);

        Camera cam = Camera.main;
        if (cam != null)
        {
            GameManager.CutsceneActive = true;   // freezes the player's input while the camera is away
            HintPopup.Hide();
            camTransform = cam.transform;
            camParent = camTransform.parent;
            camLocalPos = camTransform.localPosition;
            camLocalRot = camTransform.localRotation;
            HideHeldItems(camTransform);
            camTransform.SetParent(null, true);

            GetExitCameraPose(out Vector3 pos, out Quaternion rot);
            yield return Fly(camTransform, pos, rot, null);
            yield return new WaitForSeconds(0.4f);
        }

        // The steps run one straight after the other (no waits in between), and the light starts fading in while the
        // gate is still finishing, so nothing stops and starts again. Camera shake is left out: the camera is detached.

        // 1. the exit bridge swings up from hanging against the platform
        Transform bridge = root.Find("ExitBridge");
        if (bridge != null)
        {
            AudioManager.PlayAt("ExitBridgeRaise", bridge.position, 0.9f);
            Quaternion from = bridge.localRotation;
            for (float t = 0f; t < bridgeSwingSeconds; t += Time.deltaTime)
            {
                bridge.localRotation = Quaternion.Slerp(from, Quaternion.identity, Mathf.SmoothStep(0f, 1f, t / bridgeSwingSeconds));
                yield return null;
            }
            bridge.localRotation = Quaternion.identity;
        }
        if (BossRoomGuards.Current != null) BossRoomGuards.Current.SetExitOpen(true);   // the door in the chasm wall

        // 2. the gate opens; 3. the exit light fades in as the gate finishes
        Coroutine lightFade = null;
        if (gate != null)
        {
            AudioManager.PlayAt("GateOpening", gate.position);
            for (float t = 0f; t < gateOpenSeconds; t += Time.deltaTime)
            {
                SetGateAngle(Mathf.SmoothStep(0f, 90f, t / gateOpenSeconds));
                if (lightFade == null && t >= gateOpenSeconds * 0.7f) lightFade = StartCoroutine(FadeInExit());
                yield return null;
            }
            SetGateAngle(90f);
        }
        if (lightFade == null) lightFade = StartCoroutine(FadeInExit());
        yield return lightFade;

        AddWinTrigger();

        // 4. back to the player
        if (camTransform != null)
        {
            yield return Fly(camTransform, Vector3.zero, Quaternion.identity, camParent);
            RestoreCamera();
        }
        HintPopup.Show(exitHint, 4f);
    }

    // The glow material (with emission switched on) and the exit light are made when the scene loads. Switching on a shader
    // keyword or a new light in the middle of the game makes the frame hitch, so here the light only has to fade in.
    void PrepareExit()
    {
        Transform opening = root.Find("ExitOpening");
        if (opening == null) return;

        Renderer r = opening.GetComponent<Renderer>();
        if (r != null)
        {
            exitGlowMaterial = new Material(r.sharedMaterial);
            exitGlowMaterial.EnableKeyword("_EMISSION");
            if (exitGlowMaterial.HasProperty("_EmissionColor")) exitGlowMaterial.SetColor("_EmissionColor", Color.black);
            r.material = exitGlowMaterial;
        }
        Transform lightT = opening.Find("ExitLight");
        exitLight = lightT != null ? lightT.GetComponent<Light>() : null;
        if (exitLight != null)
        {
            exitLightIntensity = exitLight.intensity;
            exitLight.intensity = 0f;
            exitLight.enabled = true;   // on, but with no brightness, until the fade
        }
    }

    IEnumerator FadeInExit()
    {
        AudioManager.PlayAt("ExitLightTurningOn", exitLight != null ? exitLight.transform.position : root.position);
        Color dark = exitGlowMaterial != null ? exitGlowMaterial.color : Color.black;
        for (float t = 0f; t < exitLightFadeSeconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / exitLightFadeSeconds);
            SetExitBrightness(k, dark);
            yield return null;
        }
        SetExitBrightness(1f, dark);
    }

    void SetExitBrightness(float k, Color dark)
    {
        if (exitLight != null) exitLight.intensity = exitLightIntensity * k;
        if (exitGlowMaterial != null)
        {
            exitGlowMaterial.color = Color.Lerp(dark, exitGlowColor, k);
            if (exitGlowMaterial.HasProperty("_EmissionColor")) exitGlowMaterial.SetColor("_EmissionColor", exitGlowColor * k);
        }
    }

    // ---- the gate in front of the exit opening: two doors that swing open into the room ----

    // built when the scene starts, so the exit is shut from the beginning
    void BuildGate()
    {
        Transform corridor = root.Find("ExitCorridor");
        Renderer cr = corridor != null ? corridor.GetComponent<Renderer>() : null;
        if (cr == null) return;

        Bounds b = cr.bounds;
        float width = b.size.x + 0.4f;
        float height = Mathf.Max(b.size.y, 3f);
        float z = b.min.z - 0.3f;
        float leafWidth = width * 0.5f;

        var iron = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.1f, 0.09f, 0.08f) };
        if (iron.HasProperty("_Metallic")) iron.SetFloat("_Metallic", 0.6f);

        gate = new GameObject("ExitGate").transform;
        gate.SetParent(root, true);
        gate.position = new Vector3(b.center.x, b.min.y, z);

        for (int side = -1; side <= 1; side += 2)   // -1 = left hinge, +1 = right hinge
        {
            var hinge = new GameObject(side < 0 ? "LeftDoor" : "RightDoor").transform;
            hinge.SetParent(gate, false);
            hinge.localPosition = new Vector3(side * width * 0.5f, 0f, 0f);

            var leaf = new GameObject("Leaf").transform;
            leaf.SetParent(hinge, false);
            leaf.localPosition = new Vector3(-side * leafWidth * 0.5f, 0f, 0f);

            // frame rails and bars
            AddBar(leaf, iron, new Vector3(0f, 0.1f, 0f), new Vector3(leafWidth, 0.2f, 0.2f));
            AddBar(leaf, iron, new Vector3(0f, height * 0.5f, 0f), new Vector3(leafWidth, 0.15f, 0.2f));
            AddBar(leaf, iron, new Vector3(0f, height - 0.1f, 0f), new Vector3(leafWidth, 0.2f, 0.2f));
            int bars = Mathf.Max(3, Mathf.RoundToInt(leafWidth / 0.4f));
            for (int i = 0; i < bars; i++)
            {
                float x = Mathf.Lerp(-leafWidth * 0.5f + 0.1f, leafWidth * 0.5f - 0.1f, bars == 1 ? 0.5f : (float)i / (bars - 1));
                AddBar(leaf, iron, new Vector3(x, height * 0.5f, 0f), new Vector3(0.1f, height, 0.15f));
            }

            // one solid box so nobody can squeeze between the bars
            var box = leaf.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, height * 0.5f, 0f);
            box.size = new Vector3(leafWidth, height, 0.3f);

            gateHinges.Add(hinge);
            gateSides.Add(side);
        }
    }

    static void AddBar(Transform parent, Material mat, Vector3 localPos, Vector3 size)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(bar.GetComponent<Collider>());   // the leaf has one collider for all its bars
        bar.transform.SetParent(parent, false);
        bar.transform.localPosition = localPos;
        bar.transform.localScale = size;
        bar.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // The doors swing into the room (toward -Z), not into the corridor: the rock beside the opening is where they would
    // end up the other way. Opened, they stand at right angles to the wall, on either side of the way through.
    void SetGateAngle(float angle)
    {
        for (int i = 0; i < gateHinges.Count; i++)
            gateHinges[i].localRotation = Quaternion.Euler(0f, -gateSides[i] * angle, 0f);
    }

    // ---- cutscene camera ----

    // behind and above the exit bridge's start, looking at the bridge and the gate beyond it
    void GetExitCameraPose(out Vector3 pos, out Quaternion rot)
    {
        Transform bridge = root.Find("ExitBridge");
        Vector3 gatePos = gate != null ? gate.position : root.position + new Vector3(0f, 0f, 22f);
        Vector3 start = bridge != null ? bridge.position : root.position;
        Vector3 forward = gatePos - start;
        forward.y = 0f;
        float dist = forward.magnitude;
        forward = dist > 0.01f ? forward / dist : Vector3.forward;

        pos = start - forward * 6f + Vector3.up * 4f;
        Vector3 look = start + forward * dist * 0.65f + Vector3.up * 1.5f;
        rot = Quaternion.LookRotation(look - pos);
    }

    IEnumerator Fly(Transform ct, Vector3 pos, Quaternion rot, Transform follow)
    {
        Vector3 startPos = ct.position;
        Quaternion startRot = ct.rotation;

        for (float t = 0f; t < cameraTravelSeconds; t += Time.deltaTime)
        {
            if (follow != null)   // the goal is the player's view, which can still move
            {
                pos = follow.TransformPoint(camLocalPos);
                rot = follow.rotation * camLocalRot;
            }
            float k = Mathf.SmoothStep(0f, 1f, t / cameraTravelSeconds);
            ct.SetPositionAndRotation(Vector3.Lerp(startPos, pos, k), Quaternion.Slerp(startRot, rot, k));
            yield return null;
        }
    }

    // the sword and flashlight are children of the camera, so they would fly along with it
    void HideHeldItems(Transform camT)
    {
        foreach (Renderer r in camT.GetComponentsInChildren<Renderer>())
            if (r.enabled) { r.enabled = false; hiddenRenderers.Add(r); }
        foreach (Light l in camT.GetComponentsInChildren<Light>())
            if (l.enabled) { l.enabled = false; hiddenLights.Add(l); }
    }

    void RestoreCamera()
    {
        if (camTransform != null && camParent != null)
        {
            camTransform.SetParent(camParent, false);
            camTransform.localPosition = camLocalPos;
            camTransform.localRotation = camLocalRot;
        }
        camParent = null;
        camTransform = null;
        foreach (Renderer r in hiddenRenderers) if (r != null) r.enabled = true;
        foreach (Light l in hiddenLights) if (l != null) l.enabled = true;
        hiddenRenderers.Clear();
        hiddenLights.Clear();
        GameManager.CutsceneActive = false;
    }

    // if the scene is torn down mid-cutscene, give the camera back to the player
    void OnDestroy()
    {
        if (camParent != null) RestoreCamera();
    }

    // a trigger just inside the exit corridor: walking into it wins the game
    void AddWinTrigger()
    {
        Transform corridor = root.Find("ExitCorridor");
        Renderer cr = corridor != null ? corridor.GetComponent<Renderer>() : null;
        Vector3 center;
        Vector3 size;
        if (cr != null)
        {
            Bounds b = cr.bounds;
            center = new Vector3(b.center.x, b.min.y + 1.5f, b.min.z + 2f);   // just inside the mouth of the corridor
            size = new Vector3(b.size.x, 3f, 2f);
        }
        else
        {
            center = root.position + new Vector3(0f, 1.5f, 24f);
            size = new Vector3(4f, 3f, 2f);
        }

        var go = new GameObject("WinTrigger");
        go.transform.SetParent(root, true);
        go.transform.position = center;
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = size;
        var win = go.AddComponent<WinTrigger>();
        win.title = cutscene.winTitle;
        win.titleSize = cutscene.winTitleSize;
        win.hint = cutscene.winHint;
        win.hintSize = cutscene.winHintSize;
    }
}
