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

    IEnumerator Swing()
    {
        swinging = true;
        lastSwingTime = Time.time;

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

        foreach (Collider hit in hits)
        {
            Health target = hit.GetComponentInParent<Health>();
            if (target == null || target == myHealth || alreadyHit.Contains(target)) continue;

            alreadyHit.Add(target);
            target.TakeDamage(damage);
            Debug.Log("Hit " + target.name + " for " + damage + ". Health left: " + target.CurrentHealth);
        }
    }

    // draws the hit area in the Scene view when Player is selected
    void OnDrawGizmosSelected()
    {
        if (cameraTransform == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(cameraTransform.position + cameraTransform.forward * range, hitRadius);
    }
}