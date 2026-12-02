using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Helper used by SwordPickup / FlashlightPickup.
// Takes the visual models that are children of a pickup in the scene (your imported assets) and
// re-parents them into the player's hand, auto-sized and auto-oriented so the long side points forward.
public static class HeldItem
{
    // faint warm glow for the held sword so it stays visible in the dark (HDR color)
    public static readonly Color SwordGlow = new Color(1f, 0.85f, 0.6f) * 1.3f;

    // Makes every renderer under "root" faintly self-lit, using its own texture as the glow map so the
    // detail stays visible. Works on material copies, so the shared material asset is not changed.
    public static void AddGlow(Transform root, Color glow)
    {
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material m in r.materials)   // .materials makes per-renderer copies
            {
                if (!m.HasProperty("_EmissionColor")) continue;
                Texture tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : m.mainTexture;
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                if (tex != null) m.SetTexture("_EmissionMap", tex);
                m.SetColor("_EmissionColor", glow);
            }
        }
    }

    // Union of every renderer's bounds under "root" (world space). Returns false if there are none.
    public static bool TryGetBounds(Transform root, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
        {
            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return found;
    }

    // Moves all children of "pickup" into a new holder under "hand".
    //   length:      the longest side of the held model, in meters
    //   center:      where the middle of the model sits, in the hand's local space
    //   eulerOffset: extra rotation in the hand's space (use (0,180,0) if the model is held backwards)
    // Returns false (and does nothing) if the pickup has no visual children.
    public static bool Attach(Transform pickup, Transform hand, string holderName,
                              float length, Vector3 center, Vector3 eulerOffset, Color? glow = null, bool orientAsBlade = false)
    {
        if (!TryGetBounds(pickup, out _)) return false;

        // hide any placeholder visuals already on the hand (e.g. the grey Blade cube)
        foreach (Renderer r in hand.GetComponentsInChildren<Renderer>()) r.enabled = false;

        var holder = new GameObject(holderName).transform;
        holder.SetParent(hand, false);

        var children = new List<Transform>();
        foreach (Transform child in pickup) children.Add(child);
        foreach (Transform child in children) child.SetParent(holder, true);

        // the held copy must not collide, cast shadows (it would block the flashlight beam), or light the scene
        foreach (Collider c in holder.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (Light l in holder.GetComponentsInChildren<Light>(true)) l.enabled = false;
        foreach (Renderer r in holder.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // 1. rotate so the model's longest axis points along the hand's forward
        Renderer main = LargestRenderer(holder);
        if (main != null)
        {
            Vector3 size = main.localBounds.size;
            Vector3 axis = size.x >= size.y && size.x >= size.z ? Vector3.right
                         : size.y >= size.z ? Vector3.up : Vector3.forward;
            // for a sword, make the TIP (not the hilt) point forward
            float tipSign = orientAsBlade ? TipDirection(main, axis) : 1f;
            Vector3 worldAxis = main.transform.TransformDirection(axis * tipSign);
            holder.rotation = Quaternion.FromToRotation(worldAxis, hand.forward) * holder.rotation;

            // for a sword, also turn it around its own length so the flat of the blade faces the player
            if (orientAsBlade)
            {
                Vector3 thin = size.x <= size.y && size.x <= size.z ? Vector3.right
                             : size.y <= size.z ? Vector3.up : Vector3.forward;
                Vector3 normal = Vector3.ProjectOnPlane(main.transform.TransformDirection(thin), hand.forward);
                if (normal.sqrMagnitude > 0.0001f)
                {
                    float angle = Vector3.SignedAngle(normal, hand.up, hand.forward);   // hand.up is toward the camera
                    if (angle > 90f) angle -= 180f; else if (angle < -90f) angle += 180f;   // either face works, take the shorter turn
                    holder.rotation = Quaternion.AngleAxis(angle, hand.forward) * holder.rotation;
                }
            }
        }
        holder.rotation = hand.rotation * Quaternion.Euler(eulerOffset) * Quaternion.Inverse(hand.rotation) * holder.rotation;

        // 2. scale so the longest side equals "length"
        if (TryGetBounds(holder, out Bounds b))
        {
            float longest = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (longest > 0.0001f) holder.localScale *= length / longest;
        }

        // 3. move so the middle of the model lands on "center" in the hand's space
        if (TryGetBounds(holder, out b))
            holder.position += hand.TransformPoint(center) - b.center;

        if (glow.HasValue) AddGlow(holder, glow.Value);

        return true;
    }

    // +1 if the pointy end (the tip) is at the positive end of the model's long axis, -1 if at the negative end.
    // The tip is the end that is thinner. Needs a readable mesh (Read/Write on in the model's import settings).
    static float TipDirection(Renderer r, Vector3 longAxis)
    {
        var mf = r.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return 1f;

        Mesh mesh = mf.sharedMesh;
        Vector3 size = mesh.bounds.size;
        int L = longAxis == Vector3.right ? 0 : longAxis == Vector3.up ? 1 : 2;
        int T = (L == 0) ? (size.y <= size.z ? 1 : 2) : (L == 1) ? (size.x <= size.z ? 0 : 2) : (size.x <= size.y ? 0 : 1);   // thinnest of the other two

        Vector3[] v = mesh.vertices;
        float lo = float.MaxValue, hi = float.MinValue;
        foreach (Vector3 p in v) { lo = Mathf.Min(lo, p[L]); hi = Mathf.Max(hi, p[L]); }
        float cut = (hi - lo) * 0.1f;

        float lowMin = float.MaxValue, lowMax = float.MinValue, highMin = float.MaxValue, highMax = float.MinValue;
        foreach (Vector3 p in v)
        {
            if (p[L] < lo + cut) { lowMin = Mathf.Min(lowMin, p[T]); lowMax = Mathf.Max(lowMax, p[T]); }
            if (p[L] > hi - cut) { highMin = Mathf.Min(highMin, p[T]); highMax = Mathf.Max(highMax, p[T]); }
        }
        return (highMax - highMin) <= (lowMax - lowMin) ? 1f : -1f;   // the thinner end is the tip
    }

    static Renderer LargestRenderer(Transform root)
    {
        Renderer best = null;
        float bestSize = 0f;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
        {
            float s = r.bounds.size.sqrMagnitude;
            if (s > bestSize) { bestSize = s; best = r; }
        }
        return best;
    }
}
