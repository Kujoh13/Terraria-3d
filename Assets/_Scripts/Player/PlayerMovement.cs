using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Basic Stats")]
    [SerializeField] private float jumpVelocity = 7f;
    [SerializeField] private float gravityValue = -9.81f;
    [SerializeField] private float groundedVerticalVelocity = -2f;
    [SerializeField] private float maxFallSpeed = 30f;
    [SerializeField] private float knockbackForce = 3f;
    [SerializeField] private float upwardKnockbackForce = 10f;
    [SerializeField] private float knockbackRecovery = 15f;
    [SerializeField] private bool bootsEnabled = true;

    [Header("References")]
    [SerializeField] private CharacterController controller;
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private PlayerStats playerStats;

    [Header("Grounded Check Parameters")]
    [SerializeField] private LayerMask groundMask;
    [SerializeField] private float rayDistance = 1f;
    [field: SerializeField] public bool IsGrounded { get; private set; }

    [Header("Wings")]
    [SerializeField] private bool wingsEnabled = true;
    [SerializeField] private float wingsVerticalSpeed = 20f;
    [SerializeField] private float wingsHorizontalSpeed = 5f;
    [SerializeField] private float maxFlightTime = 1.8f;

    private float flightTime;
    private float verticalVelocity;
    private bool hasJumped;
    private bool wingsActive;

    private Vector3 horizontalVelocity;
    private Vector3 knockbackVelocity;

    private void Awake()
    {
        if (controller == null)
            controller = GetComponent<CharacterController>();

        if (playerInput == null)
            playerInput = GetComponent<PlayerInput>();
    }

    private void Start()
    {
        flightTime = maxFlightTime;
    }

    private void Update()
    {
        IsGrounded = Physics.Raycast(transform.position, Vector3.down, rayDistance, groundMask);

        if (IsGrounded)
        {
            hasJumped = false;
            wingsActive = false;
            flightTime = maxFlightTime;
        }

        HandleHorizontalMovement();
        HandleVerticalMovement();

        Vector3 finalVelocity = horizontalVelocity + Vector3.up * verticalVelocity + knockbackVelocity;

        // One CharacterController.Move call per frame.
        CollisionFlags collisionFlags = controller.Move(finalVelocity * Time.deltaTime);

        ResolveVerticalCollisions(collisionFlags);
        RecoverKnockback();
    }

    private Vector3 GetMovementDirection(Vector3 movementInput)
    {
        Vector3 direction = transform.right * movementInput.x + transform.forward * movementInput.z;

        // Prevent diagonal movement from being faster.
        if (direction.sqrMagnitude > 1f)
            direction.Normalize();

        return direction;
    }

    public void HandleHorizontalMovement()
    {
        Vector3 movementDirection = GetMovementDirection(playerInput.MovementInput);

        float speed;

        if (IsGrounded)
        {
            speed = playerInput.RunningPressed && bootsEnabled ? playerStats.GetRunSpeed() : playerStats.GetWalkSpeed();
        }
        else
        {
            speed = wingsEnabled ? wingsHorizontalSpeed : playerStats.GetRunSpeed();
        }

        horizontalVelocity = movementDirection * speed;
    }

    public void HandleVerticalMovement()
    {
        if (IsGrounded && verticalVelocity < 0f)
            verticalVelocity = groundedVerticalVelocity;

        verticalVelocity += gravityValue * Time.deltaTime;

        HandleJumpAndWings();

        verticalVelocity = Mathf.Max(
            verticalVelocity,
            -maxFallSpeed
        );
    }

    public void HandleJumpAndWings()
    {
        bool jumpStartThisFrame = playerInput.JumpStartThisFrame;
        bool jumpPressedThisFrame = playerInput.JumpPressedThisFrame;

        // Normal jump.
        if (jumpStartThisFrame && IsGrounded)
        {
            verticalVelocity = jumpVelocity;
            hasJumped = true;
            wingsActive = false;
            return;
        }

        // Press jump again in the air after a normal jump to start wings.
        if (wingsEnabled && jumpStartThisFrame && !IsGrounded && hasJumped)
        {
            wingsActive = true;
        }

        if (wingsActive && jumpPressedThisFrame && flightTime > 0f)
        {
            verticalVelocity = Mathf.MoveTowards(verticalVelocity, wingsVerticalSpeed, wingsVerticalSpeed * Time.deltaTime);

            flightTime -= Time.deltaTime;
        }

        if (!jumpPressedThisFrame || flightTime <= 0f)
            wingsActive = false;
    }

    public void Knockback(Vector3 direction)
    {
        direction.y = 0f;

        if (direction.sqrMagnitude > 0f)
            direction.Normalize();

        verticalVelocity = 0f;

        knockbackVelocity += direction * knockbackForce + Vector3.up * upwardKnockbackForce;
    }

    private void RecoverKnockback()
    {
        knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, knockbackRecovery * Time.deltaTime);
    }

    private void ResolveVerticalCollisions(CollisionFlags collisionFlags)
    {
        if ((collisionFlags & CollisionFlags.Above) != 0)
        {
            if (verticalVelocity > 0f)
                verticalVelocity = 0f;

            if (knockbackVelocity.y > 0f)
                knockbackVelocity.y = 0f;
        }

        if ((collisionFlags & CollisionFlags.Below) != 0)
        {
            if (verticalVelocity < 0f)
                verticalVelocity = groundedVerticalVelocity;

            if (knockbackVelocity.y < 0f)
                knockbackVelocity.y = 0f;
        }
    }

    public void UpdateWings(float flightTime, float verticalSpeed, float horizontalSpeed)
    {
        maxFlightTime = flightTime;
        wingsVerticalSpeed = verticalSpeed;
        wingsHorizontalSpeed = horizontalSpeed;

        this.flightTime = Mathf.Min(this.flightTime, maxFlightTime);
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawRay(transform.position, Vector3.down * rayDistance);
    }
}
