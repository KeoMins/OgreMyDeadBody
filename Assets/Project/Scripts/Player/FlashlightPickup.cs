using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// Goes on the flashlight object in the level (the parent of your imported flashlight model).
// No collider needed: pickup range is measured from the model itself.
// When picked up, the model is moved into the player's left hand.
public class FlashlightPickup : MonoBehaviour
{
    public UnityEvent OnPickedUp;

    [Header("Pickup")]
    public float pickupRange = 3f;      // meters from the model

    [Header("How it looks in the hand")]
    public float heldLength = 0.35f;     // longest side of the model, in meters
    public Vector3 heldCenter = new Vector3(-0.03f, 0f, 0.18f);  // where the model sits relative to the hand
    public Vector3 heldEulerOffset;     // extra rotation, e.g. (0, 180, 0) if it is held backwards

    Transform player;

    void Update()
    {
        if (GameManager.InputBlocked) return;   // paused or dead
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            player = p.transform;
        }

        Camera cam = Camera.main;
        if (cam == null || !HeldItem.TryGetBounds(transform, out Bounds bounds)) return;

        bool close = Vector3.Distance(player.position, bounds.ClosestPoint(player.position)) <= pickupRange;
        if (!close || !InteractPrompt.IsLookingAt(cam.transform, bounds.center))
        {
            InteractPrompt.Hide(this);
            return;
        }

        InteractPrompt.Show(this, "Press E to pick up the flashlight");

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame)
        {
            PlayerHands(out var equip, out Transform hand);
            if (equip == null) return;

            equip();   // first: the hand must be active so the model's bounds are valid

            if (hand != null)
                HeldItem.Attach(transform, hand, "HeldFlashlight", heldLength, heldCenter, heldEulerOffset);

            AudioManager.Play("ItemPickup");
            OnPickedUp?.Invoke();
            Destroy(gameObject);
        }
    }

    void PlayerHands(out System.Action equip, out Transform hand)
    {
        equip = null; hand = null;
        var comp = player.GetComponent<PlayerFlashlight>();
        if (comp == null) return;
        equip = comp.EquipFlashlight;
        hand = comp.flashlight.transform;
    }

    void OnDestroy() { InteractPrompt.Hide(this); }
    void OnDisable() { InteractPrompt.Hide(this); }
}
