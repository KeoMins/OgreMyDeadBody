using UnityEngine;
using UnityEngine.AI;
using System.Collections;

// Boss: for now it only chases the player
public class OgreAI : MonoBehaviour
{
    public float moveSpeed = 2.5f;
    public float punchRange = 3.5f;
    public bool active = true;   // can be turned off until the fight starts

    public Transform body; // tilts to show the punch incoming
    public int punchDamage = 25; 
    public float windUpTime = 1f; // warning time so the player can dodge
    public float recoverTime = 1.5f; // pause after a punch
    public float turnSpeed = 3f;

    Health playerHealth;
    bool punching;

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
            playerHealth = p.GetComponent<Health>();
        }

        if (punching) return;   // finish the punch before doing anything else

        if (FlatDistance() <= punchRange && !playerHealth.IsDead)
        {
            agent.isStopped = true;
            StartCoroutine(Punch());
        }
        else
        {
            agent.isStopped = false;
            agent.SetDestination(player.position);
        }
    }

        IEnumerator Punch()
    {
        punching = true;
        body.localRotation = Quaternion.Euler(-20f, 0f, 0f);   // lean back

        // slowly turn toward the player during the wind-up
        for (float t = 0; t < windUpTime; t += Time.deltaTime)
        {
            Vector3 direction = player.position - transform.position;
            direction.y = 0f;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
            yield return null;
        }

        body.localRotation = Quaternion.Euler(25f, 0f, 0f);    // slam forward

        // only hits if the player is still close and in front
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        if (FlatDistance() <= punchRange + 0.5f && Vector3.Angle(transform.forward, toPlayer) < 45f)
            playerHealth.TakeDamage(punchDamage);

        yield return new WaitForSeconds(recoverTime);
        body.localRotation = Quaternion.identity;
        punching = false;
    }

    // distance to the player, ignoring height
    float FlatDistance()
    {
        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }

    
}