using UnityEngine;
using UnityEngine.AI;

public class MobAI : MonoBehaviour
{
    public Transform[] patrolPoints;
    public float walkSpeed = 2f;

    NavMeshAgent agent;
    int currentPoint = 0;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = walkSpeed;
        agent.SetDestination(patrolPoints[currentPoint].position);
    }

    void Update()
    {
        // when close to the point, go to the next one
        if(!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            currentPoint = (currentPoint + 1) % patrolPoints.Length;
            agent.SetDestination(patrolPoints[currentPoint].position);
        }
    }
}
