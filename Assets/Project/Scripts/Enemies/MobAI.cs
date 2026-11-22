using UnityEngine;
using UnityEngine.AI;

public class MobAI : MonoBehaviour
{
    enum State { Patrol, Chase }

    public Transform[] patrolPoints;
    public float walkSpeed = 2f;
    public float runSpeed = 4f;
    public float detectRange = 8f;
    public float loseRange = 12f;
    public float attackRange = 1.5f;
    public int attackDamage = 10;
    public float attackCooldown = 1f;   // seconds between hits

    NavMeshAgent agent;
    Transform player;
    Health playerHealth;
    Health myHealth;
    State state = State.Patrol;
    int currentPoint = 0;
    float lastAttackTime = -99f;
    bool dead = false;

        void Start()
    {

        agent = GetComponent<NavMeshAgent>();
        agent.speed = walkSpeed;
        myHealth = GetComponent<Health>();
        myHealth.OnDeath.AddListener(Die);   // run Die() when this mob's health hits 0

        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
            playerHealth = player.GetComponent<Health>();
        }

        GoToPoint();
    }

    void Update()
    {
        if (dead || player == null) return;

        float distance = Vector3.Distance(transform.position, player.position);

        if (state == State.Patrol)
        {
            Patrol();
            if (distance < detectRange)
            {
                state = State.Chase;
                agent.speed = runSpeed;
            }
        }
        else if (state == State.Chase)
        {
            if (distance <= attackRange)
            {
                agent.isStopped = true;   // stand still while attacking
                Attack();
            }
            else
            {
                agent.isStopped = false; // start moving again
                agent.SetDestination(player.position);
            }

            if (distance > loseRange)
            {
                state = State.Patrol;
                agent.speed = walkSpeed;
                GoToPoint();
            }
        }
    }

    void Patrol()
    {

        if (patrolPoints.Length == 0) return;   // no points set, so stand still

        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            currentPoint = (currentPoint + 1) % patrolPoints.Length;
            GoToPoint();
        }
    }

    void GoToPoint()
    {

        if (patrolPoints.Length == 0) return;   // no points set, so stand still

        agent.SetDestination(patrolPoints[currentPoint].position);
    }

    void Attack()
    {
        if (playerHealth.IsDead) return;
        if (Time.time - lastAttackTime < attackCooldown) return;   // still waiting between hits

        lastAttackTime = Time.time;
        playerHealth.TakeDamage(attackDamage);
        Debug.Log("Player health: " + playerHealth.CurrentHealth);
    }

    void Die()
    {
        dead = true;
        agent.isStopped = true;
        Destroy(gameObject, 1f);   // remove the mob after one second
    }

    // temporary, for testing: right-click the component in Play mode
    [ContextMenu("Test Damage")]
    void TestDamage()
    {
        myHealth.TakeDamage(10);
    }
}