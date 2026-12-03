using System.Collections;
using UnityEngine;

// LEVEL HELPER (boss room). Small shared helpers for the torch / brazier / coal trail fire scripts.
public static class FireEffects
{
    // Puts a copy of the fire prefab under "parent". The prefab's own light is switched off because the room
    // has its own fire lights (a light on every coal would be far too many).
    public static GameObject Spawn(GameObject firePrefab, Transform parent, float scale)
    {
        if (firePrefab == null || parent == null) return null;
        GameObject fire = Object.Instantiate(firePrefab, parent.position, Quaternion.identity, parent);
        fire.transform.localScale = Vector3.one * scale;
        foreach (Light l in fire.GetComponentsInChildren<Light>()) l.enabled = false;
        return fire;
    }

    // Sets a flame's light to a chosen brightness. The pack's LPD_Flicker script remembers the light's ORIGINAL brightness and
    // keeps resetting it every frame, so it is swapped for the project's FlickerLight (which flickers around whatever is set).
    public static void SetFlameLight(GameObject fire, float intensity, float range)
    {
        foreach (Light l in fire.GetComponentsInChildren<Light>(true))
        {
            foreach (MonoBehaviour mb in l.GetComponents<MonoBehaviour>())
                if (mb != null && mb.GetType().Name == "LPD_Flicker") Object.Destroy(mb);
            if (l.GetComponent<FlickerLight>() == null) l.gameObject.AddComponent<FlickerLight>();
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            l.enabled = true;
        }
    }

    // Switches a light on and fades it from dark up to the intensity it was set to in the scene, times "scale".
    public static IEnumerator FadeIn(Light light, float seconds, float scale = 1f)
    {
        if (light == null) yield break;
        float target = light.intensity * scale;
        light.intensity = 0f;
        light.enabled = true;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            if (light == null) yield break;
            light.intensity = Mathf.Lerp(0f, target, t / seconds);
            yield return null;
        }
        if (light != null) light.intensity = target;
    }
}
