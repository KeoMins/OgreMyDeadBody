using UnityEngine;

// (CHRIS)
// the player's own hurt and death sounds
// listens to the Health component, so nothing else has to know about audio
[RequireComponent(typeof(Health))]
public class PlayerSounds : MonoBehaviour
{
    Health health;
    int lastHealth;

    // Start, not Awake: Health sets CurrentHealth in its own Awake and the order between them isn't guaranteed
    void Start()
    {
        health = GetComponent<Health>();
        lastHealth = health.CurrentHealth;
        health.OnHealthChanged.AddListener(HealthChanged);
        health.OnDeath.AddListener(Died);
    }

    // this fires for healing too, so compare against last time to tell it was damage
    void HealthChanged(int current, int max)
    {
        if (current < lastHealth) AudioManager.Play("PlayerHurt", 0.8f);
        lastHealth = current;
    }

    void Died()
    {
        AudioManager.Play("PlayerDeath", 0.5f);
    }
}