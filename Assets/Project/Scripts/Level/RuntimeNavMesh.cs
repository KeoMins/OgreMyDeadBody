using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// LEVEL SCRIPT (Keo). Builds the NavMesh for this room every time the scene loads, so you never have to click Bake.
// Put it on the object that holds the room's floor/wall meshes (it uses that object and its children only).
// Mobs (and the player) are not part of the NavMesh, so nothing gets cut out of the floor where they stand.
[DefaultExecutionOrder(-1000)]
public class RuntimeNavMesh : MonoBehaviour
{
    [Tooltip("Extra space around the room's bounds that is included in the NavMesh.")]
    public float padding = 5f;

    [Tooltip("Extra objects that must block the mobs (e.g. the cabin and its furniture). They are part of the NavMesh even though they are not children of this object.")]
    public Transform[] extraGeometry;

    NavMeshData data;
    NavMeshDataInstance instance;

    void Awake()
    {
        var sources = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(transform, ~0, NavMeshCollectGeometry.RenderMeshes, 0,
                                      new List<NavMeshBuildMarkup>(), sources);

        Bounds bounds = new Bounds(transform.position, Vector3.zero);
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);

        if (extraGeometry != null)
        {
            foreach (Transform extra in extraGeometry)
            {
                if (extra == null) continue;
                // CollectSources clears the list it is given, so collect into a temp list and append
                var extraSources = new List<NavMeshBuildSource>();
                NavMeshBuilder.CollectSources(extra, ~0, NavMeshCollectGeometry.RenderMeshes, 0,
                                              new List<NavMeshBuildMarkup>(), extraSources);
                sources.AddRange(extraSources);
                foreach (Renderer r in extra.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
            }
        }

        bounds.Expand(padding * 2f);

        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);   // the default "Humanoid" agent
        data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        instance = NavMesh.AddNavMeshData(data);

        if (sources.Count == 0) Debug.LogWarning("RuntimeNavMesh: no geometry found under " + name);
    }

    void OnDestroy()
    {
        if (instance.valid) instance.Remove();
    }
}
