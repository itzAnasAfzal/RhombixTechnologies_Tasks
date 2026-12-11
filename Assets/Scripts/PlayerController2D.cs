using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController2D : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float acceleration = 70f;
    [SerializeField] private float deceleration = 90f;

    [Header("Jump")]
    [SerializeField] private float jumpVelocity = 14f;
    [SerializeField] private float coyoteTime = 0.1f;      // grace time after leaving a ledge
    [SerializeField] private float jumpBufferTime = 0.1f;  // remembers an early jump press
    [SerializeField] private float jumpCutMultiplier = 0.5f; // release early = shorter jump

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.5f, 0.1f);
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody2D rb;
    private PlayerControls controls;

    private float moveInput;
    private bool isGrounded;
    private float coyoteCounter;
    private float jumpBufferCounter;
    private bool jumpCutRequested;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        controls = new PlayerControls();

        controls.Player.Jump.performed += OnJumpPressed;
        controls.Player.Jump.canceled += OnJumpReleased;
    }

    private void OnEnable() => controls.Enable();
    private void OnDisable() => controls.Disable();

    private void OnDestroy()
    {
        controls.Player.Jump.performed -= OnJumpPressed;
        controls.Player.Jump.canceled -= OnJumpReleased;
    }

    private void OnJumpPressed(InputAction.CallbackContext ctx)
    {
        jumpBufferCounter = jumpBufferTime;
    }

    private void OnJumpReleased(InputAction.CallbackContext ctx)
    {
        jumpCutRequested = true;
    }

    private void Update()
    {
        // Read keyboard/gamepad (we only care about left/right)
        moveInput = controls.Player.Move.ReadValue<Vector2>().x;

        // Count down the timers
        jumpBufferCounter -= Time.deltaTime;
        coyoteCounter = isGrounded ? coyoteTime : coyoteCounter - Time.deltaTime;

        // Flip sprite to face direction
        if (moveInput > 0.01f) transform.localScale = new Vector3(1, 1, 1);
        else if (moveInput < -0.01f) transform.localScale = new Vector3(-1, 1, 1);
    }

    private void FixedUpdate()
    {
        CheckGround();
        HandleMove();
        HandleJump();
    }

    private void CheckGround()
    {
        isGrounded = Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundLayer);
    }

    private void HandleMove()
    {
        float targetSpeed = moveInput * moveSpeed;
        float rate = Mathf.Abs(targetSpeed) > 0.01f ? acceleration : deceleration;

        float newX = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, rate * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);
    }

    private void HandleJump()
    {
        // Jump if: player pressed recently AND was grounded recently
        if (jumpBufferCounter > 0f && coyoteCounter > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpVelocity);
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
        }

        // Released the button while still going up → cut the jump short
        if (jumpCutRequested)
        {
            if (rb.linearVelocity.y > 0f)
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
            jumpCutRequested = false;
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
    }
}