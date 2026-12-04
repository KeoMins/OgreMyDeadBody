using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// (CHRIS, reworked)
// - sits on the parent of the pillars and the submit button
// - decides which ONE thing the crosshair is on (so two close pillars never both turn) and handles the E press
// - the puzzle is only checked when the button calls Submit(), and as a whole: all pillars right = solved,
//   anything else = one "wrong" (onWrong), however many pillars are off
public class RotationPuzzle : MonoBehaviour
{
    // setup
    public RotatingPillar[] pillars;
    [Tooltip("Which step each pillar must end on, in the same order as above. 0 = north, 1 = east, 2 = south, 3 = west.")]
    public int[] solution;
    public PuzzleButton button;

    [Tooltip("One riddle per pillar, same order as above. Shown on the plaques by the room builder.")]
    [TextArea] public string[] riddles;

    // interact
    public float interactRange = 3f;
    [Range(0f, 1f)] public float lookDot = 0.7f;

    public UnityEvent onSolved;   // gate cutscene + exit are wired here
    public UnityEvent onWrong;    // alcove skeletons are wired here

    // true while an alcove sequence or the gate cutscene is running, so the button can't be spammed
    public bool Busy { get; set; }
    public bool Solved { get; private set; }

    Transform player;
    IPuzzleInteractable focused;
    readonly List<IPuzzleInteractable> targets = new List<IPuzzleInteractable>();

    void Awake()
    {
        if (pillars.Length != solution.Length)
            Debug.LogWarning("RotationPuzzle: pillars and solution are different lengths, puzzle can never be solved", this);
    }

    void Update()
    {
        if (GameManager.InputBlocked) { ClearFocus(); return; }

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            player = p.transform;
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        targets.Clear();
        foreach (RotatingPillar p in pillars) if (p != null) targets.Add(p);
        if (button != null) targets.Add(button);

        var points = new Vector3[targets.Count];
        for (int i = 0; i < points.Length; i++) points[i] = targets[i].FocusPoint;

        int index = PuzzleLogic.PickFocused(cam.transform.position, cam.transform.forward, player.position,
                                            points, interactRange, lookDot);

        IPuzzleInteractable next = (index >= 0 && targets[index].CanInteract) ? targets[index] : null;
        if (next != focused) ClearFocus();
        focused = next;
        if (focused == null) return;

        InteractPrompt.Show(this, focused.Prompt);

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame) focused.Interact();
    }

    // called by the submit button
    public void Submit()
    {
        if (Solved || Busy) return;

        int[] steps = new int[pillars.Length];
        for (int i = 0; i < pillars.Length; i++)
            steps[i] = pillars[i] != null ? pillars[i].CurrentStep : -1;

        if (!PuzzleLogic.IsSolved(steps, solution))
        {
            AudioManager.Play("WrongAnswer");
            onWrong?.Invoke();
            return;
        }

        Solved = true;
        Busy = true;   // stays busy: the button is done for good
        foreach (RotatingPillar p in pillars) if (p != null) p.Lock();
        ClearFocus();
        AudioManager.Play("CorrectAnswer");
        onSolved?.Invoke();
    }

    void ClearFocus()
    {
        InteractPrompt.Hide(this);
        focused = null;
    }

    void OnDisable() { ClearFocus(); }
    void OnDestroy() { InteractPrompt.Hide(this); }
}
