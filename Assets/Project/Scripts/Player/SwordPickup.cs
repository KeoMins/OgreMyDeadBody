using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// Goes on the rusty sword lying in the level.
// Needs a collider with Is Trigger ON, which is the pickup range.
public class SwordPickup : MonoBehaviour
{
    public UnityEvent OnPickedUp;   // Keo connects ExitBarrier.Unlock() to this

    PlayerSword playerInRange;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = other.GetComponent<PlayerSword>();
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = null;
        InteractPrompt.Hide(this);
    }

    // center of the pickup's trigger box (the object's pivot can sit on the floor)
    Vector3 LookPoint()
    {
        Collider c = GetComponent<Collider>();
        return c != null ? c.bounds.center : transform.position;
    }

    void OnDestroy() { InteractPrompt.Hide(this); }
    void OnDisable() { InteractPrompt.Hide(this); }

    void Update()
    {
        if (playerInRange == null) return;

        // only react when the player is actually looking at it
        if (!InteractPrompt.IsLookingAt(Camera.main != null ? Camera.main.transform : null, LookPoint()))
        {
            InteractPrompt.Hide(this);
            return;
        }
        InteractPrompt.Show(this, "Press E to pick up the sword");

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame)
        {
            playerInRange.EquipSword();
            OnPickedUp?.Invoke();   // unlocks the exit barrier
            Destroy(gameObject);    // remove the sword from the ground
        }
    }
}