using UnityEngine;

[CreateAssetMenu(fileName = "PlayerData", menuName = "Scriptable Objects/PlayerData")]
public class PlayerData : ScriptableObject
{
    public float maxSpeed;
    public float acceleration;
    public float deceleration;
    public float detectionRadius;
    public LayerMask groundMask;
    public float jumpForce;
    public float wallJumpForce;
    public float wallRayLength;
    public float afterWallJumpTime = 0.5f;
    public float wallSlideSpeed = 2f;
    public float wallCoyoteTime = 0.2f;

    [Header("Salto por niveles (jumpForce = nivel 3 / máximo)")]
    [Range(0.1f, 1f)] public float jumpLowMult = 0.55f;     // toque rápido
    [Range(0.1f, 1f)] public float jumpMediumMult = 0.8f;   // pulsación media
    public float jumpMediumHoldTime = 0.08f;                // segundos para llegar al nivel 2
    public float jumpHighHoldTime = 0.16f;                  // segundos para llegar al nivel 3

    [Header("Coyote jump")]
    [Range(0.1f, 0.2f)] public float coyoteTime = 0.15f;
}


