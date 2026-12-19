using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class BasePlayer : MonoBehaviour
{
    // -- COMPONENTS
    public Rigidbody2D rb { get; set; }
    public PlayerData data;

    [SerializeField] private Transform groundChecker;

    // -- STATE
    public bool isGround { get; private set; }
    public float speedMult { get; set; }
    private bool isTouchingWall;
    private int wallSide;  // -1 = pared a la izquierda, 1 = pared a la derecha
    private bool isWallSliding;
    private bool canMoveOnAir = true;
    private bool isFacingRight = true;
    private float wallCoyoteCounter;
    public bool CanPlay { get; set; } = true;

    // -- SALTO
    private const float JumpLockTime = 0.1f;   // evita re-saltar / refrescar coyote justo tras despegar
    private float groundCoyoteCounter;
    private float jumpLockTimer;
    private bool jumpHeld;
    private bool isJumpCharging;
    private float jumpHoldTimer;
    private int jumpLevel;                      // 1, 2 o 3

    // -- INPUT
    public Vector2 PlayerMove { get; set; }

    public AudioClip JumpAudio;

    private Animator animator;

    private bool InputBlocked =>
        !CanPlay
        || CinematicManager.DialogueActive
        || (PauseManager.Instance != null && PauseManager.Instance.IsPaused);

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        speedMult = 1;
    }

    void Update()
    {
        animator.SetBool("isAereal", !isGround);
    }

    void FixedUpdate()
    {
        if (SceneManager.GetActiveScene().name == "FinalScene")
        {
            return;
        }
        GroundDetector();
        WallDetector();
        HandleWallSlide();
        UpdateGroundCoyote();
        HandleJumpCharge();

        if (canMoveOnAir)
            CalculateMoveSpeed(PlayerMove);
    }

    // ---------------- INPUT ----------------

    public void OnMove(InputAction.CallbackContext context)
    {
        PlayerMove = context.ReadValue<Vector2>();

        if (PlayerMove.x > 0.05f)
        {
            isFacingRight = true;
            transform.localScale = new Vector2(1, 1);
        }
        else if (PlayerMove.x < -0.05f)
        {
            isFacingRight = false;
            transform.localScale = new Vector2(-1, 1);
        }
        animator.SetBool("isWalking", Mathf.Abs(PlayerMove.x) > 0.05f);
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        // Soltar la barra: solo corta la carga del salto. NUNCA salta.
        if (context.canceled)
        {
            jumpHeld = false;
            return;
        }

        // 'performed' llega a la vez que 'started': se ignora para no saltar dos veces
        if (!context.started) return;

        if (GameManager.Instance != null && GameManager.Instance.isTransitioning)
        {
            GameManager.Instance.SkipBetweenScenes();
            return;
        }
        if (InputBlocked) return;

        jumpHeld = true;

        if (groundCoyoteCounter > 0f)          // suelo o coyote jump
        {
            Jump();
        }
        else if (wallCoyoteCounter > 0f)
        {
            WallJump();
        }
        else
        {
            animator.SetBool("isAereal", true);
        }
    }

    public void OnPause(InputAction.CallbackContext context)
    {
        if (!context.started) return;
        if (GameManager.Instance != null && GameManager.Instance.isTransitioning) return;
        if (CinematicManager.DialogueActive) return;

        if (UIManager.Instance != null)
        {
            if (UIManager.Instance.isRebinding) return;
            if (UIManager.Instance.m_isOpen)
            {
                UIManager.Instance.OnMenuButton();   // cierra el panel de controles
                return;
            }
        }

        jumpHeld = false;
        if (PauseManager.Instance != null) PauseManager.Instance.TogglePause();
    }

    // ---------------- DETECCIÓN ----------------

    private void GroundDetector()
    {
        isGround = Physics2D.OverlapCircle(groundChecker.position, data.detectionRadius, data.groundMask);
    }

    private void UpdateGroundCoyote()
    {
        if (jumpLockTimer > 0f) jumpLockTimer -= Time.fixedDeltaTime;

        if (isGround && jumpLockTimer <= 0f)
            groundCoyoteCounter = data.coyoteTime;
        else
            groundCoyoteCounter -= Time.fixedDeltaTime;
    }

    private void WallDetector()
    {
        Vector2 origin = transform.position;

        RaycastHit2D hitRight = Physics2D.Raycast(origin, Vector2.right, data.wallRayLength, data.groundMask);
        RaycastHit2D hitLeft = Physics2D.Raycast(origin, Vector2.left, data.wallRayLength, data.groundMask);

        Debug.DrawRay(origin, Vector2.right * data.wallRayLength, hitRight ? Color.green : Color.red);
        Debug.DrawRay(origin, Vector2.left * data.wallRayLength, hitLeft ? Color.green : Color.red);

        if (hitRight) wallSide = 1;
        else if (hitLeft) wallSide = -1;
        else wallSide = 0;

        isTouchingWall = wallSide != 0 && !isGround;

        if (isTouchingWall)
            wallCoyoteCounter = data.wallCoyoteTime;
        else
            wallCoyoteCounter -= Time.fixedDeltaTime;
    }

    // ---------------- MOVIMIENTO ----------------

    private void CalculateMoveSpeed(Vector2 playerInput)
    {
        float targetSpeed = playerInput.x * data.maxSpeed * speedMult;
        float speedDif = targetSpeed - rb.linearVelocity.x;
        float accelRate = (Mathf.Abs(targetSpeed) > 0.01f) ? data.acceleration : data.deceleration;
        float movement = speedDif * accelRate;
        rb.AddForce(movement * Vector2.right);
    }

    private void HandleWallSlide()
    {
        bool pushingTowardsWall = Mathf.Sign(PlayerMove.x) == wallSide && Mathf.Abs(PlayerMove.x) > 0.05f;
        isWallSliding = isTouchingWall && rb.linearVelocity.y < 0 && pushingTowardsWall;

        if (isWallSliding)
        {
            float clampedY = Mathf.Max(rb.linearVelocity.y, -data.wallSlideSpeed);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, clampedY);
        }
    }

    // ---------------- SALTO ----------------

    // Impulso -> velocidad (v = impulso / masa): es inmediato, así podemos leer rb.linearVelocity.y al instante
    private void AddJumpVelocity(float force)
    {
        rb.linearVelocity += Vector2.up * (force / rb.mass);
    }

    private void Jump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        AddJumpVelocity(data.jumpForce * data.jumpLowMult);   // nivel 1 inmediato

        jumpLevel = 1;
        jumpHoldTimer = 0f;
        isJumpCharging = jumpHeld;

        groundCoyoteCounter = 0f;
        jumpLockTimer = JumpLockTime;

        animator.SetBool("isAereal", false);
        AudioManager.Instance.PlaySFX(JumpAudio);
    }

    // Mientras sigas pulsando y subiendo, sube de nivel 1 -> 2 -> 3
    private void HandleJumpCharge()
    {
        if (!isJumpCharging) return;

        if (!jumpHeld || rb.linearVelocity.y <= 0f)
        {
            isJumpCharging = false;
            return;
        }

        jumpHoldTimer += Time.fixedDeltaTime;

        if (jumpLevel < 2 && jumpHoldTimer >= data.jumpMediumHoldTime)
        {
            jumpLevel = 2;
            AddJumpVelocity(data.jumpForce * (data.jumpMediumMult - data.jumpLowMult));
        }
        if (jumpLevel < 3 && jumpHoldTimer >= data.jumpHighHoldTime)
        {
            jumpLevel = 3;
            AddJumpVelocity(data.jumpForce * (1f - data.jumpMediumMult));
            isJumpCharging = false;
        }
    }

    private void WallJump()
    {
        float jumpDir = -wallSide;
        if (wallSide == 0) jumpDir = isFacingRight ? -1f : 1f;

        wallCoyoteCounter = 0f;
        isJumpCharging = false;          // el walljump es de fuerza fija
        groundCoyoteCounter = 0f;

        rb.linearVelocity = Vector2.zero;
        rb.AddForce(new Vector2(data.wallJumpForce * jumpDir, data.jumpForce), ForceMode2D.Impulse);
        AudioManager.Instance.PlaySFX(JumpAudio);

        StopAllCoroutines();
        StartCoroutine(WallJumpRoutine());
    }

    private IEnumerator WallJumpRoutine()
    {
        canMoveOnAir = false;
        yield return new WaitForSeconds(data.afterWallJumpTime);
        canMoveOnAir = true;
    }
}