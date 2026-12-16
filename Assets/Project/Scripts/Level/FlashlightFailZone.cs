using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// LEVEL SCRIPT (boss room). Put on a trigger box inside the tunnel.
// When the player walks in: the flashlight flickers, dies, and the player drops it.
// Afterwards only a faint glow around the player remains, until they find the torch.
//
// Hook-up: nothing required. Optional: On Flashlight Died -> your own scripts (e.g. a hint, a sound).
// The dropped flashlight is the held model (the "HeldFlashlight" object under the flashlight Spot Light),
// turned into a physics object that falls to the floor.
[RequireComponent(typeof(Collider))]
public class FlashlightFailZone : MonoBehaviour
{
    public UnityEvent onFlashlightDied;

    [Header("Flicker")]
    public float flickerSeconds = 3f;
    public float shortestBlink = 0.05f;
    public float longestBlink = 0.3f;
    public float pauseAfterDeath = 0.5f;     // darkness before the player drops it

    [Header("Drop (relative to the camera: x right, y up, z forward)")]
    public Vector3 dropVelocity = new Vector3(0.4f, 0.5f, 1f);

    [Header("Faint glow left after it dies")]
    public bool leaveFaintGlow = true;
    public Color glowColor = new Color(1f, 0.85f, 0.65f);
    public float glowIntensity = 1.2f;
    public float glowRange = 3.5f;

    bool triggered;

    // The Player survives scene reloads, so after a death the flashlight has to be handed back, or the reset room
    // would start with a dead flashlight. These remember what was taken.
    static PlayerFlashlight takenFrom;
    static GameObject hiddenHeldModel;
    static GameObject glowObject;

    void Start()
    {
        RestoreFlashlight();   // only does something when the scene was reloaded after the flashlight died
    }

    static void RestoreFlashlight()
    {
        if (takenFrom == null) return;
        takenFrom.hasFlashlight = true;
        takenFrom.flashlight.enabled = true;
        if (GameManager.Instance != null) GameManager.Instance.hasFlashlight = true;
        if (hiddenHeldModel != null) hiddenHeldModel.SetActive(true);
        if (glowObject != null) Destroy(glowObject);
        takenFrom = null;
        hiddenHeldModel = null;
        glowObject = null;
    }

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (triggered || !other.CompareTag("Player")) return;
        PlayerFlashlight fl = other.GetComponentInParent<PlayerFlashlight>();
        if (fl == null || !fl.hasFlashlight || fl.flashlight == null) return;
        triggered = true;
        StartCoroutine(Run(fl));
    }

    IEnumerator Run(PlayerFlashlight fl)
    {
        takenFrom = fl;
        fl.hasFlashlight = false;    // right-click no longer toggles it back on
        if (GameManager.Instance != null) GameManager.Instance.hasFlashlight = false;

        Light beam = fl.flashlight;
        float elapsed = 0f;
        while (elapsed < flickerSeconds)
        {
            float progress = elapsed / flickerSeconds;
            beam.enabled = Random.value > Mathf.Lerp(0.1f, 0.85f, progress);   // more and more off as it dies
            if(!beam.enabled) AudioManager.Play("FlashlightFlicker", 0.5f);
            float wait = Random.Range(shortestBlink, longestBlink);
            yield return new WaitForSeconds(wait);
            elapsed += wait;
        }
        beam.enabled = false;
        AudioManager.Play("FlashlightDie");

        yield return new WaitForSeconds(pauseAfterDeath);
        Drop(fl);
        if (leaveFaintGlow) AddGlow();
        onFlashlightDied?.Invoke();

        yield return new WaitForSeconds(0.35f); // time to hit the floor
        AudioManager.Play("FlashlightDrop", 0.7f);
    }

    void Drop(PlayerFlashlight fl)
    {
        Transform held = fl.flashlight.transform.Find("HeldFlashlight");
        if (held == null) return;   // no model in hand (e.g. a plain test player): nothing to drop

        // the player keeps the real model (hidden, so a reload can give it back); a copy is what falls to the floor
        GameObject dropped = Instantiate(held.gameObject, held.position, held.rotation);
        dropped.name = "DroppedFlashlight";
        dropped.transform.localScale = held.lossyScale;
        hiddenHeldModel = held.gameObject;
        held.gameObject.SetActive(false);
        foreach (Renderer r in dropped.GetComponentsInChildren<Renderer>(true)) r.enabled = true;

        var col = dropped.AddComponent<BoxCollider>();
        if (HeldItem.TryGetBounds(dropped.transform, out Bounds b))
        {
            Vector3 s = dropped.transform.lossyScale;
            col.center = dropped.transform.InverseTransformPoint(b.center);
            col.size = new Vector3(b.size.x / Mathf.Max(s.x, 0.0001f), b.size.y / Mathf.Max(s.y, 0.0001f), b.size.z / Mathf.Max(s.z, 0.0001f));
        }
        foreach (Collider pc in fl.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(col, pc);   // never shove the player

        var rb = dropped.AddComponent<Rigidbody>();
        rb.mass = 0.3f;
        Transform cam = Camera.main != null ? Camera.main.transform : fl.transform;
        Vector3 v = cam.right * dropVelocity.x + Vector3.up * dropVelocity.y + cam.forward * dropVelocity.z;
        rb.AddForce(v, ForceMode.VelocityChange);
        rb.AddTorque(Random.insideUnitSphere * 2f, ForceMode.VelocityChange);
    }

    void AddGlow()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        var go = new GameObject("FaintGlow");
        go.transform.SetParent(cam.transform, false);
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = glowColor;
        l.intensity = glowIntensity;
        l.range = glowRange;
        l.shadows = LightShadows.None;
        glowObject = go;
    }
}
