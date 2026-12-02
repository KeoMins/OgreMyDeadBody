using UnityEngine;
using UnityEngine.Events;

// LEVEL SCRIPT (Keo). Same idea as ExitBarrier, but for the MobRoom gate: while the gate is closed,
// walking up to it shows a message. The gate itself (its fence colliders) is what physically blocks the player.
//
// Goes on a trigger zone in front of the gate (Box Collider, Is Trigger ON).
// GateCutscene calls Unlock() when the last skeleton dies, which hides the message and removes the zone.
public class GateBarrier : MonoBehaviour
{
    [TextArea]
    public string blockedMessage = "You must find and kill all the skeletons before moving on";

    public UnityEvent<string> OnPlayerBlocked;
    public UnityEvent OnUnlocked;

    [Tooltip("How long the message stays after the player walks away, before it fades out.")]
    public float lingerSeconds = 2.5f;

    bool unlocked;
    bool inside;
    float nextRefresh;

    void Start()
    {
        HintPopup.Preload(blockedMessage);
    }

    void OnTriggerEnter(Collider other)
    {
        if (unlocked || !other.CompareTag("Player")) return;

        inside = true;
        nextRefresh = Time.time + 3f;
        HintPopup.Show(blockedMessage);
        OnPlayerBlocked?.Invoke(blockedMessage);
    }

    // keep the message up the whole time the player stands at the gate
    void Update()
    {
        if (!inside || unlocked || Time.time < nextRefresh) return;
        nextRefresh = Time.time + 3f;
        HintPopup.Show(blockedMessage);
    }

    // when the player walks away the message lingers a moment, then fades out on its own
    void OnTriggerExit(Collider other)
    {
        if (unlocked || !other.CompareTag("Player")) return;

        inside = false;
        HintPopup.Show(blockedMessage, lingerSeconds);
    }

    [ContextMenu("Unlock (test)")]
    public void Unlock()
    {
        if (unlocked) return;
        unlocked = true;

        HintPopup.Hide();
        OnUnlocked?.Invoke();
        gameObject.SetActive(false);   // removes the trigger zone
    }
}
