using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// LEVEL SCRIPT (boss room). Goes on the TorchSpot object, which holds the torch hanging on the tunnel wall.
// Look at it and press E: a lit torch appears in the player's hand (only a small, dim light) and the wall torch goes out.
//
// Inspector:
//   Held Torch Prefab   the torch model that appears in the hand
//   Fire Prefab         the flame that sits on top of it
// The torch in the hand is remembered in TorchPickup.Held, so BrazierThrow knows when the player has it.
// After a death/respawn the scene reloads but the Player survives, so the old torch is taken away again here.
public class TorchPickup : MonoBehaviour
{
    // the torch currently in the player's hand (null if none)
    public static GameObject Held;

    public UnityEvent onPickedUp;

    [Header("Prefabs")]
    public GameObject heldTorchPrefab;
    public GameObject firePrefab;

    [Header("Pickup")]
    public float pickupRange = 3f;      // meters from the torch

    [Header("In the hand (relative to the camera)")]
    [Tooltip("Where the bottom (handle end) of the torch is, relative to the camera: x right, y up, z forward.")]
    public Vector3 handPosition = new Vector3(-0.4f, -0.45f, 0.75f);
    [Tooltip("Extra tilt in degrees. (0,0,0) holds the torch straight up and down.")]
    public Vector3 heldTilt = Vector3.zero;
    public float heldLength = 0.6f;      // longest side of the torch model, meters
    [Tooltip("1 = the flame is the same size relative to the torch as on the wall torch.")]
    public float fireScale = 1f;

    [Header("Light from the held torch (kept small on purpose)")]
    public float heldLightIntensity = 4f;
    public float heldLightRange = 9f;

    Transform player;

    void Start()
    {
        // a leftover torch from before a respawn: the room is fresh again, so the player has to find it again
        if (Held != null)
        {
            Destroy(Held);
            Held = null;
        }
        if (GameManager.Instance != null) GameManager.Instance.hasTorch = false;
    }

