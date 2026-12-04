using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// Goes on the sword object in the level (the parent of your imported sword model).
// No collider needed: pickup range is measured from the model itself.
// When picked up, the model is moved into the player's right hand.
public class SwordPickup : MonoBehaviour
{
    public UnityEvent OnPickedUp;   // Keo connects ExitBarrier.Unlock() to this

    [Header("Pickup")]
    public float pickupRange = 3f;      // meters from the model

    [Header("How it looks in the hand")]
    public float heldLength = 0.75f;     // longest side of the model, in meters
    public Vector3 heldCenter = new Vector3(0f, 0f, 0.45f);  // where the model sits relative to the hand
    public Vector3 heldEulerOffset;     // extra rotation, e.g. (0, 180, 0) if it is held backwards
    [ColorUsage(false, true)]
    public Color heldGlow = HeldItem.SwordGlow;   // faint glow so the sword is visible in the dark; set to black for none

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

        InteractPrompt.Show(this, "Press E to pick up the sword");

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame)
        {
            PlayerHands(out var equip, out Transform hand);
            if (equip == null) return;

            equip();   // first: the hand must be active so the model's bounds are valid

            if (hand != null)
                HeldItem.Attach(transform, hand, "HeldSword", heldLength, heldCenter, heldEulerOffset, heldGlow, true);

            AudioManager.Play("ItemPickup");
            OnPickedUp?.Invoke();
            Destroy(gameObject);
        }
    }

    void PlayerHands(out System.Action equip, out Transform hand)
    {
        equip = null; hand = null;
        var comp = player.GetComponent<PlayerSword>();
        if (comp == null) return;
        equip = comp.EquipSword;
        hand = comp.sword;
    }

    void OnDestroy() { InteractPrompt.Hide(this); }
    void OnDisable() { InteractPrompt.Hide(this); }
}
