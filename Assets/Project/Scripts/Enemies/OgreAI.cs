using UnityEngine;
using UnityEngine.AI;

// Boss: for now it only chases the player
public class OgreAI : MonoBehaviour
{
    public float moveSpeed = 2.5f;
    public float punchRange = 3.5f;
    public bool active = true;   // can be turned off until the fight starts

    NavMeshAgent agent;
    Transform player;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = moveSpeed;
        agent.stoppingDistance = punchRange - 0.5f;   // stop a bit inside punching range
    }

    public void StartFight()
    {
        active = true;
    }

    void Update()
    {
        if (!active || GameManager.CutsceneActive) return;
        if (!agent.isOnNavMesh) return;   // avoids errors if it isn't on the NavMesh

        // the player spawns after the scene starts, so keep looking until found
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p == null) return;
            player = p.transform;
        }

        agent.SetDestination(player.position);
    }
}