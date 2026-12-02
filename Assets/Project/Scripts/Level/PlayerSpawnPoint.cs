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

    [Header("Models used when the player is created here (testing). Normally the models come from StartRoom.")]
    public GameObject swordModelPrefab;
    public GameObject flashlightModelPrefab;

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
            if (sword != null)
            {
                sword.EquipSword();
                GiveModel(swordModelPrefab, sword.sword, "HeldSword", 0.75f, new Vector3(0f, 0f, 0.45f), HeldItem.SwordGlow, true);
            }
            PlayerFlashlight flashlight = player.GetComponent<PlayerFlashlight>();
            if (flashlight != null)
            {
                flashlight.EquipFlashlight();
                GiveModel(flashlightModelPrefab, flashlight.flashlight.transform, "HeldFlashlight", 0.35f, new Vector3(-0.03f, 0f, 0.18f));
            }
        }
    }

    // same sizing as the pickups in StartRoom (see SwordPickup / FlashlightPickup)
    static void GiveModel(GameObject modelPrefab, Transform hand, string holderName, float length, Vector3 center, Color? glow = null, bool blade = false)
    {
        if (modelPrefab == null || hand == null) return;
        var temp = new GameObject("TempModel");
        Instantiate(modelPrefab, temp.transform);
        HeldItem.Attach(temp.transform, hand, holderName, length, center, Vector3.zero, glow, blade);
        Destroy(temp);
    }
}
