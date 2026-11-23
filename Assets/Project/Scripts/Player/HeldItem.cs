using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Helper used by SwordPickup / FlashlightPickup.
// Takes the visual models that are children of a pickup in the scene (your imported assets) and
// re-parents them into the player's hand, auto-sized and auto-oriented so the long side points forward.
public static class HeldItem
{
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
                              float length, Vector3 center, Vector3 eulerOffset)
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
            Vector3 worldAxis = main.transform.TransformDirection(axis);
            holder.rotation = Quaternion.FromToRotation(worldAxis, hand.forward) * holder.rotation;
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

        return true;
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
