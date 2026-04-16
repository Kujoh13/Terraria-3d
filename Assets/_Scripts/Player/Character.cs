using System;
using UnityEngine;

public class Character : MonoBehaviour
{
    [SerializeField]
    private Camera mainCamera;
    [SerializeField]
    private PlayerInput playerInput;
    [SerializeField]
    private PlayerMovement playerMovement;

    public static float interactionRayLength = 5;

    public LayerMask groundMask;

    public bool fly = false;

    public float maxDistance = 10f;
    public float pullSpeed = 15f;
    private bool isGrappling = false;
    private Vector3 grapplePoint;
    private LineRenderer lr;

    public World world;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
        playerInput = GetComponent<PlayerInput>();
        playerMovement = GetComponent<PlayerMovement>();
        world = FindFirstObjectByType<World>();
        lr = GetComponent<LineRenderer>();
    }

    private void Start()
    {
        playerInput.OnMouseLeftClick += HandleMouseLeftClick;
        playerInput.OnMouseRightClick += HandleMouseRightClick;
        playerInput.OnStartGrapple += HandleStartGrapple;
        playerInput.OnStopGrapple += HandleStopGrapple;
    }

    private void HandleMouseLeftClick()
    {
        InventoryManager.Instance.HandleLeftClick(mainCamera, world, groundMask, groundMask);
    }

    private void HandleMouseRightClick()
    {
        Ray playerRay = new Ray(mainCamera.transform.position, mainCamera.transform.forward);
        RaycastHit hit;
        if (Physics.Raycast(playerRay, out hit, interactionRayLength, groundMask))
        {
            if (ItemDataManager.itemToBlockDictionary.ContainsKey(InventoryManager.Instance.GetCurrentItemId()))
            {
                BlockType type = ItemDataManager.itemToBlockDictionary[InventoryManager.Instance.GetCurrentItemId()];
                world.PlaceBlock(hit, type);
                InventoryManager.Instance.PlaceBlock();
            }
        }
    }

    private void HandleFlyClick()
    {
        fly = !fly;
        Debug.Log("fly");
    }

    private void HandleStartGrapple()
    {
        Ray ray = new Ray(mainCamera.transform.position, mainCamera.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, groundMask))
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
}
