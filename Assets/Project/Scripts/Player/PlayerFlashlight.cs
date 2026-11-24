using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerFlashlight : MonoBehaviour
{
    public Light flashlight;            // the Spot Light under Main Camera
    public bool hasFlashlight = false;  // found in the first cave

    void Start()
    {
        flashlight.enabled = hasFlashlight;
    }

    void Update()
    {
        if (!hasFlashlight || GameManager.InputBlocked) return;

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.rightButton.wasPressedThisFrame)
        {
            flashlight.enabled = !flashlight.enabled;   // right-click toggles on/off
        }
    }

    // called by FlashlightPickup
    public void EquipFlashlight()
    {
        hasFlashlight = true;
        flashlight.enabled = true;
    }
}