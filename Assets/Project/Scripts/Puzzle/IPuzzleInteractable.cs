using UnityEngine;

// Anything in the puzzle room the player can aim at and press E on (pillars, the submit button).
// RotationPuzzle picks the one thing the crosshair is on, so only that one ever shows a prompt or reacts.
public interface IPuzzleInteractable
{
    Vector3 FocusPoint { get; }   // world point used to aim at it
    string Prompt { get; }
    bool CanInteract { get; }
    void Interact();
}
