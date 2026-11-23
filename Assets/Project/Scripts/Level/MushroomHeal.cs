using UnityEngine;
using UnityEngine.InputSystem;

// LEVEL SCRIPT (Keo). Goes on the MushroomHealth object, next to a Box Collider with Is Trigger ON.
// Hold E for holdSeconds while looking at the mushrooms to instantly heal healAmount.
// While holding, the player can't move or look. Releasing E early resets the timer to 0.
public class MushroomHeal : MonoBehaviour
{
    public int healAmount = 20;
    public float holdSeconds = 1f;

    [Tooltip("Where the player has to look. Leave empty to use the center of the trigger collider.")]
    public Transform lookTarget;

    Health playerHealth;
    PlayerMovement playerMovement;
    float held;
    bool holding;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerHealth = other.GetComponent<Health>();
        playerMovement = other.GetComponent<PlayerMovement>();
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        StopHolding();
        playerHealth = null;
        playerMovement = null;
    }

    void Update()
    {
        if (playerHealth == null) return;

        bool needsHealing = !playerHealth.IsDead && playerHealth.CurrentHealth < playerHealth.maxHealth;
        Keyboard kb = Keyboard.current;
        bool ePressed = kb != null && kb.eKey.isPressed;

        // Already holding: keep going until E is released or the heal finishes.
        // (Movement is locked, so the player can't look away mid-hold.)
        if (holding)
        {
            if (!ePressed || !needsHealing)
            {
                StopHolding();
                return;
            }

            held += Time.deltaTime;
            if (held >= holdSeconds)
            {
                playerHealth.Heal(healAmount);
                StopHolding();   // timer back to 0; needs a fresh press to start again
            }
            return;
        }

        if (!needsHealing || !IsLookingAtMushrooms())
        {
            InteractPrompt.Hide(this);
            return;
        }

        InteractPrompt.Show(this, "Hold E to eat the mushroom");

        // wasPressedThisFrame so holding E while walking up doesn't instantly start it
        if (kb != null && kb.eKey.wasPressedThisFrame)
        {
            holding = true;
            held = 0f;
            if (playerMovement != null) playerMovement.inputLocked = true;
            InteractPrompt.Show(this, "Eating...");
        }
    }

    void StopHolding()
    {
        holding = false;
        held = 0f;
        if (playerMovement != null) playerMovement.inputLocked = false;
        InteractPrompt.Hide(this);
    }

    void OnDisable() { StopHolding(); }

    bool IsLookingAtMushrooms()
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        Vector3 point;
        if (lookTarget != null) point = lookTarget.position;
        else
        {
            Collider c = GetComponent<Collider>();
            point = c != null ? c.bounds.center : transform.position;
        }
        return InteractPrompt.IsLookingAt(cam.transform, point, 0.7f);
    }
}
