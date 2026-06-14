using TMPro;
using UnityEngine;
using UnityEngine.SocialPlatforms;
using UnityEngine.UI;

public class PlayerUIManager : MonoBehaviour
{
    public static PlayerUIManager Instance;

    public float slotGap;
    public float slotSize;
    public float slotSpriteSize;

    [SerializeField] private InventoryUIManager inventoryUIManager;
    [SerializeField] private StorageUIManager storageUIManager;
    [SerializeField] private CraftingInterface craftingInterface;
    [SerializeField] private EquipableUIManager equipableUIManager;

    [SerializeField] private Image itemInHand;
    [SerializeField] private TextMeshProUGUI quantityInHand;
    
    public SlotData dataInHand;

    private bool isPlayerUIOn = false;
    private Character player;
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
    }

    public bool ExtractFromSlot(ItemSlot slot)
    {
        if (dataInHand == null || dataInHand.itemId == -1)
        {
            dataInHand = new SlotData(slot.GetData().itemId, 1);
            UpdateItemInHand();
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
        }
        else
        {
            if (currentStorage != null && storageUIManager.gameObject.activeSelf == true)
            {
                CloseStorage();
            }
            craftingInterface.CloseCraftingInterface();
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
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
        inventoryUIManager.UpdatePlayer(player);
        craftingInterface.UpdatePlayer(player);
    }

    public void AddItemToInventory(SlotData slotData)
    {
        inventoryUIManager.AddItem(slotData);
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

    public void HandleLeftClick(Camera camera, World world, LayerMask groundMask, LayerMask entityMask)
    {
        if (isPlayerUIOn) return;
        float range = Character.interactionRayLength;
        int itemid = inventoryUIManager.GetCurrentItemId();

        Item itemData = ItemDataManager.GetItemData(itemid); 
        if (itemData is WeaponItem weaponData)
        {
            if (player.CanAttack(weaponData.attackSpeed))
            {
                range = weaponData.range;
                int damage = weaponData.damage;
                int critChance = weaponData.critChance;
                weaponData.weaponBehaviour.Use(damage, critChance, range, camera, groundMask, world, weaponData.projectileId);
            }
        }
        else if (itemData is ToolItem toolData)
        {
            if (player.CanAttack(toolData.attackSpeed))
            {
                range = toolData.range;
                int power = toolData.power;
                toolData.toolBehaviour.Use(range, power, camera, groundMask, world);
            }
        }  
    }

    public void HandleRightClick(Camera camera, World world, LayerMask groundMask)
    {
        if (isPlayerUIOn) return;
        Ray playerRay = new Ray(camera.transform.position, camera.transform.forward);
        RaycastHit hit;
        int itemId = inventoryUIManager.GetCurrentItemId();
        Item item = ItemDataManager.GetItemData(itemId);
        if (Physics.Raycast(playerRay, out hit, Character.interactionRayLength, groundMask))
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
