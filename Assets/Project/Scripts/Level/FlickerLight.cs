using UnityEngine;

// LEVEL SCRIPT (Keo). Makes a Light gently flicker like a fire. Put it on the same object as the Light.
[RequireComponent(typeof(Light))]
public class FlickerLight : MonoBehaviour
{
    [Tooltip("How much the brightness varies, as a fraction of the base intensity (0.15 = +/-15%).")]
    public float amount = 0.15f;
    public float speed = 3f;

    Light fire;
    float baseIntensity;
    float seed;

    void Start()
    {
        fire = GetComponent<Light>();
        baseIntensity = fire.intensity;
        seed = Random.value * 100f;
    }

    void Update()
    {
        float n = Mathf.PerlinNoise(seed, Time.time * speed) * 2f - 1f;   // -1..1
        fire.intensity = baseIntensity * (1f + n * amount);
    }
}
