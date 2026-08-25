using System;
using Unity.VisualScripting;
using UnityEditor.Rendering;
using UnityEngine;

public class PlayerCamera : MonoBehaviour
{
    [Header("Mouse Look")]
    [SerializeField]
    private float sensitivity = 300f;
    [SerializeField]
    private Transform playerBody;
    [SerializeField]
    private PlayerInput playerInput;

    [Header("Head Bob")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private Character character;

    [SerializeField] private float bobSpeed = 20f;
    [SerializeField] private float bobAmount = 0.1f;
    [SerializeField] private float runMultiplier = 1.4f;
    [SerializeField] private float smoothReturnSpeed = 10f;

    float verticalRotation = 0f;
    private Vector3 startLocalPos;
    private float bobTimer;
    private Vector3 velocity;

    private void Awake()
    {
        playerInput = GetComponentInParent<PlayerInput>();
        startLocalPos = transform.localPosition;
        Debug.Log("local" + startLocalPos);
    }

    private void Update()
    {
        if (PlayerUIManager.Instance.IsPlayerUIOn() == false)
        {
            HandleMouseLook();
        }
        HandleHeadBob();
    }
    
    private void HandleMouseLook()
    {
        float mouseX = playerInput.MousePosition.x * sensitivity * Time.deltaTime;
        float mouseY = playerInput.MousePosition.y * sensitivity * Time.deltaTime;

        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -90, 90);

        transform.localRotation = Quaternion.Euler(verticalRotation, 0, 0);
        playerBody.Rotate(Vector3.up * mouseX);
    }

    private void HandleHeadBob()
    {
        // Only bob while grounded.
        if (!playerMovement.IsGrounded)
        {
            ResetBob();
            return;
        }

        velocity = characterController.velocity;
        velocity.y = 0f;

        if (velocity.magnitude > 0.1f)
        {
            float speedMultiplier =
                playerInput.RunningPressed ? runMultiplier : 1f;

            bobTimer += Time.deltaTime * bobSpeed * speedMultiplier;

            float y = Mathf.Sin(bobTimer) * bobAmount;
            float x =
                Mathf.Cos(bobTimer * 0.5f) *
                bobAmount *
                0.5f;

            transform.localPosition =
                startLocalPos + new Vector3(x, y, 0f);
        }
        else
        {
            ResetBob();
        }
    }

    private void ResetBob()
    {
        bobTimer = 0f;
        transform.localPosition = Vector3.Lerp(transform.localPosition, startLocalPos, Time.deltaTime * smoothReturnSpeed);
    }
}
