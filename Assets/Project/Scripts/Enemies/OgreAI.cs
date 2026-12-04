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
    public int punchDamage = 20;
    public float windUpTime = 0.6f;  // time from the start of the punch animation until the hit lands (match it to the fist)
    public float recoverTime = 1.5f; // pause after a punch

    [Header("Weak points")]
    public Health leg;
    public Health eye;
    public float getUpPause = 0.5f;  // pause after standing up before it acts again
    public float kneelTime = 3f;     // how long the eye can be hit per kneel
    public float kneelDrop = 1.2f;   // how far it sinks when kneeling
    // Breaking the leg (its health is the number of hits x sword damage) only makes the ogre kneel; it never hurts the ogre.
    // Only the eye does: the boss's health is the eye's health, and the eye keeps its damage between kneels.

    public float deathSettleSeconds = 5f;   // how long after death the body is kept on the floor
    public float deathHipsHeight = 0.6f;    // how high the hips are above the floor when it lies down (raise it if it sinks in, lower it if it floats)

    [Header("Stomp")]
    public float stompInterval = 0.8f;   // seconds between footstep shakes
    float nextStomp;
    AudioSource stepLoop;       // the footstep sound, running only while it walks
    float nextHurtSound;    // the hurt sound is 3 s long, so don't restart it on every hit

    NavMeshAgent agent;
    Transform player;
    Health playerHealth;
    Health bossHealth;
    bool punching;
    bool kneeling;

    Animator animator;
    Renderer eyeRenderer;
    MobHitFlash hitFlash;
    bool settling;
    float settleUntil;
    Transform hips;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = moveSpeed;
        agent.stoppingDistance = punchRange - 0.5f;   // stop a bit inside punching range

        bossHealth = GetComponent<Health>();
        // the boss bar follows this Health: it is the eye's health, drained as the eye takes damage
        bossHealth.maxHealth = eye.maxHealth;
        bossHealth.Heal(bossHealth.maxHealth);
        animator = GetComponentInChildren<Animator>(); // model child
        eye.GetComponent<Collider>().enabled = false;   // eye is protected while standing

        // the weak points are just hitboxes on the model: hide their placeholder shapes
        Renderer legRenderer = leg.GetComponent<Renderer>();
        if (legRenderer != null) legRenderer.enabled = false;
        eyeRenderer = eye.GetComponent<Renderer>();
        if (eyeRenderer != null) eyeRenderer.enabled = false;
        // faint red glow whenever the ogre takes damage: the boss's own Health, the weak points and the body
        hitFlash = gameObject.AddComponent<MobHitFlash>();
        hitFlash.tintStrength = 0.35f;
        hitFlash.glowIntensity = 3f;
        hitFlash.glowRange = 7f;
        hitFlash.glowHeight = 3f;
        WatchForDamage(leg);
        WatchForDamage(eye);
        if (body != null) WatchForDamage(body.GetComponent<Health>());

        leg.OnDeath.AddListener(OnLegBroken);
        eye.OnDeath.AddListener(OnEyeDestroyed);
        bossHealth.OnDeath.AddListener(Die);
    }

    // flashes the ogre when this Health goes down (not when it is revived).
    // Damage to the eye also drains the boss bar; the leg only flashes.
    void WatchForDamage(Health h)
    {
        if (h == null) return;
        int last = h.CurrentHealth;
        h.OnHealthChanged.AddListener((current, max) =>
        {
            if (current < last)
            {
                hitFlash.Flash();
                if (Time.time >= nextHurtSound && !bossHealth.IsDead)
                {
                    AudioManager.PlayAt("OgreTakingDamage", transform.position);
                    nextHurtSound = Time.time + 1.5f;
                }
                if (h == eye && !bossHealth.IsDead) bossHealth.TakeDamage(last - current);
            }
            last = current;
        });
    }

    // called from a UnityEvent, for example when the bridge cutscene ends
    public void StartFight()
    {
        if (!active) AudioManager.PlayAt("OgreIntroRoar", transform.position);
        active = true;
    }

    void Update()
    {

        // switch between idle and walk animation
        animator.SetFloat("Speed", agent.velocity.magnitude);
        UpdateFootsteps(!bossHealth.IsDead && !kneeling && !punching && agent.isActiveAndEnabled && agent.isOnNavMesh
                        && agent.velocity.magnitude > 0.5f);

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
        AudioManager.PlayAt("OgreAttack", transform.position);

        // keep turning toward the player during the wind-up
        for (float t = 0; t < windUpTime; t += Time.deltaTime)
        {
            FacePlayer();
            yield return null;
        }


        CameraShake.Shake(0.3f, 0.12f);

        // only hits if the player is still close and in front
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        if (FlatDistance() <= punchRange + 0.5f && Vector3.Angle(transform.forward, toPlayer) < 45f)
            playerHealth.TakeDamage(punchDamage);

        // keep the eyes on the player during the pause after the punch too
        for (float t = 0; t < recoverTime; t += Time.deltaTime)
        {
            FacePlayer();
            yield return null;
        }
        punching = false;
    }

    // the footstep sound loops while the ogre walks and fades out when it stops
    void UpdateFootsteps(bool walking)
    {
        if (walking && stepLoop == null) stepLoop = AudioManager.Loop("OgreFootsteps", transform);
        else if (!walking && stepLoop != null) { AudioManager.StopLoop(stepLoop, 0.3f); stepLoop = null; }
    }

    void OnDestroy()
    {
        if (stepLoop != null) AudioManager.StopLoop(stepLoop, 0.1f);
    }

    void FacePlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
    }

    // the leg is broken: kneel
    void OnLegBroken()
    {
        if (kneeling || bossHealth.IsDead) return;

        animator.ResetTrigger("Punch"); // for a punch that is cut off it forgets
        StopAllCoroutines();            // cancels a punch in progress
        punching = false;
        StartCoroutine(Kneel());
    }

    void OnEyeDestroyed()
    {
        // the eye is the ogre's life: when it is gone the ogre is dead, whatever the bar says
        if (!bossHealth.IsDead) bossHealth.TakeDamage(bossHealth.CurrentHealth);
    }

    IEnumerator Kneel()
    {
        kneeling = true;

        animator.SetBool("Kneeling", true);

        CameraShake.Shake(0.4f, 0.1f);

        // an agent that is not on the NavMesh throws here, which used to leave the ogre kneeling forever
        if (agent.isActiveAndEnabled && agent.isOnNavMesh) agent.isStopped = true;

        Vector3 drop = Vector3.down * kneelDrop;
        body.localPosition += drop;
        eye.transform.localPosition += drop;
        eye.GetComponent<Collider>().enabled = true;

        // the eye stays open until it is destroyed or time runs out
        for (float t = 0; t < kneelTime && !eye.IsDead; t += Time.deltaTime)
            yield return null;

        eye.GetComponent<Collider>().enabled = false;
        if (eyeRenderer != null) eyeRenderer.enabled = false;

        if (bossHealth.IsDead) yield break;   // stay down

        // stand back up; the leg heals so it can be broken again (the eye keeps its damage)
        body.localPosition -= drop;
        eye.transform.localPosition -= drop;
        leg.Revive();

        animator.SetBool("Kneeling", false);

        // a short pause while it gets up before it can chase or punch again
        yield return new WaitForSeconds(getUpPause);
        kneeling = false;
    }

    void Die()
    {
        AudioManager.PlayAt("OgreDying", transform.position);
        if (eyeRenderer != null) eyeRenderer.enabled = false;
        agent.enabled = false;
        animator.SetBool("Kneeling", false); // else it kneels again
        animator.SetTrigger("Die");
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        hips = FindHips();
        if (hips == null) Debug.LogWarning("OgreAI: no hips bone found, so the body can't be put on the floor.");
        else Debug.Log("OgreAI: death settle. hips height above floor now = " + (hips.position.y - transform.position.y) + ", target = " + deathHipsHeight);
        settleUntil = Time.time + deathSettleSeconds;
        settling = true;
    }

    // The death animation can leave the model hanging in the air. For a few seconds after death, every frame (after the
    // animation has been applied, before drawing) the model is moved so its hips sit deathHipsHeight above the floor,
    // which is where this object stands. Then the animator is switched off so the pose stays put.
    void LateUpdate()
    {
        if (!settling) return;

        if (Time.time >= settleUntil)
        {
            settling = false;
            animator.enabled = false;
            return;
        }

        if (hips == null) { settling = false; return; }
        float target = transform.position.y + deathHipsHeight;
        animator.transform.position += Vector3.down * (hips.position.y - target);
    }

    Transform FindHips()
    {
        Transform h = animator.GetBoneTransform(HumanBodyBones.Hips);   // null unless the model is a humanoid rig
        if (h != null) return h;
        foreach (Transform t in animator.GetComponentsInChildren<Transform>())
            if (t.name.ToLowerInvariant().Contains("hips")) return t;
        return null;
    }

    // distance to the player, ignoring height
    float FlatDistance()
    {
        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        return offset.magnitude;
    }
}