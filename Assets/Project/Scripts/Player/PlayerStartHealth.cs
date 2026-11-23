using UnityEngine;

// Goes on the Player. Makes the player spawn already hurt (for the StartRoom mushroom tutorial)
// and creates the health bar HUD. Uses Health.TakeDamage, so Health itself is unchanged.
[RequireComponent(typeof(Health))]
public class PlayerStartHealth : MonoBehaviour
{
    public int startHealth = 100;   // 100 = full health; StartRoom's Player instance overrides this to 40

    void Start()
    {
        Health health = GetComponent<Health>();
        HealthBarHUD.Create(health);
        int missing = health.maxHealth - startHealth;
        if (missing > 0) health.TakeDamage(missing);
    }
}
