using UnityEngine;
using UnityEngine.Events;

// LEVEL SCRIPT (Keo). Blocks an exit until Unlock() is called.
//
// Hierarchy setup:
//   ExitBarrier            (empty parent)
//     Blocker              Box Collider, Is Trigger OFF, no renderer (invisible wall)
//     HintZone             Box Collider, Is Trigger ON, in front of the Blocker  <- THIS SCRIPT GOES HERE
//
// Hook-ups (Inspector):
//   - Sword pickup's "On Picked Up" event  ->  HintZone > ExitBarrier > Unlock()
//   (The message popup is shown automatically via HintPopup: 5 seconds, then it fades out.)
//   - On Player Blocked / Left Barrier / Unlocked events are optional extra hooks.
public class ExitBarrier : MonoBehaviour
{
    [Tooltip("The parent object holding both the Blocker and this HintZone. Deactivated on unlock.")]
    public GameObject barrierRoot;

    [TextArea]
    public string blockedMessage = "I can't go on without a weapon. I should look around.";

    [Header("Events")]
    public UnityEvent<string> OnPlayerBlocked;
    public UnityEvent OnPlayerLeftBarrier;
    public UnityEvent OnUnlocked;

    bool unlocked;

    void Start()
    {
        HintPopup.Preload(blockedMessage);
    }

    void OnTriggerEnter(Collider other)
    {
        if (unlocked || !other.CompareTag("Player")) return;

        HintPopup.Show(blockedMessage);
        OnPlayerBlocked?.Invoke(blockedMessage);
    }

    void OnTriggerExit(Collider other)
    {
        if (unlocked || !other.CompareTag("Player")) return;

        OnPlayerLeftBarrier?.Invoke();
    }

    // Call this when the sword is picked up.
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
