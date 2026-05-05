using System;
using System.Collections;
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

    [SerializeField] private Transform characterHand;
    [SerializeField] private float switchDuration = 0.15f;
    [SerializeField] private Vector3 hiddenOffset = new Vector3(0, -0.3f, 0);

    public static float interactionRayLength = 5;

    public LayerMask groundMask;

    public float grappleDistance = 10f;
    public float craftingStationRange = 15f;
    public float pullSpeed = 15f;
    private bool isGrappling = false;
    private Vector3 grapplePoint;
    private LineRenderer lr;

    private float atttackCoolDown = 0;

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
    }

    private void Start()
    {
        playerInput.OnMouseLeftClick += HandleMouseLeftClick;
        playerInput.OnMouseRightClick += HandleMouseRightClick;
        playerInput.OnStartGrapple += HandleStartGrapple;
        playerInput.OnStopGrapple += HandleStopGrapple;
        InventoryManager.Instance.UpdatePlayer(this);
        CraftingInterface.Instance.UpdatePlayer(this);
    }

    private void HandleMouseLeftClick()
    {
        InventoryManager.Instance.HandleLeftClick(mainCamera, world, groundMask, groundMask);
    }

    private void HandleMouseRightClick()
    {
        InventoryManager.Instance.HandleRightClick(mainCamera, world, groundMask);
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
        if (atttackCoolDown > 0)
        {
            atttackCoolDown -= Time.deltaTime;
        }
    }

    public bool CanAttack(float cooldown)
    {
        if (atttackCoolDown > 0) return false;
        else
        {
            //atttackCoolDown = cooldown;
            return true;
        }
    }

    public void Knockback(Vector3 direction)
    {
        playerMovement.Knockback(direction);
    }

    private Coroutine switchRoutine;
    private bool isSwitching;

    public void SetObjectInHand(GameObject obj)
    {
        if (switchRoutine != null)
            StopCoroutine(switchRoutine);

        switchRoutine = StartCoroutine(SwitchRoutine(obj));
    }

    private IEnumerator SwitchRoutine(GameObject newObjPrefab)
    {
        isSwitching = true;

        Transform current = characterHand.childCount > 0 ? characterHand.GetChild(0) : null;

        // Step 1: Move current item DOWN (only if it's not already down)
        if (current != null)
        {
            yield return MoveLocal(current, hiddenOffset, switchDuration);
            Destroy(current.gameObject);
        }

        // Step 2: If null stop here (no raise up)
        if (newObjPrefab == null)
        {
            isSwitching = false;
            yield break;
        }

        // Step 3: Spawn new item ALREADY DOWN
        GameObject newObj = Instantiate(newObjPrefab, characterHand);
        newObj.transform.localPosition = hiddenOffset;
        newObj.transform.localRotation = Quaternion.identity;

        // Step 4: Raise up ONLY if not interrupted
        yield return MoveLocal(newObj.transform, Vector3.zero, switchDuration);

        isSwitching = false;
    }

    private IEnumerator MoveLocal(Transform target, Vector3 targetPos, float duration)
    {
        Vector3 start = target.localPosition;
        float time = 0f;

        while (time < duration)
        {
            // If target got destroyed mid-animation, stop
            if (target == null)
                yield break;

            time += Time.deltaTime;
            float t = time / duration;
            t = Mathf.SmoothStep(0, 1, t);

            target.localPosition = Vector3.Lerp(start, targetPos, t);
            yield return null;
        }

        if (target != null)
            target.localPosition = targetPos;
    }
}