    void Update()
    {
        if (GameManager.InputBlocked) return;   // paused, dead or in a cutscene
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            player = p.transform;
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 center = transform.position;
        Vector3 near = center;
        if (HeldItem.TryGetBounds(transform, out Bounds bounds)) { center = bounds.center; near = bounds.ClosestPoint(player.position); }

        bool close = Vector3.Distance(player.position, near) <= pickupRange;
        if (!close || !InteractPrompt.IsLookingAt(cam.transform, center))
        {
            InteractPrompt.Hide(this);
            return;
        }

        InteractPrompt.Show(this, "Press E to take the torch");

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame) PickUp(cam);
    }

    void PickUp(Camera cam)
    {
        InteractPrompt.Hide(this);

        // build the torch at the origin first, so it is easy to measure and stand up, then move it into the hand
        var root = new GameObject("HeldTorch");
        float shrink = 1f;
        Vector3 top = Vector3.up * heldLength;
        if (heldTorchPrefab != null)
        {
            GameObject model = Instantiate(heldTorchPrefab, root.transform);
            model.transform.localPosition = Vector3.zero;
            foreach (Collider c in model.GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            // Stand the torch straight up. The model itself is posed at an angle, so its real shaft direction is measured
            // from its vertices (the mesh needs Read/Write enabled in its import settings) and rotated to vertical.
            if (TryGetUprightRotation(model.transform, out Quaternion upright)) model.transform.rotation = upright * model.transform.rotation;
            else Debug.LogWarning("TorchPickup: could not measure the torch mesh. Turn on Read/Write in the torch model's import settings so it can be stood upright.");

            if (HeldItem.TryGetBounds(root.transform, out Bounds b))
            {
                shrink = heldLength / Mathf.Max(b.size.x, b.size.y, b.size.z, 0.0001f);
                model.transform.localScale *= shrink;
            }

            // the handle end sits at the root's origin, so the torch is held by its handle
            if (HeldItem.TryGetBounds(root.transform, out Bounds sized))
            {
                model.transform.position -= new Vector3(sized.center.x, sized.min.y, sized.center.z);
                if (HeldItem.TryGetBounds(root.transform, out Bounds placed)) top = new Vector3(placed.center.x, placed.max.y, placed.center.z);
            }
        }

        // the flame sits on top, the same size relative to the torch as on the wall
        var firePoint = new GameObject("FirePoint").transform;
        firePoint.SetParent(root.transform, false);
        firePoint.position = top;
        GameObject fire = FireEffects.Spawn(firePrefab, firePoint, shrink * fireScale);
        if (fire != null) FireEffects.SetFlameLight(fire, heldLightIntensity, heldLightRange);   // the light the player sees by

        root.transform.SetParent(cam.transform, false);
        root.transform.localPosition = handPosition;
        root.transform.localRotation = Quaternion.Euler(heldTilt);

        // the torch leaves the wall completely: it is only in the hand now
        foreach (Transform child in transform) child.gameObject.SetActive(false);

        Held = root;
        AudioManager.Play("ItemPickup");
        if (GameManager.Instance != null) GameManager.Instance.hasTorch = true;
        onPickedUp?.Invoke();
        enabled = false;
    }

    // Finds the torch's long axis (the direction its vertices are most spread along), works out which end is the head
    // (the wider end, where the flame goes), and returns the rotation that points the head straight up.
    static bool TryGetUprightRotation(Transform model, out Quaternion rotation)
    {
        rotation = Quaternion.identity;
        var pts = new List<Vector3>();
        var verts = new List<Vector3>();
        foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>())
        {
            Mesh m = mf.sharedMesh;
            if (m == null || !m.isReadable) continue;
            m.GetVertices(verts);
            foreach (Vector3 v in verts) pts.Add(mf.transform.TransformPoint(v));
        }
        if (pts.Count < 8) return false;

        Vector3 mean = Vector3.zero;
        foreach (Vector3 p in pts) mean += p;
        mean /= pts.Count;

        float xx = 0, xy = 0, xz = 0, yy = 0, yz = 0, zz = 0;
        foreach (Vector3 p in pts)
        {
            Vector3 d = p - mean;
            xx += d.x * d.x; xy += d.x * d.y; xz += d.x * d.z;
            yy += d.y * d.y; yz += d.y * d.z; zz += d.z * d.z;
        }
        Vector3 axis = new Vector3(1f, 1.3f, 0.7f).normalized;   // power iteration finds the direction of greatest spread
        for (int i = 0; i < 40; i++)
        {
            axis = new Vector3(xx * axis.x + xy * axis.y + xz * axis.z,
                               xy * axis.x + yy * axis.y + yz * axis.z,
                               xz * axis.x + yz * axis.y + zz * axis.z).normalized;
        }

        float tMin = float.MaxValue, tMax = float.MinValue;
        foreach (Vector3 p in pts)
        {
            float t = Vector3.Dot(p - mean, axis);
            tMin = Mathf.Min(tMin, t);
            tMax = Mathf.Max(tMax, t);
        }
        float span = tMax - tMin;
        float lowSum = 0f, highSum = 0f;
        int lowN = 0, highN = 0;
        foreach (Vector3 p in pts)
        {
            Vector3 d = p - mean;
            float t = Vector3.Dot(d, axis);
            float radial = (d - axis * t).magnitude;
            if (t < tMin + span * 0.2f) { lowSum += radial; lowN++; }
            else if (t > tMax - span * 0.2f) { highSum += radial; highN++; }
        }
        float lowWidth = lowN > 0 ? lowSum / lowN : 0f;
        float highWidth = highN > 0 ? highSum / highN : 0f;
        Vector3 headDirection = highWidth >= lowWidth ? axis : -axis;
        rotation = Quaternion.FromToRotation(headDirection, Vector3.up);
        return true;
    }
}
