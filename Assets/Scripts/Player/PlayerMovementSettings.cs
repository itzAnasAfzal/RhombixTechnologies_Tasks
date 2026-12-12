using UnityEngine;

/// <summary>
/// All tweakable movement numbers live in this asset instead of the script.
/// Bonus: values you change while the game is running are KEPT when you stop Play mode.
/// Create it via: Assets > Create > 2D Platformer > Player Movement Settings
/// </summary>
[CreateAssetMenu(fileName = "PlayerMovementSettings", menuName = "2D Platformer/Player Movement Settings")]
public class PlayerMovementSettings : ScriptableObject
{
    [Header("Run")]
    [Min(0f)] public float maxSpeed = 8f;
    [Min(0f)] public float groundAcceleration = 70f;
    [Min(0f)] public float groundDeceleration = 90f;
    [Tooltip("Multiplier on acceleration/deceleration while in the air. 1 = same as ground, 0 = no air control.")]
    [Range(0f, 1f)] public float airControl = 0.65f;

    [Header("Jump")]
    [Min(0f)] public float jumpVelocity = 14f;
    [Tooltip("Grace time after leaving a ledge during which you can still jump.")]
    [Min(0f)] public float coyoteTime = 0.1f;
    [Tooltip("An early jump press is remembered for this long and fires on landing.")]
    [Min(0f)] public float jumpBufferTime = 0.1f;
    [Tooltip("Upward speed is multiplied by this when you release jump early. 1 = no cut.")]
    [Range(0f, 1f)] public float jumpCutMultiplier = 0.5f;

    [Header("Gravity")]
    [Min(0f)] public float riseGravityScale = 3f;
    [Tooltip("Higher than rise gravity = snappy, less floaty falls.")]
    [Min(0f)] public float fallGravityScale = 4.5f;
    [Min(0f)] public float maxFallSpeed = 25f;

    [Header("Ground Check")]
    public Vector2 groundCheckSize = new Vector2(0.4f, 0.1f);
    public LayerMask groundLayer;
}