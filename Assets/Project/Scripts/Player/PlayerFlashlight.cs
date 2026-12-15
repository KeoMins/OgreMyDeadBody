using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerFlashlight : MonoBehaviour
{
    public Light flashlight;            // the Spot Light under Main Camera
    public bool hasFlashlight = false;  // found in the first cave

    [Header("Auto dim when close to something")]
    [Tooltip("Lowers the beam as the player gets close to a surface so enemies/walls aren't blown out.")]
    public bool autoDim = true;
    [Tooltip("At or beyond this distance the flashlight is at full strength.")]
    public float fullPowerDistance = 8f;
    [Tooltip("Never dims below this fraction of full strength. Keep it tiny: a high value makes very close surfaces too bright.")]
    [Range(0.0005f, 1f)] public float minPower = 0.002f;
    [Tooltip("Width of the check for what's in front of the beam, so a skeleton just off-center still counts as close.")]
    public float probeRadius = 0.5f;
    public float dimSpeed = 12f;        // how quickly the brightness follows
    public LayerMask dimMask = ~0;      // what counts as a surface

    [Header("Keep the lit circle wide up close")]
    [Tooltip("When close to a surface, the beam widens so the lit circle is at least this big (meters, radius). Roughly half a skeleton's height or more.")]
    public float minLitRadius = 1.6f;
    [Tooltip("The beam never gets wider than this angle.")]
    [Range(30f, 170f)] public float maxSpotAngle = 140f;

    float fullIntensity;
    float baseSpotAngle;
    float baseInnerRatio;
    static readonly RaycastHit[] dimHits = new RaycastHit[16];

    void Start()
    {
        flashlight.enabled = hasFlashlight;
        fullIntensity = flashlight.intensity;   // whatever is set in the prefab / scene is "full power"
        baseSpotAngle = flashlight.spotAngle;
        baseInnerRatio = flashlight.spotAngle > 0f ? flashlight.innerSpotAngle / flashlight.spotAngle : 0.5f;
    }

    void LateUpdate()
    {
        if (!autoDim || flashlight == null || !flashlight.enabled) return;

        // light falls off with distance squared, so a surface right in front of the beam gets
        // blasted. Scale the intensity with distance squared to keep its brightness steady.
        float power = 1f;
        Transform f = flashlight.transform;
        int count = Physics.SphereCastNonAlloc(f.position, probeRadius, f.forward, dimHits, fullPowerDistance, dimMask, QueryTriggerInteraction.Ignore);
        float nearest = fullPowerDistance;
        for (int i = 0; i < count; i++)
        {
            if (dimHits[i].transform.IsChildOf(transform)) continue;   // ignore the player's own colliders
            nearest = Mathf.Min(nearest, dimHits[i].distance + probeRadius);   // sphere center travel + radius = distance to the surface
        }
        float t = nearest / fullPowerDistance;
        power = Mathf.Clamp(t * t, minPower, 1f);
        float blend = dimSpeed * Time.deltaTime;
        flashlight.intensity = Mathf.Lerp(flashlight.intensity, fullIntensity * power, blend);

        // a spot light's circle shrinks as you get closer (radius = distance * tan(angle / 2)),
        // so widen the cone just enough to keep the circle at least minLitRadius wide
        float wideEnough = 2f * Mathf.Rad2Deg * Mathf.Atan(minLitRadius / Mathf.Max(nearest, 0.1f));
        float targetAngle = Mathf.Clamp(Mathf.Max(baseSpotAngle, wideEnough), baseSpotAngle, Mathf.Max(baseSpotAngle, maxSpotAngle));
        flashlight.spotAngle = Mathf.Lerp(flashlight.spotAngle, targetAngle, blend);
        flashlight.innerSpotAngle = flashlight.spotAngle * baseInnerRatio;
    }

    void Update()
    {
        if (!hasFlashlight || GameManager.InputBlocked) return;

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.rightButton.wasPressedThisFrame)
        {
            flashlight.enabled = !flashlight.enabled;   // right-click toggles on/off
            AudioManager.Play("FlashlightClick");
        }
    }

    // called by FlashlightPickup
    public void EquipFlashlight()
    {
        hasFlashlight = true;
        flashlight.enabled = true;
    }
}