using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerUIManager : MonoBehaviour
{
    public static PlayerUIManager Instance;

    [Header("References")]
    [SerializeField] private InventoryUIManager inventoryUIManager;
    [SerializeField] private StorageUIManager storageUIManager;
    [SerializeField] private CraftingInterface craftingInterface;
    [SerializeField] private EquipableUIManager equipableUIManager;
    [SerializeField] private PlayerVitalsUI playerVitalsUI;
    [SerializeField] private ProjectileManager projectileManager;
    [SerializeField] private MobSpawnManager mobSpawnManager;

    [SerializeField] private Image itemInHand;
    [SerializeField] private TextMeshProUGUI quantityInHand;

    [Header("Player UI Settings")]
    public float slotGap;
    public float slotSize;
    public float slotSpriteSize;

    [Header("Audio")]
    public AudioClip uiOpen;
    public AudioClip uiClose;
    public AudioClip itemClick;
    public AudioClip[] placeBlocks;

    [Header("Data in hand")]
    public SlotData dataInHand;

    private bool isPlayerUIOn = false;
    private Character player;
    private PlayerStats playerStats;
    private HeldItemManager heldItemManager;
    private Storage currentStorage;

    private void Awake()
    {
        itemInHand.gameObject.SetActive(false);
        Instance = this;
    }

    private void Start()
    {
        dataInHand = new SlotData();
        isPlayerUIOn = false;
        inventoryUIManager.ToggleInventoryUI(false);
        storageUIManager.gameObject.SetActive(false);
        equipableUIManager.gameObject.SetActive(false);
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            TogglePlayerUI();
        }

        if (itemInHand.gameObject.activeSelf)
        {
            itemInHand.transform.position = Input.mousePosition;
        }
    }

    public void OnSlotClicked(ItemSlot clickedSlot)
    {
        //Debug.Log("clicked a slot " + dataInHand.itemId + " " + dataInHand.itemQuantity);
        if (dataInHand == null || dataInHand.itemId == -1)
        {
            if (clickedSlot.GetData().itemId == -1) return;
            
            /// select a slot to hand
            dataInHand = clickedSlot.GetData();

            //Debug.Log("in hand empty now is " + dataInHand.itemId + " " + dataInHand.itemQuantity);

            UpdateItemInHand();
            clickedSlot.RemoveItem();

            //Debug.Log("in hand empty now is " + dataInHand.itemId + " " + dataInHand.itemQuantity);
        }
        else
        {
            //Debug.Log("in hand not empty");
            dataInHand = clickedSlot.SetSlot(dataInHand);

            if (dataInHand.itemId == -1)
            {
                itemInHand.sprite = null;
                itemInHand.gameObject.SetActive(false);
                quantityInHand.text = "";
            }
            else
            {
                UpdateItemInHand();
            }
        }
        inventoryUIManager.CheckCurrentItemClicked(clickedSlot);
        SoundManager.Instance.PlayUI(itemClick);
    }

    public bool ExtractFromSlot(ItemSlot slot)
    {
        if (dataInHand == null || dataInHand.itemId == -1)
        {
            dataInHand = new SlotData(slot.GetData().itemId, 1);
            UpdateItemInHand();
            SoundManager.Instance.PlayUI(itemClick);
            return true;
        }
        else
        {
            if (dataInHand.itemId != slot.GetData().itemId)
            {
                return false;
            }
            else
            {
                dataInHand.itemQuantity++;
                UpdateItemInHand();
                SoundManager.Instance.PlayUI(itemClick);
                return true;
            }
        }
    }

    public void CraftItem(CraftableItem craftableItem)
    {
        int itemId = craftableItem.itemId;
        if (dataInHand == null || dataInHand.itemId == -1)
        {
            dataInHand = new SlotData(itemId, 1);
            UpdateItemInHand();
            craftingInterface.CraftItem(itemId);
        }
        else
        {
            if (dataInHand.itemId == itemId)
            {
                dataInHand.itemQuantity++;
                UpdateItemInHand();
                craftingInterface.CraftItem(itemId);
            }
        }
    }

    public void EquipItem(InventorySlot inventorySlot)
    {
        equipableUIManager.EquipItem(inventorySlot);
        SoundManager.Instance.PlayUI(itemClick);
    }

    private void TogglePlayerUI()
    {
        isPlayerUIOn = !isPlayerUIOn;
        inventoryUIManager.ToggleInventoryUI(isPlayerUIOn);
        equipableUIManager.gameObject.SetActive(isPlayerUIOn);
        if (isPlayerUIOn)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            SoundManager.Instance.PlayUI(uiOpen);
        }
        else
        {
            SoundManager.Instance.PlayUI(uiClose);
            if (currentStorage != null && storageUIManager.gameObject.activeSelf == true)
            {
                CloseStorage();
            }
            craftingInterface.CloseCraftingInterface();
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
            if (dataInHand != null && dataInHand.itemId != -1 && dataInHand.itemQuantity > 0)
            {
                SlotData temp = inventoryUIManager.AddItem(dataInHand);
                dataInHand = new SlotData(0, 0);
                UpdateItemInHand();
                if (temp != null && dataInHand.itemId != -1 && dataInHand.itemQuantity > 0)
                {
                    ItemDropManager.Instance.CreateItemDrop(temp.itemId, temp.itemQuantity, player.transform.position);
                }
            }
        }
    }

    private void UpdateItemInHand()
    {
        itemInHand.sprite = ItemDataManager.GetSprite(dataInHand.itemId);
        quantityInHand.text = dataInHand.itemQuantity > 1 ? dataInHand.itemQuantity.ToString() : "";
        if (dataInHand.itemId == -1 || dataInHand.itemQuantity == 0)
            itemInHand.gameObject.SetActive(false);
        else
            itemInHand.gameObject.SetActive(true);
    }

    public void UpdatePlayer(Character player)
    {
        this.player = player;
        heldItemManager = player.GetComponentInChildren<HeldItemManager>();
        playerStats = player.GetComponent<PlayerStats>();
        inventoryUIManager.UpdatePlayer(player);
        craftingInterface.UpdatePlayer(player.transform);
        playerVitalsUI.UpdatePlayer(player.GetComponent<PlayerVitals>());
        mobSpawnManager.UpdatePlayer(player.transform);
        projectileManager.UpdatePlayer(player.transform);
    }

    public SlotData AddItemToInventory(SlotData slotData)
    {
        SoundManager.Instance.PlayUI(itemClick);
        return inventoryUIManager.AddItem(slotData);
    }

    public void RemoveItemFromInventory(SlotData slotData)
    {
        inventoryUIManager.RemoveItem(slotData);
    }

    public void RemoveItemFromStorage(SlotData slotData)
    {
        storageUIManager.RemoveItem(slotData);
    }

    public void LoadData()
    {
        PlayerSaveData playerSaveData = PlayerDataSaveSystem.Load(player.playerName);
        inventoryUIManager.LoadData(playerSaveData.slots);
        equipableUIManager.LoadArmorData(playerSaveData.armors);
        equipableUIManager.LoadAccessoryData(playerSaveData.accessories);
    }

    public void HandleLeftClick(Camera camera, World world, LayerMask groundMask)
    {
        if (isPlayerUIOn) return;

        int itemid = inventoryUIManager.GetCurrentItemId();
        Item item = ItemDataManager.GetItemData(itemid);

        if (item is WeaponItem weaponItem)
        {
            int ammunitionId = -1;

            // Check ammo before starting attack
            if (weaponItem.amunitionType != AmmunitionType.None)
            {
                ammunitionId = inventoryUIManager.HasAmmoOfType(weaponItem.amunitionType);

                if (ammunitionId == -1)
                    return;
            }

            bool attackStarted = heldItemManager.TryAttack(weaponItem, () =>
            {
                // Weapon action: melee / ranged / magic / etc.
                if (weaponItem.amunitionType != AmmunitionType.None)
                {
                    inventoryUIManager.RemoveItem(new SlotData(ammunitionId, 1));

                    weaponItem.weaponBehaviour.Use(
                        weaponItem,
                        playerStats,
                        camera,
                        groundMask,
                        projectileManager,
                        ammunitionId
                    );
                }
                else
                {
                    weaponItem.weaponBehaviour.Use(
                        weaponItem,
                        playerStats,
                        camera,
                        groundMask,
                        projectileManager
                    );
                }

                // Tool action: mine block during the same swing
                if (item is ToolItem toolItem)
                {
                    toolItem.toolBehaviour.Use(
                        toolItem.range,
                        toolItem.power,
                        camera,
                        groundMask,
                        world
                    );
                }
            });

            if (!attackStarted)
                return;
        }
        else if (item is ConsumableItem consumableItem)
        {
            // Use consumable later
        }
    }

    public void HandleRightClick(Camera camera, World world, LayerMask groundMask)
    {
        if (isPlayerUIOn) return;
        Ray playerRay = new Ray(camera.transform.position, camera.transform.forward);
        RaycastHit hit;
        int itemId = inventoryUIManager.GetCurrentItemId();
        Item item = ItemDataManager.GetItemData(itemId);
        if (Physics.Raycast(playerRay, out hit, player.interactionRayLength, groundMask))
        {
            if (hit.collider.GetComponent<Storage>() != null)
            {
                if (isPlayerUIOn == false)
                {
                    currentStorage = hit.collider.GetComponent<Storage>();
                    OpenStorage();
                }
            }
            else if (ItemDataManager.itemToBlockDictionary.ContainsKey(itemId))
            {
                BlockType type = ItemDataManager.itemToBlockDictionary[itemId];
                bool isStorage = (item is StorageItem);
                world.PlaceBlock(hit, type, isStorage);
                inventoryUIManager.PlaceBlock();
                SoundManager.Instance.PlayRandomAtPosition(placeBlocks, hit.point);
            }
        }
    }

    public SlotData[] GetAllInventoryData()
    {
        return inventoryUIManager.GetAllData();
    }

    public SlotData[] GetAllStorageData()
    {
        return storageUIManager.GetAllData();
    }

    public bool IsPlayerUIOn()
    {
        return isPlayerUIOn;
    }

    public bool IsStorageOn()
    {
        return storageUIManager.gameObject.activeSelf;
    }

    public void OpenStorage()
    {
        storageUIManager.gameObject.SetActive(true);
        Vector3Int localPosition = currentStorage.worldPosition - currentStorage.chunkData.worldPosition;
        var temp = currentStorage.chunkData.chunkEntityData.GetDataByPosition(localPosition);
        storageUIManager.SetStorageSlots(temp);
        TogglePlayerUI();
    }

    public void CloseStorage()
    {
        storageUIManager.gameObject.SetActive(false);
        Vector3Int localPos = currentStorage.worldPosition - currentStorage.chunkData.worldPosition;
        currentStorage.chunkData.chunkEntityData.SetDataByPosition(GetAllStorageData(), localPos);
        currentStorage.chunkData.modifiedByPlayer = true;
        currentStorage = null;
    }

    public int GetStorageSize()
    {
        return storageUIManager.GetStorageSize();
    }

    public void SaveData()
    {
        PlayerSaveData playerSaveData = new PlayerSaveData();
        playerSaveData.slots = GetAllInventoryData();
        playerSaveData.armors = equipableUIManager.GetArmorData();
        playerSaveData.accessories = equipableUIManager.GetAccessoryData();
        PlayerDataSaveSystem.Save(player.playerName, playerSaveData);
    }
}
