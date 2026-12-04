using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// LEVEL SCRIPT. Trigger zone beyond the puzzle room's gate (Box Collider, Is Trigger ON).
// When the player walks in: max health goes up, they glow briefly, then fade to the next level.
// Hook up: RotationPuzzle > On Solved  ->  PuzzleExit.Arm()   (so it can't be entered before the puzzle is solved)
public class PuzzleExit : MonoBehaviour
{
    public int targetMaxHealth = 200;
    public string nextScene = "BossRoom";
    public float loadDelay = 1.5f;

    [Header("Glow")]
    public Color glowColor = new Color(1f, 0.85f, 0.45f);
    public float glowIntensity = 25f;
    public float glowRange = 8f;
    public float glowSeconds = 1.5f;

    bool armed;
    bool triggered;

    public void Arm() { armed = true; }

    void OnTriggerEnter(Collider other)
    {
        if (!armed || triggered || !other.CompareTag("Player")) return;
        triggered = true;
        StartCoroutine(Run(other.transform.root));
    }

    IEnumerator Run(Transform player)
    {
        Health health = player.GetComponent<Health>();
        if (health != null && health.maxHealth < targetMaxHealth)
        {
            health.IncreaseMaxHealth(targetMaxHealth - health.maxHealth);
            AudioManager.Play("HealthIncrease");
        }

        StartCoroutine(Glow(player));

        yield return new WaitForSeconds(loadDelay);

        if (GameManager.Instance != null) GameManager.Instance.LoadScene(nextScene);
        else SceneManager.LoadScene(nextScene);
    }

    // a warm light that swells and fades on the player
    IEnumerator Glow(Transform player)
    {
        var go = new GameObject("MaxHealthGlow");
        go.transform.SetParent(player, false);
        go.transform.localPosition = Vector3.up * 1f;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = glowColor;
        l.range = glowRange;
        l.shadows = LightShadows.None;
        l.intensity = 0f;
        Destroy(go, glowSeconds + 0.2f);   // the player outlives this scene, so never leave the light behind

        for (float t = 0f; t < glowSeconds; t += Time.deltaTime)
        {
            // 0 -> 1 -> 0 over the duration
            l.intensity = glowIntensity * Mathf.Sin(Mathf.Clamp01(t / glowSeconds) * Mathf.PI);
            yield return null;
        }
        Destroy(go);
    }
}
