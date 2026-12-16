using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerSword : MonoBehaviour
{
    [Header("References")]
    public Transform cameraTransform;   // Main Camera
    public Transform sword;             // SwordPivot

    [Header("Combat")]
    public bool hasSword = false;       // starts without it, picked up in the first cave
    public int damage = 25;
    public float range = 1.5f;          // how far in front of the camera the hit is checked
    public float hitRadius = 0.8f;      // how wide the hit area is
    public float swingTime = 0.3f;      // seconds for one full swing
    public float cooldown = 0.5f;       // seconds between swings

    [Header("Upgrade (puzzle reward)")]
    public int upgradedDamage = 40;
    [ColorUsage(false, true)]
    public Color upgradedGlow = new Color(0.5f, 0.8f, 1f) * 2.5f;   // brighter blue glow so the upgrade is visible
    public int SwordLevel { get; private set; } = 1;

    Health myHealth;
    bool swinging;
    float lastSwingTime = -99f;
    Quaternion restRotation;

    void Start()
    {
        myHealth = GetComponent<Health>();
        restRotation = sword.localRotation;
        sword.gameObject.SetActive(hasSword);   // hide the sword until it's picked up
    }

    void Update()
    {
        if (!hasSword || GameManager.InputBlocked) return;

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.leftButton.wasPressedThisFrame && !swinging && Time.time - lastSwingTime >= cooldown)
        {
            StartCoroutine(Swing());
        }
    }

    // called by SwordPickup
    public void EquipSword()
    {
        hasSword = true;
        sword.gameObject.SetActive(true);
    }

    // called when the player leaves the solved puzzle room (PuzzleExit)
    // right-click the Player Sword component in Play mode -> "Upgrade Sword (test)" to try it
    [ContextMenu("Upgrade Sword (test)")]
    public void UpgradeSword()
    {
        if (SwordLevel >= 2) return;   // only upgrades once
        SwordLevel = 2;
        damage = upgradedDamage;
        HeldItem.AddGlow(sword, upgradedGlow);   // re-tint the sword in your hand

        if (GameManager.Instance != null) GameManager.Instance.swordLevel = SwordLevel;
        Debug.Log("Sword upgraded: damage is now " + damage);
    }

    IEnumerator Swing()
    {
        swinging = true;
        lastSwingTime = Time.time;
        AudioManager.Play("SwordSwing", 0.7f);

        Quaternion swungRotation = restRotation * Quaternion.Euler(70f, 0f, 0f);   // chop forward and down
        float half = swingTime / 2f;

        // swing down
        for (float t = 0; t < half; t += Time.deltaTime)
        {
            sword.localRotation = Quaternion.Slerp(restRotation, swungRotation, t / half);
            yield return null;
        }

        DealDamage();   // the hit lands at the bottom of the swing

        // bring it back up
        for (float t = 0; t < half; t += Time.deltaTime)
        {
            sword.localRotation = Quaternion.Slerp(swungRotation, restRotation, t / half);
            yield return null;
        }

        sword.localRotation = restRotation;
        swinging = false;
    }

    void DealDamage()
    {
        Vector3 hitPoint = cameraTransform.position + cameraTransform.forward * range;
        Collider[] hits = Physics.OverlapSphere(hitPoint, hitRadius);

        // an enemy can have more than one collider, so only hit each Health once per swing
        HashSet<Health> alreadyHit = new HashSet<Health>();
        bool hitKneelingOgre = false;
        string hitSound = null;   // which impact sound to play, set by whatever we actually hit

        foreach (Collider hit in hits)
        {
            // a kneeling ogre can be hit anywhere (body, leg or eye): that always counts as one hit on its eye
            OgreAI ogre = hit.GetComponentInParent<OgreAI>();
            if (ogre != null && ogre.IsKneeling)
            {
                if (hitKneelingOgre) continue;
                hitKneelingOgre = true;
                hitSound = "SwordHitOgre";
                ogre.eye.TakeDamage(damage);
                Debug.Log("Hit " + ogre.name + " for " + damage + " while kneeling");
                continue;
            }

            Health target = hit.GetComponentInParent<Health>();
            if (target == null || target == myHealth || alreadyHit.Contains(target)) continue;

            alreadyHit.Add(target);
            // 'ogre' was looked up above - non-null means this collider belongs to the ogre
            hitSound = ogre != null ? "SwordHitOgre" : "SwordHit";
            target.TakeDamage(damage);
            Debug.Log("Hit " + target.name + " for " + damage + ". Health left: " + target.CurrentHealth);
        }
        // one sound per swing, however many colliders the swing caught
        if (hitSound != null) AudioManager.PlayAt(hitSound, hitPoint);
    }

    // draws the hit area in the Scene view when Player is selected
    void OnDrawGizmosSelected()
    {
        if (cameraTransform == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(cameraTransform.position + cameraTransform.forward * range, hitRadius);
    }
}