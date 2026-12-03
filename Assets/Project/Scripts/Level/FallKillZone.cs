using UnityEngine;
using UnityEngine.Events;

// LEVEL SCRIPT (boss room). Goes on a trigger box at the bottom of the chasm (the KillVolume).
// When the player reaches it they die: the normal death screen shows, and pressing the respawn key reloads the
// scene, which resets everything (bridge, fire, flashlight) and puts the player back at the PlayerSpawnPoint.
[RequireComponent(typeof(Collider))]
public class FallKillZone : MonoBehaviour
{
    public UnityEvent onPlayerFell;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        Health health = other.GetComponentInParent<Health>();
        if (health == null || health.IsDead) return;
        onPlayerFell?.Invoke();
        health.TakeDamage(health.maxHealth);   // GameManager listens to Health.OnDeath and shows the death screen
    }
}
