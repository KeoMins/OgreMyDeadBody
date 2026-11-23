using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// Goes on the flashlight hidden in the carcasses.
// Needs a collider with Is Trigger ON, which is the pickup range.
public class FlashlightPickup : MonoBehaviour
{
    public UnityEvent OnPickedUp;   // optional hook for Keo

    PlayerFlashlight playerInRange;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = other.GetComponent<PlayerFlashlight>();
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
            playerInRange.EquipFlashlight();
            OnPickedUp?.Invoke();
            Destroy(gameObject);
        }
    }
}