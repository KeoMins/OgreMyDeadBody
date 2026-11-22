using UnityEngine;
using UnityEngine.AI;

public class MobAI : MonoBehaviour
{
    enum State { Patrol, Chase }   // the two modes the mob can be in

    public Transform[] patrolPoints;   // set in the Inspector
    public float walkSpeed = 2f;
    public float runSpeed = 4f;
    public float detectRange = 8f;   // distance where the mob notices the player
    public float loseRange = 12f;    // distance where the mob gives up the chase

    NavMeshAgent agent;
    Transform player;
    State state = State.Patrol;
    int currentPoint = 0;   // which patrol point the mob is heading to

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = walkSpeed;
        player = GameObject.FindWithTag("Player").transform;   // finds the player by tag
        GoToPoint();
    }

    void Update()
    {
        float distance = Vector3.Distance(transform.position, player.position);

        if (state == State.Patrol)
        {
            Patrol();
            if (distance > detectRange)   // check detect range
            {
                state = State.Chase;
                agent.speed = runSpeed;
            }
        }
        else if (state == State.Chase)
        {
            agent.SetDestination(player.position);   // keep updating the target as the player moves
            if (distance > loseRange)   // player got far enough away
            {
                state = State.Patrol;
                agent.speed = walkSpeed;
                GoToPoint();
            }
        }
    }

    void Patrol()
    {
        // when the mob reaches its point, pick the next one
        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            currentPoint = (currentPoint + 1) % patrolPoints.Length;   // % loops back to the first point
            GoToPoint();
        }
    }

    void GoToPoint()
    {
        agent.SetDestination(patrolPoints[currentPoint].position);
    }
}