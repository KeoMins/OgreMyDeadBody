using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// LEVEL SCRIPT (boss room). Lives on the BrazierIgnition object.
// While the player is holding the torch and looking at the brazier: "Press E to throw the torch".
// The torch flies in an arc into the brazier, the brazier catches fire, then the coal trail is lit (CoalTrailFire).
//
// Inspector:
//   Throw Target      the empty object at the top of the brazier where the torch should land (BrazierThrowTarget)
//   Fire Prefab       the flame spawned in the brazier
//   Brazier Light     the (switched off) light on the brazier, faded in when it ignites
//   Trail Fire        the CoalTrailFire that spreads the fire (optional)
public class BrazierThrow : MonoBehaviour
{
    public Transform throwTarget;
    public GameObject firePrefab;
    public Light brazierLight;
    public CoalTrailFire trailFire;
    public UnityEvent onBrazierLit;

    [Header("Interaction")]
    public float interactRange = 4f;

    [Header("Throw")]
    public float flightSeconds = 0.7f;
    public float arcHeight = 1.2f;
    public float spinDegreesPerSecond = 540f;

    [Header("Fire")]
    public float brazierFireScale = 1f;
    public float lightFadeSeconds = 1.5f;
    [Tooltip("The brazier's light is multiplied by this, so the area right around the brazier isn't blown out.")]
    [Range(0f, 1f)] public float brazierLightScale = 0.2f;
    public float secondsBeforeSpread = 1f;     // pause between the brazier catching and the trail starting to burn

    bool busy;
    Transform player;

    void Update()
    {
        if (busy || GameManager.InputBlocked || throwTarget == null) return;
        if (TorchPickup.Held == null) return;    // nothing to throw

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            player = p.transform;
        }
        Camera cam = Camera.main;
        if (cam == null) return;

        bool close = Vector3.Distance(player.position, throwTarget.position) <= interactRange;
        if (!close || !InteractPrompt.IsLookingAt(cam.transform, throwTarget.position))
        {
            InteractPrompt.Hide(this);
            return;
        }

        InteractPrompt.Show(this, "Press E to throw the torch into the brazier");

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame) StartCoroutine(Throw());
    }

    static AudioSource crackle;   // the brazier's fire loop

    // called by BridgeCollapseCutscene when the player crosses the bridge: the fire is left behind
    public static void StopCrackle()
    {
        if (crackle == null) return;
        AudioManager.StopLoop(crackle, 1f);
        crackle = null;
    }

    IEnumerator Throw()
    {
        busy = true;
        InteractPrompt.Hide(this);
        AudioManager.Play("TorchThrow", 0.35f);

        GameObject torch = TorchPickup.Held;
        TorchPickup.Held = null;
        if (GameManager.Instance != null) GameManager.Instance.hasTorch = false;

        torch.transform.SetParent(null, true);
        Vector3 start = torch.transform.position;
        Vector3 end = throwTarget.position;
        for (float t = 0f; t < flightSeconds; t += Time.deltaTime)
        {
            float k = t / flightSeconds;
            Vector3 pos = Vector3.Lerp(start, end, k) + Vector3.up * (arcHeight * 4f * k * (1f - k));   // a simple arc
            torch.transform.position = pos;
            torch.transform.Rotate(Vector3.right, spinDegreesPerSecond * Time.deltaTime, Space.Self);
            yield return null;
        }
        Destroy(torch);

        // the brazier catches
        AudioManager.PlayAt("FireWhoosh", throwTarget.position);
        FireEffects.Spawn(firePrefab, throwTarget, brazierFireScale);
        // heard only near the brazier; stopped for good once the player crosses the bridge (StopCrackle)
        crackle = AudioManager.Loop("FireCrackle", throwTarget, 0.3f);
        if (crackle != null) { crackle.minDistance = 1.5f; crackle.maxDistance = 12f; }
        if (brazierLight != null) StartCoroutine(FireEffects.FadeIn(brazierLight, lightFadeSeconds, brazierLightScale));
        onBrazierLit?.Invoke();

        yield return new WaitForSeconds(secondsBeforeSpread);
        if (trailFire != null) trailFire.Ignite();
    }
}
