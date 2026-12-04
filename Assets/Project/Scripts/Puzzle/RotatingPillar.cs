using UnityEngine;

// (CHRIS)
// - one pillar in the puzzle room, press E to turn it a quarter turn
// - RotationPuzzle decides which pillar the player is aiming at and calls Interact() on just that one
// - the turn is animated; it reads as a mechanism instead of snapping
public class RotatingPillar : MonoBehaviour, IPuzzleInteractable
{
    // rotation
    public Transform pivot;            // the part that spins, defaults to this object
    public int steps = 4;              // 4 steps = 90 degrees each
    public float turnSeconds = 0.4f;

    public string promptText = "Press E to turn";

    public int CurrentStep { get; private set; }

    bool turning;
    bool locked;                       // set once the puzzle is solved

    void Awake()
    {
        if (pivot == null) pivot = transform;
    }

    public Vector3 FocusPoint => (pivot != null ? pivot : transform).position;
    public string Prompt => promptText;
    public bool CanInteract => !locked && !turning;

    public void Interact()
    {
        if (!CanInteract) return;
        AudioManager.PlayAt("PillarTurn", transform.position);
        StartCoroutine(Turn());
    }

    System.Collections.IEnumerator Turn()
    {
        turning = true;

        Quaternion from = pivot.rotation;
        Quaternion to = from * Quaternion.Euler(0f, 360f / steps, 0f);

        float t = 0f;
        while (t < turnSeconds)
        {
            t += Time.deltaTime;
            pivot.rotation = Quaternion.Slerp(from, to, t / turnSeconds);
            yield return null;
        }
        pivot.rotation = to;

        CurrentStep = (CurrentStep + 1) % steps;
        turning = false;
    }

    // called by the puzzle so you can't keep spinning after it's done
    public void Lock()
    {
        locked = true;
    }
}
