using UnityEngine;
using UnityEngine.InputSystem;

// TEMPORARY PREVIEW TOOL (Keo / Level design).
// Lets you walk around a level scene to check lighting, scale, and collisions.
// This is NOT the real player. Delete the PREVIEW_Walker object from the scene
// once Aarav's Player prefab is placed at PlayerSpawn.
//
// Controls: WASD = move, Mouse = look, Shift = sprint, Space = jump,
//           F = toggle flashlight, Esc = release mouse, click = grab mouse again.
[RequireComponent(typeof(CharacterController))]
public class PreviewWalker : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 15f;
    public float sprintSpeed = 20f;
    public float jumpHeight = 1f;
    public float gravity = -20f;

    [Header("Look")]
    public float lookSensitivity = 1.5f;
    public float maxPitch = 85f;

    [Header("References (found automatically if left empty)")]
    public Transform cameraPivot;
    public Light flashlight;

    CharacterController controller;
    float pitch;
    float verticalVelocity;

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (cameraPivot == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraPivot = cam.transform;
        }

        if (flashlight == null && cameraPivot != null)
        {
            flashlight = cameraPivot.GetComponentInChildren<Light>(true);
        }
    }

    void Start()
    {
        SetCursorLocked(true);
        if (flashlight != null) flashlight.enabled = false; // start in the dark
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (keyboard == null || mouse == null) return;

        // Mouse capture
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            SetCursorLocked(false);
        }
        else if (mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
        {
            SetCursorLocked(true);
        }

        bool locked = Cursor.lockState == CursorLockMode.Locked;

        // Look
        if (locked)
        {
            Vector2 look = mouse.delta.ReadValue() * lookSensitivity;
            transform.Rotate(0f, look.x, 0f);
            pitch = Mathf.Clamp(pitch - look.y, -maxPitch, maxPitch);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
        }

        // Move
        Vector2 input = Vector2.zero;
        if (locked)
        {
            if (keyboard.wKey.isPressed) input.y += 1f;
            if (keyboard.sKey.isPressed) input.y -= 1f;
            if (keyboard.dKey.isPressed) input.x += 1f;
            if (keyboard.aKey.isPressed) input.x -= 1f;
            input = Vector2.ClampMagnitude(input, 1f);
        }

        float speed = keyboard.leftShiftKey.isPressed ? sprintSpeed : walkSpeed;
        Vector3 move = (transform.right * input.x + transform.forward * input.y) * speed;

        // Gravity and jumping
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f; // small push keeps the controller stuck to the floor
        }
        if (locked && controller.isGrounded && keyboard.spaceKey.wasPressedThisFrame)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }
        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);

        // Flashlight
        if (locked && flashlight != null && keyboard.fKey.wasPressedThisFrame)
        {
            flashlight.enabled = !flashlight.enabled;
        }
    }

    void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
