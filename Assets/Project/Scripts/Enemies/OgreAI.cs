using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Boss: chases the player, punches, and kneels when its leg is broken
public class OgreAI : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 2.5f;
    public float turnSpeed = 3f;
    public bool active = true;       // can be turned off until the fight starts

    [Header("Punch")]
    public Transform body;           // hitbox lowers after Ogre kneels
    public float punchRange = 3.5f;
    public int punchDamage = 25;
    public float windUpTime = 1f;    // warning time so the player can dodge
    public float recoverTime = 1.5f; // pause after a punch

    [Header("Weak points")]
    public Health leg;
    public Health eye;
    public float kneelTime = 8f;     // how long the eye can be hit
    public float kneelDrop = 1.2f;   // how far it sinks when kneeling
    public int roundsToKill = 3;

    [Header("Stomp")]
    public float stompInterval = 0.8f;   // seconds between footstep shakes
    float nextStomp;

    NavMeshAgent agent;
    Transform player;
    Health playerHealth;
    Health bossHealth;
    bool punching;
    bool kneeling;

    Animator animator;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = moveSpeed;
        agent.stoppingDistance = punchRange - 0.5f;   // stop a bit inside punching range

        bossHealth = GetComponent<Health>();
        animator = GetComponentInChildren<Animator>(); // model child
        eye.GetComponent<Collider>().enabled = false;   // eye is protected while standing
        leg.OnDeath.AddListener(OnLegBroken);
        bossHealth.OnDeath.AddListener(Die);
    }

    // called from a UnityEvent, for example when the bridge cutscene ends
    public void StartFight()
    {
        active = true;
    }

    void Update()
    {

        // switch between idle and walk animation
        animator.SetFloat("Speed", agent.velocity.magnitude);

        if (bossHealth.IsDead || kneeling) return;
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
            agent.velocity = Vector3.zero; // stops sliding immediately

            StartCoroutine(Punch());
        }
        else
        {
            agent.isStopped = false;
            agent.SetDestination(player.position);

            if (agent.velocity.magnitude > 0.5f && Time.time >= nextStomp)
            {
                CameraShake.Shake(0.15f, 0.04f);
                nextStomp = Time.time + stompInterval;
            }
        }
    }

    IEnumerator Punch()
    {
        punching = true;
        animator.SetTrigger("Punch");

        // slowly turn toward the player during the wind-up
        for (float t = 0; t < windUpTime; t += Time.deltaTime)
        {
            Vector3 direction = player.position - transform.position;
            direction.y = 0f;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
            yield return null;
        }


        CameraShake.Shake(0.3f, 0.12f);

        // only hits if the player is still close and in front
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        if (FlatDistance() <= punchRange + 0.5f && Vector3.Angle(transform.forward, toPlayer) < 45f)
            playerHealth.TakeDamage(punchDamage);

        yield return new WaitForSeconds(recoverTime);
        punching = false;
    }

    void OnLegBroken()
    {

        animator.ResetTrigger("Punch"); // for a punch that is cut off it forgets

        StopAllCoroutines();   // cancels a punch in progress
        punching = false;
        StartCoroutine(Kneel());
    }

    IEnumerator Kneel()
    {
        kneeling = true;

        animator.SetBool("Kneeling", true);

        CameraShake.Shake(0.4f, 0.1f);
        
        agent.isStopped = true;

        Vector3 drop = Vector3.down * kneelDrop;
        body.localPosition += drop;
        eye.transform.localPosition += drop;
        eye.GetComponent<Collider>().enabled = true;

        // wait until the eye is destroyed or time runs out
        for (float t = 0; t < kneelTime && !eye.IsDead; t += Time.deltaTime)
            yield return null;

        eye.GetComponent<Collider>().enabled = false;

        // losing the eye takes away one round's worth of boss health
        if (eye.IsDead)
            bossHealth.TakeDamage(Mathf.CeilToInt((float)bossHealth.maxHealth / roundsToKill));

        if (bossHealth.IsDead) yield break;   // stay down

        // stand back up and reset the weak points
        body.localPosition -= drop;
        eye.transform.localPosition -= drop;
        leg.Revive();
        eye.Revive();
        kneeling = false;

        animator.SetBool("Kneeling", false);
    }

    void Die()
    {
        agent.enabled = false;
        animator.SetBool("Kneeling", false); // else it kneels again
        animator.SetTrigger("Die");
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
    }

    // distance to the player, ignoring height
    float FlatDistance()
    {
        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }
}