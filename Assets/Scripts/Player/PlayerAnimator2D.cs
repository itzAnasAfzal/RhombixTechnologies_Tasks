using UnityEngine;

/// <summary>
/// The "stage manager": watches what the body is doing and tells the Animator which pose to show.
/// Put this on the 'Visual' child object (the one with the SpriteRenderer + Animator).
/// It finds the controller and Rigidbody2D on the parent automatically.
/// </summary>
[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class PlayerAnimator2D : MonoBehaviour
{
    [Header("Walk animation speed")]
    [Tooltip("Slowest the walk animation will play (so the legs still move when barely moving).")]
    [SerializeField] private float minWalkAnimSpeed = 0.3f;
    [Tooltip("Fastest the walk animation will play at full run speed.")]
    [SerializeField] private float maxWalkAnimSpeed = 1.2f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int VelocityYHash = Animator.StringToHash("VelocityY");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int AnimSpeedHash = Animator.StringToHash("AnimSpeed");
    private static readonly int JumpHash = Animator.StringToHash("Jump");

    private PlayerController2D controller;
    private Rigidbody2D body;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        controller = GetComponentInParent<PlayerController2D>();
        body = GetComponentInParent<Rigidbody2D>();

        if (controller == null || body == null)
        {
            Debug.LogError("PlayerAnimator2D: needs PlayerController2D and Rigidbody2D on a parent object.", this);
            enabled = false;
        }
    }

    private void OnEnable() { if (controller != null) controller.Jumped += OnJumped; }
    private void OnDisable() { if (controller != null) controller.Jumped -= OnJumped; }

    private void OnJumped()
    {
        animator.SetTrigger(JumpHash);
    }

    private void Update()
    {
        Vector2 velocity = body.linearVelocity;
        float horizontalSpeed = Mathf.Abs(velocity.x);

        animator.SetFloat(SpeedHash, horizontalSpeed);
        animator.SetFloat(VelocityYHash, velocity.y);
        animator.SetBool(IsGroundedHash, controller.IsGrounded);

        // Legs speed up and slow down together with the real movement speed.
        float walkSpeed01 = horizontalSpeed / Mathf.Max(controller.MaxSpeed, 0.01f);
        animator.SetFloat(AnimSpeedHash, Mathf.Clamp(walkSpeed01, minWalkAnimSpeed, maxWalkAnimSpeed));

        // All sprites in the sheet face RIGHT, so we flip when facing left.
        spriteRenderer.flipX = !controller.FacingRight;
    }
}