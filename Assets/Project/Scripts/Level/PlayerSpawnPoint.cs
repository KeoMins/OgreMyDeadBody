using UnityEngine;

// LEVEL SCRIPT (Keo). Put one in each scene the player can arrive in.
// When the scene starts, the (persistent) Player is moved here and turned to face this object's forward direction.
//
// If there is no Player yet (for example you pressed Play directly in this scene), it creates one from
// playerPrefab, and gives it the sword and flashlight if giveItemsWhenCreated is on, so you can test.
public class PlayerSpawnPoint : MonoBehaviour
{
    public GameObject playerPrefab;
    public bool giveItemsWhenCreated = true;

    void Start()
    {
        GameObject player = GameObject.FindWithTag("Player");
        bool created = false;

        if (player == null)
        {
            if (playerPrefab == null)
            {
                Debug.LogWarning("PlayerSpawnPoint: no Player in the scene and no playerPrefab assigned.");
                return;
            }
            player = Instantiate(playerPrefab);
            created = true;
        }

        // a CharacterController must be off while teleporting, or it moves the player back
        CharacterController controller = player.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;
        player.transform.SetPositionAndRotation(transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        if (controller != null) controller.enabled = true;

        if (created && giveItemsWhenCreated)
        {
            PlayerSword sword = player.GetComponent<PlayerSword>();
            if (sword != null) sword.EquipSword();
            PlayerFlashlight flashlight = player.GetComponent<PlayerFlashlight>();
            if (flashlight != null) flashlight.EquipFlashlight();
        }
    }
}
