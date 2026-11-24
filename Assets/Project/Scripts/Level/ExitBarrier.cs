using UnityEngine;
using UnityEngine.Events;

// LEVEL SCRIPT (Keo). Blocks an exit until the player has a weapon AND is at full health.
//
// Hierarchy setup:
//   ExitBarrier            (empty parent)
//     Blocker              Box Collider, Is Trigger OFF, no renderer (invisible wall)
//     HintZone             Box Collider, Is Trigger ON, in front of the Blocker  <- THIS SCRIPT GOES HERE
//
// Hook-ups (Inspector):
//   - Sword pickup's "On Picked Up" event  ->  HintZone > ExitBarrier > WeaponObtained()
//     (the barrier then opens by itself as soon as the player is also at full health)
//   (The message popup is shown automatically via HintPopup: 5 seconds, then it fades out.)
//   - On Player Blocked / Left Barrier / Unlocked events are optional extra hooks.
public class ExitBarrier : MonoBehaviour
{
    [Tooltip("The parent object holding both the Blocker and this HintZone. Deactivated on unlock.")]
    public GameObject barrierRoot;

    [TextArea]
    public string blockedMessage = "I can't go on without a weapon. I should look around.";

    [TextArea]
    public string needHealthMessage = "I'm too hurt to go on. Those mushrooms might help.";

    [Header("Events")]
    public UnityEvent<string> OnPlayerBlocked;
    public UnityEvent OnPlayerLeftBarrier;
    public UnityEvent OnUnlocked;

    bool unlocked;
    bool weaponObtained;
    Health playerHealth;

    void Start()
    {
        HintPopup.Preload(blockedMessage);
    }

    // Hook this to the sword pickup's "On Picked Up" event.
    public void WeaponObtained()
    {
        weaponObtained = true;
        TryUnlock();
    }

    void Update()
    {
        if (!unlocked && weaponObtained) TryUnlock();   // opens once the player has healed up
    }

    void TryUnlock()
    {
        if (unlocked || !weaponObtained) return;

        if (playerHealth == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerHealth = p.GetComponent<Health>();
        }
        if (playerHealth == null || playerHealth.CurrentHealth < playerHealth.maxHealth) return;

        Unlock();
    }

    void OnTriggerEnter(Collider other)
    {
        if (unlocked || !other.CompareTag("Player")) return;

        string message = weaponObtained ? needHealthMessage : blockedMessage;
        HintPopup.Show(message);
        OnPlayerBlocked?.Invoke(message);
    }

    void OnTriggerExit(Collider other)
    {
        if (unlocked || !other.CompareTag("Player")) return;

        OnPlayerLeftBarrier?.Invoke();
    }

    // Opens the barrier. Called automatically once the weapon and full health conditions are met.
    // In Play mode you can also right-click this component's title and choose "Unlock (test)".
    [ContextMenu("Unlock (test)")]
    public void Unlock()
    {
        if (unlocked) return;
        unlocked = true;

        HintPopup.Hide();              // hide the message if it is showing
        OnPlayerLeftBarrier?.Invoke();
        OnUnlocked?.Invoke();

        GameObject root = barrierRoot != null ? barrierRoot : gameObject;
        root.SetActive(false);         // removes the Blocker and the HintZone
    }
}
