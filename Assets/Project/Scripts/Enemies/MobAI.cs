using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Patrols (or stands still), chases the player when close, and attacks with a sword swing.
// Optional extras if present on the mob: an Animator (see "Animator" below) for the skeleton.
public class MobAI : MonoBehaviour
{
    enum State { Patrol, Chase }

    public Transform[] patrolPoints;
    public float walkSpeed = 2f;
    public float runSpeed = 4f;
    public float detectRange = 8f;
    [Tooltip("If on, the mob only notices the player when nothing solid (walls, cabin) is between them. Turn off for mobs that should sense the player through walls.")]
    public bool requireLineOfSight = true;
    public float eyeHeight = 1.5f;      // where the mob 'looks' from, for the line-of-sight check
    [Tooltip("Optional trigger collider. If set, the mob only notices the player while the player is inside it (e.g. in front of a cabin doorway).")]
    public Collider wakeZone;
    [Tooltip("Optional field of view in degrees. If above 0, the mob only notices the player when they are inside this cone in front of it. 0 = notices all around.")]
    [Range(0f, 360f)] public float viewAngle = 0f;
    public float loseRange = 12f;
    public float attackRange = 1.5f;
    public int attackDamage = 10;
    public float attackCooldown = 1f;   // seconds between attacks (start of one swing to start of the next)

    [Header("Attack timing")]
    public float attackHitDelay = 0.5f; // seconds from the start of the swing until the hit lands
    public float turnSpeed = 8f;        // how fast it turns to face the player
    public float corpseSeconds = 1.6f;    // how long the body stays after dying

    [Header("Footsteps")]
    public float stride = 1.6f;   // metres walked between footstep sounds

    [Header("Animator (optional)")]
    public RuntimeAnimatorController animatorController;   // assigned at runtime, so no prefab wiring is needed
    // Animator parameters used: Speed (float), Attack (trigger), Die (trigger)

    NavMeshAgent agent;
    Animator animator;
    Transform player;
    Health playerHealth;
    Health myHealth;
    State state = State.Patrol;
    int currentPoint = 0;
    float lastAttackTime = -99f;
    bool attacking;
    bool dead = false;
    float stepDistance;
    int lastHealthValue;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = walkSpeed;
        myHealth = GetComponent<Health>();
        myHealth.OnDeath.AddListener(Die);   // run Die() when this mob's health hits 0
        lastHealthValue = myHealth.CurrentHealth;
        myHealth.OnHealthChanged.AddListener(HurtSound);

        animator = GetComponentInChildren<Animator>();
        if (animator != null && animatorController != null) animator.runtimeAnimatorController = animatorController;

        EnsureOnNavMesh();
        FindPlayer();

