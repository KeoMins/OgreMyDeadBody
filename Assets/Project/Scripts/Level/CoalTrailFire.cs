using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// LEVEL SCRIPT (boss room). Lives on the BrazierIgnition object. Call Ignite() (BrazierThrow does) to spread the fire:
// both coal trails burn at the same time, one coal after another, outward from the brazier. The oil channel glows
// as the flames pass, and when the fire reaches the end the big fire bowl above the exit lights up the room.
//
// Inspector:
//   Coal Trail      the CoalTrail object (children Right and Left, each with Coal_00, Coal_01 ...)
//   Oil Channel     the OilChannel object (children Right and Left, each with Channel_00 ...)
//   Fire Bowl       the FireBowl object at the end of the trails
//   Fire Prefab     the flame spawned on each coal
public class CoalTrailFire : MonoBehaviour
{
    public Transform coalTrail;
    public Transform oilChannel;
    public Transform fireBowl;
    public GameObject firePrefab;

    public UnityEvent onFireReachedBowl;

    [Header("Speed")]
    public float secondsPerCoal = 0.35f;    // time between one coal catching and the next

    [Header("Look")]
    public float coalFireScale = 0.45f;
    public float bowlFireScale = 1.2f;
    public Color channelGlow = new Color(1f, 0.45f, 0.1f);
    public float channelGlowStrength = 2.5f;
    public float lightFadeSeconds = 1.2f;
    [Header("Keep the area around the brazier from being blown out")]
    [Tooltip("Lights on coals right next to the brazier are multiplied by this...")]
    [Range(0f, 1f)] public float nearLightScale = 0.1f;
    [Tooltip("...rising smoothly to full strength at this distance (meters) from the brazier.")]
    public float fullLightDistance = 20f;
    public float bowlLightFadeSeconds = 3f;  // the room brightens slowly

    [Header("Room brightness")]
    [Tooltip("Ambient light the room settles at once the whole trail is burning. It rises as the fire spreads. Needs the scene's ambient mode to be Flat colour (the Build Boss Room command sets that).")]
    public Color litAmbient = new Color(0.34f, 0.23f, 0.14f);
    [Tooltip("Fraction of the ambient light reached by the time the last coal catches (the rest arrives when the fire bowl lights).")]
    [Range(0f, 1f)] public float ambientBeforeBowl = 0.6f;
    public float ambientSpeed = 1.5f;

    bool started;
    Vector3 brazierPoint;
    Color startAmbient;
    Color targetAmbient;
    float nextEnvironmentUpdate;

    void Update()
    {
        if (!started) return;
        // ease the room's ambient light toward where it should be
        RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, targetAmbient, ambientSpeed * Time.deltaTime);
        if (Time.time >= nextEnvironmentUpdate)
        {
            DynamicGI.UpdateEnvironment();
            nextEnvironmentUpdate = Time.time + 0.1f;
        }
    }

    public void Ignite()
    {
        if (started) return;
        started = true;
        Transform first = coalTrail != null ? coalTrail.Find("Right") : null;   // the first coal sits on the brazier
        brazierPoint = (first != null && first.childCount > 0) ? first.GetChild(0).position : transform.position;
        startAmbient = targetAmbient = RenderSettings.ambientLight;
        StartCoroutine(Spread());
    }

    IEnumerator Spread()
    {
        string[] sides = { "Right", "Left" };
        int count = 0;
        foreach (string side in sides)
        {
            Transform trail = coalTrail != null ? coalTrail.Find(side) : null;
            if (trail != null) count = Mathf.Max(count, trail.childCount);
        }

        for (int i = 0; i < count; i++)
        {
            foreach (string side in sides)
            {
                Transform trail = coalTrail != null ? coalTrail.Find(side) : null;
                Transform channel = oilChannel != null ? oilChannel.Find(side) : null;
                if (trail != null && i < trail.childCount) LightCoal(trail.GetChild(i));
                // the channel piece that leads INTO this coal glows too (piece i-1 joins coal i-1 to coal i)
                if (channel != null && i >= 1 && i - 1 < channel.childCount) GlowChannel(channel.GetChild(i - 1));
            }
            targetAmbient = Color.Lerp(startAmbient, litAmbient, ambientBeforeBowl * (i + 1) / Mathf.Max(count, 1));
            yield return new WaitForSeconds(secondsPerCoal);
        }
        targetAmbient = litAmbient;   // the fire bowl lights: the room reaches full brightness

        // the end of both trails: the fire bowl
        if (fireBowl != null)
        {
            FireEffects.Spawn(firePrefab, fireBowl, bowlFireScale);
            AudioManager.Play("FireBowlWhoomp", 0.35f);
            Transform bowlLightObject = fireBowl.Find("FireLight");   // the switched-off light made with the room (not the flame prefab's own)
            Light bowlLight = bowlLightObject != null ? bowlLightObject.GetComponent<Light>() : null;
            if (bowlLight != null) StartCoroutine(FireEffects.FadeIn(bowlLight, bowlLightFadeSeconds));
        }
        onFireReachedBowl?.Invoke();
    }

    void LightCoal(Transform coal)
    {
        Transform point = coal.Find("FirePoint");
        Transform parent = point != null ? point : coal;
        FireEffects.Spawn(firePrefab, parent, coalFireScale);
        // one small catch per coal, so the sound travels outward with the flames
        AudioManager.PlayAt("FireCatch", parent.position, 0.35f);
        // only some coals have a light (see FireLight under FirePoint)
        Transform lightObject = parent.Find("FireLight");
        Light light = lightObject != null ? lightObject.GetComponent<Light>() : null;
        if (light != null)
        {
            float k = Mathf.SmoothStep(0f, 1f, Vector3.Distance(coal.position, brazierPoint) / Mathf.Max(fullLightDistance, 0.01f));
            StartCoroutine(FireEffects.FadeIn(light, lightFadeSeconds, Mathf.Lerp(nearLightScale, 1f, k)));
        }
    }

    void GlowChannel(Transform piece)
    {
        Renderer r = piece.GetComponent<Renderer>();
        if (r == null) return;
        Material m = r.material;    // a copy, so the shared oil material is not changed
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", channelGlow * channelGlowStrength);
    }
}
