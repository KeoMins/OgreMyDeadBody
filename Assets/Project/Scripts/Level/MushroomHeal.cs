using UnityEngine;
using UnityEngine.InputSystem;

// LEVEL SCRIPT (Keo). Goes on the MushroomHealth parent. Every CHILD of it is one mushroom.
//
// Look at a mushroom and hold E for holdSeconds: a circle fills up, then you instantly heal healAmount
// and that mushroom disappears (it can't be eaten again). While holding, the player can't move but can
// still look around. Releasing E early, or looking away from the mushroom, resets the circle to 0.
public class MushroomHeal : MonoBehaviour
{
    public int healAmount = 20;
    public float holdSeconds = 1f;
    public float eatRange = 3f;   // meters from the mushroom

    Transform player;
    Health playerHealth;
    PlayerMovement playerMovement;

    Transform target;   // the mushroom currently being eaten
    float held;
    AudioSource chewLoop;   // runs while holding E, stopped by StopEating

    void Update()
    {
        if (GameManager.InputBlocked) return;   // paused or dead
        if (!FindPlayer()) return;

        bool needsHealing = !playerHealth.IsDead && playerHealth.CurrentHealth < playerHealth.maxHealth;
        Keyboard kb = Keyboard.current;
        bool ePressed = kb != null && kb.eKey.isPressed;

        // Already eating one: keep going until E is released or it finishes.
        if (target != null)
        {
            if (!ePressed || !needsHealing || !target.gameObject.activeInHierarchy || !StillLookingAt(target))
            {
                StopEating();
                return;
            }

            held += Time.deltaTime;
            HoldProgressRing.SetProgress(this, held / holdSeconds);

            if (held >= holdSeconds)
            {
                playerHealth.Heal(healAmount);
                AudioManager.Play("MushroomHeal", 0.45f);
                target.gameObject.SetActive(false);   // the mushroom is gone
                StopEating();
            }
            return;
        }

        Transform looked = needsHealing ? FindLookedAtMushroom() : null;
        if (looked == null)
        {
            InteractPrompt.Hide(this);
            return;
        }

        InteractPrompt.Show(this, "Hold E to eat the mushroom");

        // wasPressedThisFrame so holding E while walking up doesn't instantly start it
        if (kb != null && kb.eKey.wasPressedThisFrame)
        {
            target = looked;
            held = 0f;
            if (playerMovement != null) playerMovement.inputLocked = true;
            InteractPrompt.Hide(this);
            HoldProgressRing.SetProgress(this, 0f);
            // null follow = 2D, since it's the player doing the chewing
            chewLoop = AudioManager.Loop("MushroomEat", null, 0.7f);
        }
    }

    // Looser than the starting check, so a small wobble of the mouse doesn't cancel the hold.
    bool StillLookingAt(Transform mushroom)
    {
        Camera cam = Camera.main;
        if (cam == null || !HeldItem.TryGetBounds(mushroom, out Bounds b)) return false;
        return InteractPrompt.IsLookingAt(cam.transform, b.center, 0.7f);
    }

    bool FindPlayer()
    {
        if (player != null) return true;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return false;
        player = p.transform;
        playerHealth = p.GetComponent<Health>();
        playerMovement = p.GetComponent<PlayerMovement>();
        return playerHealth != null;
    }

    // The closest mushroom (child) that is in range and that the camera is pointing at.
    Transform FindLookedAtMushroom()
    {
        Camera cam = Camera.main;
        if (cam == null) return null;

        Transform best = null;
        float bestDistance = float.MaxValue;
        foreach (Transform mushroom in transform)
        {
            if (!mushroom.gameObject.activeInHierarchy) continue;
            if (!HeldItem.TryGetBounds(mushroom, out Bounds b)) continue;

            float distance = Vector3.Distance(player.position, b.ClosestPoint(player.position));
            if (distance > eatRange || distance >= bestDistance) continue;
            if (!InteractPrompt.IsLookingAt(cam.transform, b.center, 0.85f)) continue;

            best = mushroom;
            bestDistance = distance;
        }
        return best;
    }

    void StopEating()
    {
        target = null;
        held = 0f;
        if (chewLoop != null) { AudioManager.StopLoop(chewLoop); chewLoop = null; }
        if (playerMovement != null) playerMovement.inputLocked = false;
        HoldProgressRing.Hide(this);
        InteractPrompt.Hide(this);
    }

    void OnDisable() { StopEating(); }
}
