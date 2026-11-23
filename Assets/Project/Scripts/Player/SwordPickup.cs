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
    }

    void Update()
    {
        if (playerInRange == null) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame)
        {
            playerInRange.EquipSword();
            OnPickedUp?.Invoke();   // unlocks the exit barrier
            Destroy(gameObject);    // remove the sword from the ground
        }
    }
}