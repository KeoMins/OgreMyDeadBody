using UnityEngine;

// Goes on a mob. When its Health goes down, the mob flashes a faint red for a moment:
// its color is tinted red and a small red light glows around it.
[RequireComponent(typeof(Health))]
public class MobHitFlash : MonoBehaviour
{
    public Color flashColor = new Color(1f, 0.2f, 0.2f);
    [Range(0f, 1f)] public float tintStrength = 0.6f;
    public float flashSeconds = 0.35f;
    public float glowIntensity = 2f;
    public float glowRange = 3f;
    public float glowHeight = 1.2f;   // local height of the glow light, so big enemies can raise it

    Health health;
    Renderer[] renderers;
    Color[] baseColors;
    MaterialPropertyBlock block;
    Light glow;
    int lastHealth;
    float timer;

    void Start()
    {
        health = GetComponent<Health>();
        lastHealth = health.CurrentHealth;
        health.OnHealthChanged.AddListener(OnHealthChanged);

        block = new MaterialPropertyBlock();
        renderers = GetComponentsInChildren<Renderer>();
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            Material m = renderers[i].sharedMaterial;
            baseColors[i] = m != null && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
        }

        var glowObject = new GameObject("HitGlow");
        glowObject.transform.SetParent(transform, false);
        glowObject.transform.localPosition = new Vector3(0f, glowHeight, 0f);
        glow = glowObject.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = flashColor;
        glow.range = glowRange;
        glow.shadows = LightShadows.None;
        glow.enabled = false;
    }

    // starts a flash without a change in this object's own Health (the ogre calls this when a weak point is hit)
    public void Flash()
    {
        timer = flashSeconds;
    }

    void OnHealthChanged(int current, int max)
    {
        if (current < lastHealth) timer = flashSeconds;
        lastHealth = current;
    }

    void Update()
    {
        if (timer <= 0f) return;

        timer -= Time.deltaTime;
        float t = Mathf.Clamp01(timer / flashSeconds);

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            renderers[i].GetPropertyBlock(block);
            block.SetColor("_BaseColor", Color.Lerp(baseColors[i], flashColor, t * tintStrength));
            renderers[i].SetPropertyBlock(block);
        }

        glow.enabled = t > 0f;
        glow.intensity = glowIntensity * t;

        if (timer <= 0f)
        {
            // flash over: put everything back to normal
            foreach (Renderer r in renderers) if (r != null) r.SetPropertyBlock(null);
            glow.enabled = false;
        }
    }
}
