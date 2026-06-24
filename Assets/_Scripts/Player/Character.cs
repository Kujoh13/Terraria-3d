using NUnit.Framework.Interfaces;
using System;
using UnityEngine;

public class Character : MonoBehaviour
{
    public static Character Instance;
    public string playerName = "Player";
    [SerializeField]
    private Camera mainCamera;
    [SerializeField]
    private PlayerInput playerInput;
    [SerializeField]
    private PlayerMovement playerMovement;

    [SerializeField] private HeldItemManager heldItemManager;

    public static float interactionRayLength = 5;

    public LayerMask groundMask;

    public float grappleDistance = 10f;
    public float pullSpeed = 15f;
    private bool isGrappling = false;
    private Vector3 grapplePoint;
    private LineRenderer lr;
    public World world;

    private void Awake()
    {
        Instance = this;
        if (mainCamera == null)
            mainCamera = Camera.main;
        playerInput = GetComponent<PlayerInput>();
        playerMovement = GetComponent<PlayerMovement>();
        world = FindFirstObjectByType<World>();
        lr = GetComponent<LineRenderer>();

        if (heldItemManager == null)
            heldItemManager = GetComponentInChildren<HeldItemManager>();
    }

    private void Start()
    {
        playerInput.OnMouseLeftClick += HandleMouseLeftClick;
        playerInput.OnMouseRightClick += HandleMouseRightClick;
        playerInput.OnStartGrapple += HandleStartGrapple;
        playerInput.OnStopGrapple += HandleStopGrapple;
        PlayerUIManager.Instance.UpdatePlayer(this);
    }

    private void HandleMouseLeftClick()
    {
        PlayerUIManager.Instance.HandleLeftClick(mainCamera, world, groundMask);
    }

    private void HandleMouseRightClick()
    {
        PlayerUIManager.Instance.HandleRightClick(mainCamera, world, groundMask);
    }

    private void HandleStartGrapple()
    {
        Ray ray = new Ray(mainCamera.transform.position, mainCamera.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, grappleDistance, groundMask))
        {
            grapplePoint = hit.point;
            isGrappling = true;
            lr.positionCount = 2;

            ///stop wings
            playerMovement.StopWings();
        }
    }

    private void DrawRope()
    {
        lr.SetPosition(0, transform.position);
        lr.SetPosition(1, grapplePoint);
    }

    private void HandleStopGrapple()
    {
        isGrappling = false;
        playerMovement.StopHook();
        lr.positionCount = 0;
    }

    private void Update()
    {
        if (playerInput.IsGrappling == false)
        {
            playerMovement.HandleGravity(playerInput.IsJumping, playerInput.JumpPressedThisFrame);
            playerMovement.Walk(playerInput.MovementInput, playerInput.RunningPressed);
        }

        else
        {
            if (isGrappling)
            {
                playerMovement.HandleHook(grapplePoint - transform.position);
                DrawRope();
                if (playerInput.JumpPressedThisFrame)
                {
                    HandleStopGrapple();
                }
            }

        }
    }

    public void Knockback(Vector3 direction)
    {
        playerMovement.Knockback(direction);
    }

    public void SetItemInHand(Item item)
    {
        if (heldItemManager == null)
        {
            Debug.LogWarning("Character has no HeldItemManager assigned.");
            return;
        }

        heldItemManager.SetItemInHand(item);
    }
}
