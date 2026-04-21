using TMPro;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public enum AirControlState
    {
        Normal,
        Wings,
        Hook
    }

    public AirControlState airState = AirControlState.Normal;

    [SerializeField]
    private CharacterController controller;

    [SerializeField]
    private float playerSpeed = 5.0f, playerRunSpeed = 8;

    [SerializeField]
    private float jumpHeight = 2.0f;

    [SerializeField]
    private float gravityValue = -9.81f;

    [SerializeField]
    private float pullSpeed = 15f;

    [SerializeField]
    private float knockbackForce = 10f;

    [SerializeField]
    private float upwardForce = 10f;

    private Vector3 playerVelocity;

    [Header("Grounded check parameters:")]
    [SerializeField]
    private LayerMask groundMask;
    [SerializeField]
    private float rayDistance = 1;
    [field: SerializeField]
    public bool IsGrounded {  get; private set; }

    [Header("Wings")]
    [SerializeField]
    private bool wingsEnabled = true;
    [SerializeField]
    private float wingsLiftForce = 20f;
    [SerializeField]
    private float maxFlightTime = 1.8f;

    private float flightTime = 0f;
    private bool hasJumped;
    private bool wingsActive;


    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Start()
    {
        flightTime = maxFlightTime;
    }

    private Vector3 GetMovementDirection(Vector3 movementInput)
    {
        return transform.right * movementInput.x + transform.forward * movementInput.z;
    }

    public void Walk(Vector3 movementInput, bool runningInput)
    {
        Vector3 movementDirection = GetMovementDirection(movementInput);
        float speed = runningInput ? playerRunSpeed : playerSpeed;
        controller.Move(speed * Time.deltaTime * movementDirection);
    }

    public void HandleGravity(bool jumpHeld, bool jumpPressedThisFrame)
    {
        if (controller.isGrounded && playerVelocity.y < 0)
            playerVelocity.y = 0f;

        ApplyGravityForce();

        ApplyAirDrag();

        HandleJumpAndWings(jumpHeld, jumpPressedThisFrame);

        controller.Move(playerVelocity * Time.deltaTime);
    }

    public void AddJumpForce()
    {
        playerVelocity.y = jumpHeight;
        Debug.Log("jump");
    }

    public void Knockback(Vector3 direction)
    {
        direction.y = 0f;
        direction.Normalize();
        playerVelocity.y = 0f;
        playerVelocity += direction * knockbackForce + Vector3.up * upwardForce;
    }

    private void ApplyGravityForce()
    {
        playerVelocity.y += gravityValue * Time.deltaTime;
        playerVelocity.y = Mathf.Clamp(playerVelocity.y, gravityValue, 10f);
        ///10: max value up
    }

    private void ApplyAirDrag()
    {
        if (airState != AirControlState.Hook)
        {
            playerVelocity.x *= 0.98f;
            playerVelocity.z *= 0.98f;
        }
    }

    public void HandleHook(Vector3 direction)
    {
        airState = AirControlState.Hook;

        Vector3 hookDir = direction.normalized;

        controller.Move(hookDir * pullSpeed * Time.deltaTime);
    }

    public void StopHook()
    {
        airState = AirControlState.Normal;
    }

    public void HandleJumpAndWings(bool isJumpHeld, bool jumpPressedThisFrame)
    {

        if (jumpPressedThisFrame && IsGrounded)
        {
            AddJumpForce();
            hasJumped = true;
            return;
        }

        // SECOND press (mid-air)
        if (wingsEnabled && jumpPressedThisFrame && !IsGrounded && hasJumped)
        {
            wingsActive = true;
        }

        // Wing lift (while holding jump)
        if (wingsActive && isJumpHeld && flightTime > 0f)
        {
            playerVelocity.y += wingsLiftForce * Time.deltaTime;
            flightTime -= Time.deltaTime;
        }

    }

    public void StopWings()
    {
        wingsActive = false;
        airState = AirControlState.Hook;
    }

    private void Update()
    {
        IsGrounded = Physics.Raycast(transform.position, Vector3.down, rayDistance, groundMask);
        if (IsGrounded)
        {
            airState = AirControlState.Normal;
            wingsActive = false;
            hasJumped = false;         
            flightTime = maxFlightTime;
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawRay(transform.position, Vector3.down * rayDistance);
    }
}
