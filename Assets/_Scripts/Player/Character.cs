using UnityEngine;

public class Character : MonoBehaviour
{
    public static Character Instance;

    [Header("Stats")]
    public string playerName = "Player";
    public float interactionRayLength = 5;
    public LayerMask groundMask;

    [Header("Reference")]
    [SerializeField]
    private Camera mainCamera;

    public PlayerInput playerInput;

    [SerializeField] 
    private HeldItemManager heldItemManager;
    public World world;
    

    private void Awake()
    {
        Instance = this;
        if (mainCamera == null)
            mainCamera = Camera.main;
        playerInput = GetComponent<PlayerInput>();
        world = FindFirstObjectByType<World>();

        if (heldItemManager == null)
            heldItemManager = GetComponentInChildren<HeldItemManager>();
    }

    private void Start()
    {
        playerInput.OnMouseLeftClick += HandleMouseLeftClick;
        playerInput.OnMouseRightClick += HandleMouseRightClick;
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
