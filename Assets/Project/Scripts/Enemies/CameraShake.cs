using UnityEngine;

// Shakes the main camera. Call CameraShake.Shake(...) from any script; nothing to add in the scene.
public class CameraShake : MonoBehaviour
{
    static CameraShake instance;

    Transform cam;
    Vector3 offset;      // how far the camera is currently pushed
    float timeLeft;
    float strength;

    public static void Shake(float duration, float amount)
    {
        // make the shake object the first time it's needed
        if (instance == null) instance = new GameObject("CameraShake").AddComponent<CameraShake>();

        instance.timeLeft = duration;
        instance.strength = amount;
    }

    void LateUpdate()
    {
        // undo last frame's push so the camera never drifts
        if (cam != null) cam.localPosition -= offset;
        offset = Vector3.zero;

        // no shaking when finished, paused/dead, or during a cutscene
        if (timeLeft <= 0f || Time.timeScale == 0f || GameManager.CutsceneActive) return;
        if (Camera.main == null) return;

        timeLeft -= Time.deltaTime;
        cam = Camera.main.transform;
        offset = (Vector3)Random.insideUnitCircle * strength;
        cam.localPosition += offset;
    }
}