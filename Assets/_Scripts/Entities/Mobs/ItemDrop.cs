using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody))]
public class ItemDrop : MonoBehaviour
{
    public int itemId;
    public int amount = 1;
    public ItemDropSettings settings;

    private float moveSpeed;

    private float mergeTimer;
    private int maxStack;

    private Transform player;
    private SpriteRenderer spriteRenderer;

    private float spawnTime;
    private bool isFollowing = false;
    private Rigidbody rb;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody>();
    }

    public void Init(int itemId, int amount, Vector3 position)
    {
        this.itemId = itemId;
        this.amount = amount;
        transform.position = position;
        isFollowing = false;

        spawnTime = Time.time;

        SetupVisual();
        maxStack = ItemDataManager.GetMaxStack(itemId);

        rb.useGravity = true;
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
       
        // small pop force
        rb.AddForce(new Vector3(
            Random.Range(-0.5f, 0.5f),
            2f,
            Random.Range(-0.5f, 0.5f)
        ), ForceMode.Impulse);
        moveSpeed = settings.moveSpeed;
    }

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
    }

    void Update()
    {
        Animate();

        HandlePickup();
        HandleMerge();
    }

    #region Visual

    void SetupVisual()
    {
        Sprite sprite = ItemDataManager.GetSprite(itemId);
        if (sprite == null) return;

        spriteRenderer.sprite = sprite;
    }

    void Animate()
    {
        transform.Rotate(Vector3.up * settings.rotateSpeed * Time.deltaTime);

        //float yOffset = Mathf.Sin(Time.time * settings.floatSpeed) * settings.floatAmplitude;
        //transform.position += new Vector3(0, yOffset * Time.deltaTime, 0);
    }

    #endregion

    #region Pickup

    void HandlePickup()
    {
        if (Time.time - spawnTime < settings.dropTime) return;
        float distance = Vector3.Distance(transform.position, player.position);

        if (distance < settings.pickupRange)
        {
            isFollowing = true;
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        if (isFollowing)
        {
            Vector3 dir = (player.position - transform.position).normalized;
            transform.position += dir * moveSpeed * Time.deltaTime;
            moveSpeed += Time.deltaTime * 10f;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log($"Add item id {itemId} amount {amount} to inventory");
            SlotData remain = PlayerUIManager.Instance.AddItemToInventory(new SlotData(itemId, amount));
            if (remain == null || remain.itemId == -1 || remain.itemQuantity == 0)
            {
                ItemDropManager.Instance.RemoveItemDrop(this);
            }
            else
            {
                itemId = remain.itemId;
                amount = remain.itemQuantity;
            }
        }
    }

    #endregion

    #region Stacking

    void HandleMerge()
    {
        if (Time.time - spawnTime < settings.dropTime) return;

        mergeTimer += Time.deltaTime;
        if (mergeTimer < settings.mergeInterval) return;

        mergeTimer = 0f;

        Collider[] hits = Physics.OverlapSphere(transform.position, settings.mergeRadius);

        foreach (var hit in hits)
        {
            ItemDrop other = hit.GetComponent<ItemDrop>();

            if (other == null || other == this) continue;
            if (other.itemId != itemId) continue;
            if (other == this) continue;
            if (other.gameObject.activeSelf == false) continue;

            if (GetInstanceID() < other.GetInstanceID())
            {
                int space = maxStack - amount;
                if (space <= 0) return;

                int transfer = Mathf.Min(space, other.amount);

                amount += transfer;
                other.amount -= transfer;

                if (other.amount <= 0)
                {
                    ItemDropManager.Instance.RemoveItemDrop(other);
                }
            }
        }
    }

    #endregion

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;

        BoxCollider col = GetComponent<BoxCollider>();
        if (col == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(col.center, col.size);
    }
}