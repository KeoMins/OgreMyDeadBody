using UnityEngine;

// Goes on the Player prefab. Keeps the player (items, health, held models) alive when a new scene loads.
// If a second Player shows up (for example a Player prefab left in a later scene), the new one is removed.
public class PlayerPersistence : MonoBehaviour
{
    static PlayerPersistence instance;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            gameObject.SetActive(false);   // so Start() never runs on the duplicate
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }
}
