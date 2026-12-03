using UnityEngine;

// LEVEL SCRIPT (boss room). Added automatically next to BridgeCollapseCutscene when the scene starts, so the scene needs no setup.
// It makes two things impossible that would break the fight:
//
//  1. Crossing the bridge before the room is lit. An invisible gate sits at the start of the entry bridge until the fire
//     has spread all the way (CoalTrailFire > On Fire Reached Bowl). Walking up to it shows a hint.
//  2. Jumping the chasm. An invisible wall ring runs through the middle of the gap between the platform and the ledges.
//     It has a door at each bridge: the entry door is open while the bridge stands and closes when the bridge breaks;
//     the exit door stays closed until you call SetExitOpen(true) (e.g. when the ogre dies, as the new bridge swings up).
//
// Everything is measured from the entry bridge, so it still fits if you swap the bridge for a prefab.
// Other scripts can reach it with BossRoomGuards.Current.
public class BossRoomGuards : MonoBehaviour
{
    public static BossRoomGuards Current;

    [Header("Bridge gate")]
    public string darkHint = "It's too dark to cross. Light the brazier first.";
    public float hintDistance = 3f;

    [Header("Air wall over the chasm")]
    public float wallHeight = 11f;          // from 3 m below the floor to 8 m above it
    public float wallThickness = 0.6f;
    public int wallSegments = 32;
    public float doorMargin = 0.8f;         // extra width of each door beyond the bridge, each side

    BridgeCollapseCutscene cutscene;
    CoalTrailFire fire;
    BoxCollider lightGate;
    BoxCollider entryDoor;
    BoxCollider exitDoor;
    Transform player;
    float nextHint;

    void Start()
    {
        Current = this;
        cutscene = GetComponent<BridgeCollapseCutscene>();
        if (cutscene == null || cutscene.bridge == null) { Destroy(this); return; }

        // measure the entry bridge: its direction from the middle of the room, where it starts and ends, and how wide it is
        Vector3 center = transform.parent != null ? transform.parent.position : Vector3.zero;
        var bounds = new Bounds(cutscene.bridge.position, Vector3.zero);
        bool first = true;
        foreach (Renderer r in cutscene.bridge.GetComponentsInChildren<Renderer>())
        {
            if (first) { bounds = r.bounds; first = false; }
            else bounds.Encapsulate(r.bounds);
        }
        Vector3 flat = bounds.center - center;
        flat.y = 0f;
        if (flat.sqrMagnitude < 0.01f) { Destroy(this); return; }
        Vector3 dir = flat.normalized;                           // from the platform toward the tunnel-side ledge
        Vector3 side = Vector3.Cross(Vector3.up, dir);

        float near = float.MaxValue, far = 0f, width = 0f;
        foreach (Vector3 corner in Corners(bounds))
        {
            Vector3 d = corner - center;
            float along = Vector3.Dot(d, dir);
            near = Mathf.Min(near, along);
            far = Mathf.Max(far, along);
            width = Mathf.Max(width, Mathf.Abs(Vector3.Dot(d, side)));
        }
        width = Mathf.Max(width * 2f, 2f);
        float ring = (near + far) * 0.5f;                        // the wall runs through the middle of the gap

        Transform holder = new GameObject("ChasmAirWall").transform;
        holder.SetParent(transform.parent, true);
        holder.position = center;

        BuildWall(holder, center, dir, ring, width);
        BuildLightGate(holder, center, dir, far, width + doorMargin * 2f + 0.4f);   // as wide as the door in the wall, so nobody jumps past it

        cutscene.onBridgeBroken.AddListener(() => SetEntryOpen(false));
    }

    static Vector3[] Corners(Bounds b)
    {
        var c = new Vector3[8];
        for (int i = 0; i < 8; i++)
            c[i] = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
        return c;
    }

    void BuildWall(Transform holder, Vector3 center, Vector3 dir, float radius, float bridgeWidth)
    {
        float entryAngle = Mathf.Atan2(dir.z, dir.x);
        float doorWidth = bridgeWidth + doorMargin * 2f;
        float doorHalfAngle = Mathf.Asin(Mathf.Min(doorWidth * 0.5f / radius, 0.99f));
        float step = 2f * Mathf.PI / wallSegments;
        float chord = 2f * radius * Mathf.Tan(step * 0.5f);
        float centerY = center.y + wallHeight * 0.5f - 3f;

        for (int i = 0; i < wallSegments; i++)
        {
            float a = entryAngle + i * step;
            float toEntry = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, entryAngle * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
            float toExit = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, entryAngle * Mathf.Rad2Deg + 180f)) * Mathf.Deg2Rad;
            if (toEntry < doorHalfAngle + step * 0.5f || toExit < doorHalfAngle + step * 0.5f) continue;   // the doors go here
            Segment(holder, $"Wall_{i:00}", center, a, radius, centerY, chord + 0.3f);
        }

        // the doors fill the two gaps; a closed door is a solid box, an open one is switched off
        float gapWidth = 2f * radius * Mathf.Tan(doorHalfAngle + step * 0.5f);
        entryDoor = Segment(holder, "EntryDoor", center, entryAngle, radius, centerY, gapWidth);
        exitDoor = Segment(holder, "ExitDoor", center, entryAngle + Mathf.PI, radius, centerY, gapWidth);
        entryDoor.enabled = false;   // open: the bridge stands
        exitDoor.enabled = true;     // closed until the ogre is dead
    }

    BoxCollider Segment(Transform holder, string name, Vector3 center, float angle, float radius, float y, float length)
    {
        var go = new GameObject(name);
        go.transform.SetParent(holder, false);
        go.transform.position = new Vector3(center.x + Mathf.Cos(angle) * radius, y, center.z + Mathf.Sin(angle) * radius);
        go.transform.rotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, 0f);   // local X runs along the edge
        var box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(length, wallHeight, wallThickness);
        return box;
    }

    void BuildLightGate(Transform holder, Vector3 center, Vector3 dir, float far, float width)
    {
        fire = FindFirstObjectByType<CoalTrailFire>();
        if (fire == null) return;   // nothing lights the room, so nothing to wait for

        var go = new GameObject("BridgeLightGate");
        go.transform.SetParent(holder, false);
        go.transform.position = center + dir * (far - 0.8f) + Vector3.up * 2f;
        go.transform.rotation = Quaternion.LookRotation(-dir);
        lightGate = go.AddComponent<BoxCollider>();
        lightGate.size = new Vector3(width, 5f, 0.5f);
        fire.onFireReachedBowl.AddListener(() => { if (lightGate != null) lightGate.enabled = false; });
    }

    void Update()
    {
        if (lightGate == null || !lightGate.enabled) return;   // lit, or no gate
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            player = p.transform;
        }
        if (Time.time < nextHint) return;
        Vector3 d = lightGate.transform.position - player.position;
        d.y = 0f;
        if (d.magnitude <= hintDistance)
        {
            HintPopup.Show(darkHint, 2f);
            nextHint = Time.time + 3f;
        }
    }

    // The bridge breaking closes the door on the entry side. Call SetEntryOpen(true) if a new bridge is built there.
    public void SetEntryOpen(bool open)
    {
        if (entryDoor != null) entryDoor.enabled = !open;
    }

    // Opens or closes the wall's door on the exit side. Open it when the ogre is dead and the new bridge swings up.
    public void SetExitOpen(bool open)
    {
        if (exitDoor != null) exitDoor.enabled = !open;
    }
}
