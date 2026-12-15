using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 4f;
    public float sprintSpeed = 7f;
    public float jumpHeight = 1.2f;
    public float gravity = -20f;

    [Header("Look")]
    public Transform cameraHolder;      // the camera, a child of the player
    public float mouseSensitivity = 0.1f;
    public float maxLookAngle = 85f;

    [HideInInspector] public bool inputLocked;   // set by MushroomHeal while eating: no moving (looking around is still allowed)

    [Header("Footsteps")]
    public float walkStride = 2.2f;     // metres between steps when walking
    public float sprintStride = 2.8f;   // longer strides when sprinting

    float stepDistance;
    bool wasGrounded = true;
    
    CharacterController controller;
    float verticalVelocity;
    float pitch;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (GameManager.InputBlocked) return;   // paused or dead
        Look();
        Move();
    }

    void Look()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;

        // left/right turns the whole body
        transform.Rotate(Vector3.up * delta.x);

        // up/down only tilts the camera, clamped so you can't flip over
        pitch = Mathf.Clamp(pitch - delta.y, -maxLookAngle, maxLookAngle);
        cameraHolder.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void Move()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        Vector2 input = Vector2.zero;
        if (!inputLocked)
        {
            if (kb.wKey.isPressed) input.y += 1;
            if (kb.sKey.isPressed) input.y -= 1;
            if (kb.dKey.isPressed) input.x += 1;
            if (kb.aKey.isPressed) input.x -= 1;
        }
        input = Vector2.ClampMagnitude(input, 1f);   // diagonal isn't faster

        float speed = kb.leftShiftKey.isPressed ? sprintSpeed : walkSpeed;
        Vector3 move = (transform.right * input.x + transform.forward * input.y) * speed;

        // keep the player stuck to the ground, and jump if Space is pressed
        if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2f;
        if (!inputLocked && controller.isGrounded && kb.spaceKey.wasPressedThisFrame)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            AudioManager.Play("Jump");
        }

        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);
        // --- footsteps ---
        // count how far we've actually walked and play a step every stride,
        // so steps keep pace with the speed instead of running off a fixed timer
        bool grounded = controller.isGrounded;

        if (grounded && !wasGrounded) AudioManager.Play("Land");
        wasGrounded = grounded;

        float stride = speed > walkSpeed ? sprintStride : walkStride;

        if (grounded && input.sqrMagnitude > 0.01f)
        {
            stepDistance += new Vector3(move.x, 0f, move.z).magnitude * Time.deltaTime;
            if (stepDistance >= stride)
            {
                stepDistance = 0f;
                AudioManager.Play("Footstep");
            }
        }
        else stepDistance = stride;   // so the first step lands the moment you start moving again
    }
}