
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxRender3D))]
public class PlayerMovement3D : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0f)] private float moveSpeed = 5f;
    [Range(0f, 1f)]
    [SerializeField] private float acceleration = 1f;

    [Header("Jumping")]
    [SerializeField, Min(0f)] private float jumpHeight = 2f;
    [SerializeField, Min(0.1f)] private float gravity = 25f;
    [SerializeField, Min(1f)] private float maxFallSpeed = 20f;
    [SerializeField, Min(0f)] private float coyoteTime = 0.1f;
    [SerializeField] private bool allowCoyoteJump = true;

    public Vector3 Velocity { get; private set; }
    public bool IsGrounded { get; private set; }

    private BoxRender3D box;
    private float jumpVelocity;
    private float coyoteCounter;



    private void Awake()
    {
        box = GetComponent<BoxRender3D>();

        jumpVelocity = Mathf.Sqrt(
            2f * gravity * jumpHeight
        );
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        Keyboard keyboard = Keyboard.current;

        float input = 0f;

        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed ||
                keyboard.leftArrowKey.isPressed)
                input -= 1f;

            if (keyboard.dKey.isPressed ||
                keyboard.rightArrowKey.isPressed)
                input += 1f;
        }

        float targetVx = input * moveSpeed;

        float newVx = Mathf.MoveTowards(
            Velocity.x,
            targetVx,
            moveSpeed * acceleration * dt * 10f
        );

        float newVy = IsGrounded
            ? 0f
            : Velocity.y - gravity * dt;

        newVy = Mathf.Max(newVy, -maxFallSpeed);

        bool jumpPressed = keyboard != null &&
        (
            keyboard.spaceKey.wasPressedThisFrame ||
            keyboard.wKey.wasPressedThisFrame ||
            keyboard.upArrowKey.wasPressedThisFrame
        );

        if (IsGrounded)
            coyoteCounter = coyoteTime;
        else
            coyoteCounter = Mathf.Max(
                0f,
                coyoteCounter - dt
            );

        if (jumpPressed &&
            (IsGrounded ||
            (allowCoyoteJump && coyoteCounter > 0f)))
        {
            newVy = jumpVelocity;
            coyoteCounter = 0f;
            IsGrounded = false;
        }

        Velocity = new Vector3(newVx, newVy, 0f);

        transform.position += Velocity * dt;
    }

    public void SetGrounded(bool grounded)
    {
        IsGrounded = grounded;

        if (grounded && Velocity.y < 0f)
        {
            Velocity = new Vector3(
                Velocity.x,
                0f,
                0f
            );
        }
    }
}
