using System.Collections;
using UnityEngine;

// The submit button of the puzzle room. Press E on it to check the pillars.
// RotationPuzzle aims at it and calls Interact(), same as for the pillars.
// Optional child named "Cap": it dips down when pressed.
public class PuzzleButton : MonoBehaviour, IPuzzleInteractable
{
    public RotationPuzzle puzzle;
    public string promptText = "Press E to submit";
    public Transform cap;
    public float pressDepth = 0.06f;
    public float pressSeconds = 0.25f;

    bool pressing;

    void Awake()
    {
        if (cap == null) cap = transform.Find("Cap");
    }

    public Vector3 FocusPoint => (cap != null ? cap : transform).position;
    public string Prompt => promptText;
    public bool CanInteract => !pressing && puzzle != null && !puzzle.Busy && !puzzle.Solved;

    public void Interact()
    {
        if (!CanInteract) return;
        StartCoroutine(Press());
    }

    IEnumerator Press()
    {
        pressing = true;
        Vector3 up = cap != null ? cap.localPosition : Vector3.zero;
        Vector3 down = up + Vector3.down * pressDepth;

        // push down in the first half, back up in the second; the check happens at the bottom
        yield return Move(up, down, pressSeconds * 0.5f);
        puzzle.Submit();
        yield return Move(down, up, pressSeconds * 0.5f);

        pressing = false;
    }

    IEnumerator Move(Vector3 from, Vector3 to, float seconds)
    {
        if (cap == null) { yield return new WaitForSeconds(seconds); yield break; }
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            cap.localPosition = Vector3.Lerp(from, to, t / seconds);
            yield return null;
        }
        cap.localPosition = to;
    }
}