        GoToPoint();
    }

    void Update()
    {
        if (dead) return;
        if (player == null) { FindPlayer(); if (player == null) return; }   // the player may spawn after this mob
        if (!agent.isOnNavMesh) { if (!EnsureOnNavMesh()) return; GoToPoint(); }

        if (animator != null)
            animator.SetFloat("Speed", agent.velocity.magnitude, 0.1f, Time.deltaTime);

        // same idea as the player's footsteps: count distance covered, so the pace
        // follows patrolling vs chasing without a separate timer
        stepDistance += agent.velocity.magnitude * Time.deltaTime;
        if (stepDistance >= stride)
        {
            stepDistance = 0f;
            AudioManager.PlayAt("SkeletonFootstep", transform.position, 0.4f);
        }

        // in the middle of a swing: stand still and keep facing the player
        if (attacking)
        {
            agent.isStopped = true;
            FacePlayer();
            return;
        }

        float distance = FlatDistance(transform.position, player.position);

        if (state == State.Patrol)
        {
            Patrol();
            if (distance < detectRange && CanSeePlayer())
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
                FacePlayer();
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
                agent.isStopped = false;
                GoToPoint();
            }
        }
    }

    static readonly RaycastHit[] sightHits = new RaycastHit[16];

    // true if no wall/prop blocks the line from the mob's eyes to the player's camera
    bool CanSeePlayer()
    {
        // only wakes up while the player is in the wake zone
        if (wakeZone != null && (Vector3)wakeZone.ClosestPoint(player.position) != player.position) return false;

        // only wakes up if it is actually facing the player
        if (viewAngle > 0f)
        {
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (toPlayer.sqrMagnitude > 0.001f && Vector3.Angle(forward, toPlayer) > viewAngle * 0.5f) return false;
        }

        if (!requireLineOfSight) return true;

        Vector3 from = transform.position + Vector3.up * eyeHeight;
        Camera cam = Camera.main;
        Vector3 to = cam != null ? cam.transform.position : player.position + Vector3.up * 0.5f;

        Vector3 dir = to - from;
        float dist = dir.magnitude;
        if (dist < 0.01f) return true;

        // check both ways: a ray starting inside a mesh collider (like a tent) passes through its walls
        // from the inside, so the ray from the player's side is what catches those
        return !Blocked(from, to) && !Blocked(to, from);
    }

    bool Blocked(Vector3 start, Vector3 end)
    {
        Vector3 dir = end - start;
        float dist = dir.magnitude;
        if (dist < 0.01f) return false;

        int count = Physics.RaycastNonAlloc(start, dir / dist, sightHits, dist, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Transform t = sightHits[i].transform;
            if (t.IsChildOf(transform) || t.IsChildOf(player) || player.IsChildOf(t)) continue;   // ignore self and the player
            return true;   // something else is in the way
        }
        return false;
    }

    void FindPlayer()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject == null) return;
        player = playerObject.transform;
        playerHealth = player.GetComponent<Health>();
    }

    // The agent can start off the NavMesh (for example if the NavMesh was built a moment after it spawned).
    bool EnsureOnNavMesh()
    {
        if (agent.isOnNavMesh) return true;
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
            return agent.isOnNavMesh;
        }
        if (Time.frameCount % 300 == 0)
            Debug.LogWarning(name + ": no NavMesh found near this mob, so it can't move.", this);
        return false;
    }

    void Patrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;   // no points set, so stand still

        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            currentPoint = (currentPoint + 1) % patrolPoints.Length;
            GoToPoint();
        }
    }

    void GoToPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;   // no points set, so stand still

        agent.SetDestination(patrolPoints[currentPoint].position);
    }

    // distance ignoring height (the player's pivot is at waist height, the mob's is at its feet)
    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void FacePlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
    }

    void Attack()
    {
        if (playerHealth == null || playerHealth.IsDead) return;
        if (Time.time - lastAttackTime < attackCooldown) return;   // still waiting between attacks

        lastAttackTime = Time.time;
        StartCoroutine(SwingRoutine());
    }

    // swing animation starts now, the damage lands attackHitDelay seconds later
    // (only if the player is still close enough, so stepping back dodges the hit)
    IEnumerator SwingRoutine()
    {
        attacking = true;
        if (animator != null) animator.SetTrigger("Attack");
        AudioManager.PlayAt("SkeletonAttack", transform.position, 0.4f);

        yield return new WaitForSeconds(attackHitDelay);

        if (!dead && playerHealth != null && !playerHealth.IsDead &&
            FlatDistance(transform.position, player.position) <= attackRange + 0.75f)
        {
            playerHealth.TakeDamage(attackDamage);
            CameraShake.Shake(0.2f, 0.06f);
            
        }

        // let the rest of the swing play out before moving again
        yield return new WaitForSeconds(0.6f);
        attacking = false;
    }

    // fires for healing too, and once more on the killing blow - Die() covers that one
    void HurtSound(int current, int max)
    {
        if (current < lastHealthValue && current > 0) AudioManager.PlayAt("SkeletonHurt", transform.position);
        lastHealthValue = current;
    }

    void Die()
    {
        dead = true;
        StopAllCoroutines();
        AudioManager.PlayAt("SkeletonDeath", transform.position, 0.6f);
        if (agent.isOnNavMesh) agent.isStopped = true;
        if (animator != null) animator.SetTrigger("Die");

        // the body shouldn't block the player or be hit again
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;

        Destroy(gameObject, corpseSeconds);
    }

}
