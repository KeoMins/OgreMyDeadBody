using System.Collections;
using UnityEngine;

// LEVEL SCRIPT (boss room). Goes on the invisible wall that rings the middle platform.
// The ogre (and anything else with a normal collider) is stopped by it, so it can never be knocked or walk off the edge.
// The player ignores it, so the player CAN still walk off the edge and fall.
//
// Note: a NavMeshAgent is not stopped by colliders, only by the edge of the NavMesh. The platform is its own island
// in the NavMesh, so an agent stays on it anyway; this wall catches knockback and any non-agent movement.
public class OgreBarrier : MonoBehaviour
{
    Collider[] walls;

    void Start()
    {
        walls = GetComponentsInChildren<Collider>();
        StartCoroutine(IgnorePlayer());
    }

    // the Player is created by a PlayerSpawnPoint at Start and may not exist yet, so wait for it
    IEnumerator IgnorePlayer()
    {
        GameObject player = null;
        while (player == null)
        {
            player = GameObject.FindWithTag("Player");
            if (player == null) yield return null;
        }
        foreach (Collider wall in walls)
            foreach (Collider pc in player.GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(wall, pc);
    }
}
