using UnityEngine;
using UnityEngine.InputSystem;

// (CHRIS)
// - one pillar in the puzzle room, press E to turn it a quarter turn
// - same interact pattern as the pickups: own Update, range check, looking-at check, then E
// - the turn is animated; it reads as a mechanism instead of snapping
public class RotatingPillar : MonoBehaviour
{
    // rotation
    public Transform pivot;            // the part that spins, defaults to this object
    public int steps = 4;              // 4 steps = 90 degrees each
    public float turnSeconds = 0.4f;

    // interact
    public float interactRange = 3f;
    public string promptText = "Press E to turn";

    public int CurrentStep { get; private set; }

    RotationPuzzle puzzle;
    Transform player;
    bool turning;
    bool locked;                       // set once the puzzle is solved

    void Awake()
    {
        if (pivot == null) pivot = transform;
        puzzle = GetComponentInParent<RotationPuzzle>();
    }

    void Update()
    {
        if (locked || turning) return;
        if (GameManager.InputBlocked) return;   // paused or dead

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            player = p.transform;
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        bool close = Vector3.Distance(player.position, pivot.position) <= interactRange;
        if (!close || !InteractPrompt.IsLookingAt(cam.transform, pivot.position))
        {
            InteractPrompt.Hide(this);
            return;
        }

        InteractPrompt.Show(this, promptText);

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame) StartCoroutine(Turn());
    }

    System.Collections.IEnumerator Turn()
    {
        turning = true;
        InteractPrompt.Hide(this);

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

        if (puzzle != null) puzzle.CheckSolved();
    }

    // called by the puzzle so you can't keep spinning after it's done
    public void Lock()
    {
        locked = true;
        InteractPrompt.Hide(this);
    }

    void OnDestroy() { InteractPrompt.Hide(this); }
    void OnDisable() { InteractPrompt.Hide(this); }
}