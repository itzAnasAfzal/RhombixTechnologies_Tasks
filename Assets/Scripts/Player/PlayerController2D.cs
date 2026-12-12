using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The "body" of the player: reads input and moves the Rigidbody2D.
/// It knows nothing about sprites or animations (see PlayerAnimator2D for that).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController2D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovementSettings settings;
    [SerializeField] private Transform groundCheck;

    /// <summary>Fired the moment a jump starts.</summary>
    public event Action Jumped;
    /// <summary>Fired the moment the player touches the ground again (handy for dust / sound later).</summary>
    public event Action Landed;

    public bool IsGrounded { get; private set; }
    public bool FacingRight { get; private set; } = true;
    public float MaxSpeed => settings != null ? settings.maxSpeed : 1f;

    private Rigidbody2D rb;
    private PlayerControls controls;

    private float moveInput;
    private bool jumpHeld;
    private bool isJumpRising;
    private float coyoteCounter;
    private float jumpBufferCounter;

    private void Awake()
    {
        if (settings == null || groundCheck == null)
        {
            Debug.LogError("PlayerController2D: assign 'Settings' and 'Ground Check' in the Inspector.", this);
            enabled = false;
            return;
        }

        rb = GetComponent<Rigidbody2D>();
        controls = new PlayerControls();
        controls.Player.Jump.performed += OnJumpPerformed;
        controls.Player.Jump.canceled += OnJumpCanceled;
    }

    private void OnEnable() { controls?.Enable(); }
    private void OnDisable() { controls?.Disable(); }

    private void OnDestroy()
    {
        if (controls == null) return;
        controls.Player.Jump.performed -= OnJumpPerformed;
        controls.Player.Jump.canceled -= OnJumpCanceled;
        controls.Dispose();
    }

    private void OnJumpPerformed(InputAction.CallbackContext ctx)
    {
        jumpHeld = true;
        jumpBufferCounter = settings.jumpBufferTime;
    }

    private void OnJumpCanceled(InputAction.CallbackContext ctx)
    {
        jumpHeld = false;
    }

    // Input is read every frame...
    private void Update()
    {
        moveInput = controls.Player.Move.ReadValue<Vector2>().x;

        if (moveInput > 0.01f) FacingRight = true;
        else if (moveInput < -0.01f) FacingRight = false;
    }

    // ...but physics is applied on the fixed physics clock.
    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        UpdateGroundState(dt);

        Vector2 v = rb.linearVelocity;
        v.x = ComputeHorizontalSpeed(v.x, dt);
        v = HandleJump(v);

        // Fall faster than we rise: feels snappy instead of floaty.
        rb.gravityScale = v.y < 0f ? settings.fallGravityScale : settings.riseGravityScale;
        v.y = Mathf.Max(v.y, -settings.maxFallSpeed);

        rb.linearVelocity = v;
    }

    private void UpdateGroundState(float dt)
    {
        bool wasGrounded = IsGrounded;
        IsGrounded = Physics2D.OverlapBox(groundCheck.position, settings.groundCheckSize, 0f, settings.groundLayer);

        coyoteCounter = IsGrounded ? settings.coyoteTime : coyoteCounter - dt;
        jumpBufferCounter -= dt;

        if (!wasGrounded && IsGrounded) Landed?.Invoke();
    }

    private float ComputeHorizontalSpeed(float currentX, float dt)
    {
        float targetSpeed = moveInput * settings.maxSpeed;
        bool hasInput = Mathf.Abs(targetSpeed) > 0.01f;

        float rate = hasInput ? settings.groundAcceleration : settings.groundDeceleration;
        if (!IsGrounded) rate *= settings.airControl;

        return Mathf.MoveTowards(currentX, targetSpeed, rate * dt);
    }

    private Vector2 HandleJump(Vector2 v)
    {
        // Start a jump: pressed recently AND was grounded recently.
        if (jumpBufferCounter > 0f && coyoteCounter > 0f)
        {
            v.y = settings.jumpVelocity;
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
            isJumpRising = true;
            Jumped?.Invoke();
        }

        // Variable jump height: released early while still rising -> cut the speed once.
        if (isJumpRising)
        {
            if (v.y <= 0f)
            {
                isJumpRising = false;
            }
            else if (!jumpHeld)
            {
                v.y *= settings.jumpCutMultiplier;
                isJumpRising = false;
            }
        }

        return v;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null || settings == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(groundCheck.position, settings.groundCheckSize);
    }
}