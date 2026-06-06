using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UnityEditor.Progress;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance;

    public InventorySlot[] inventorySlots;
    [SerializeField] private int rowCount;
    [SerializeField] private int columnCount;
    public float slotGap;
    public float slotSize;

    public GameObject inventorySlotPrefab;
    [SerializeField] private Transform uiInventory;

    [SerializeField] private Image itemInHand;
    [SerializeField] private TextMeshProUGUI quantityInHand;
    [SerializeField] private Transform currentItem;
    [SerializeField] private TextMeshProUGUI currentItemName;

    public SlotData dataInHand;

    private bool fullInventory = true;
    private int currentItemPosition = 0;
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
        inventorySlots = new InventorySlot[rowCount * columnCount];
        for (int i = 0; i < rowCount; i++)
            for (int j = 0; j < columnCount; j++)
            {
                inventorySlots[i * columnCount + j] = Instantiate(inventorySlotPrefab, uiInventory).GetComponent<InventorySlot>();
                inventorySlots[i * columnCount + j].transform.localPosition = new Vector2(j * (slotGap + slotSize), -i * (slotGap + slotSize));
            }

        ToggleInventory();

        TestInventory();

        currentItem.position = inventorySlots[0].transform.position;
        currentItemName.text = ItemDataManager.GetItemName(inventorySlots[0].GetDataItemId());
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            ToggleInventory();
        }

        if (itemInHand.gameObject.activeSelf)
        {
            itemInHand.transform.position = Input.mousePosition;
        }
        CheckChangeCurrentItem();
    }

    public void OnSlotClicked(InventorySlot clickedSlot)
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
        if (clickedSlot == inventorySlots[currentItemPosition])
        {
            UpdateObjectInHand();
        }
    }

    public bool ExtractFromSlot(InventorySlot slot)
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

    public bool OnItemCraft(int itemId)
    {
        if (dataInHand == null || dataInHand.itemId == -1)
        {
            dataInHand = new SlotData(itemId, 1);
            UpdateItemInHand();
            return true;
        }
        else
        {
            if (dataInHand.itemId != itemId)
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

    private void TestInventory()
    {
        inventorySlots[0].HardSetSlot(new SlotData(0, 999));
        inventorySlots[1].HardSetSlot(new SlotData(35, 999));
        inventorySlots[2].HardSetSlot(new SlotData(37, 999));
        inventorySlots[3].HardSetSlot(new SlotData(36, 999));
        inventorySlots[4].HardSetSlot(new SlotData(38, 999));
        inventorySlots[5].HardSetSlot(new SlotData(39, 999));
        inventorySlots[6].HardSetSlot(new SlotData(20, 1));
        inventorySlots[7].HardSetSlot(new SlotData(21, 999));
        inventorySlots[8].HardSetSlot(new SlotData(22, 1));
        inventorySlots[9].HardSetSlot(new SlotData(23, 1));
        inventorySlots[10].HardSetSlot(new SlotData(24, 1));
        inventorySlots[11].HardSetSlot(new SlotData(25, 1));
        inventorySlots[12].HardSetSlot(new SlotData(26, 1));
        inventorySlots[13].HardSetSlot(new SlotData(27, 1));
        inventorySlots[14].HardSetSlot(new SlotData(28, 1));
        inventorySlots[15].HardSetSlot(new SlotData(29, 1));
        inventorySlots[16].HardSetSlot(new SlotData(31, 1));
        inventorySlots[17].HardSetSlot(new SlotData(13, 10));
        inventorySlots[18].HardSetSlot(new SlotData(6, 999));
    }

    private void ToggleInventory()
    {
        fullInventory = !fullInventory;
        for (int i = columnCount; i < rowCount * columnCount; i++)
        {
            inventorySlots[i].gameObject.SetActive(fullInventory);

        }
        if (fullInventory)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
        else
        {
            if (currentStorage != null && StorageUI.Instance.gameObject.activeSelf == true)
            {
                currentStorage.CloseStorage();
            }
            CraftingInterface.Instance.CloseCraftingInterface();
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    private int lastPosition = 0;
    private float scroll;
    private void CheckChangeCurrentItem()
    {
        lastPosition = currentItemPosition;
        for (int i = 0; i < 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                currentItemPosition = i;
            }
        }
        if (Input.GetKeyDown(KeyCode.Alpha0))
        {
            currentItemPosition = 9;
        }
        scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll < 0f)
        {
            currentItemPosition++;
            if (currentItemPosition >= columnCount)
                currentItemPosition = 0;
        }
        else if (scroll > 0f)
        {
            currentItemPosition--;
            if (currentItemPosition < 0)
                currentItemPosition = columnCount - 1;
        }
        if (currentItemPosition != lastPosition)
        {
            currentItem.transform.position = inventorySlots[currentItemPosition].transform.position;
            currentItemName.text = ItemDataManager.GetItemName(inventorySlots[currentItemPosition].GetDataItemId());
            UpdateObjectInHand();
            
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

    private void UpdateObjectInHand()
    {
        if (player == null) return;

        int itemid = GetCurrentItemId();

        Item itemData = ItemDataManager.GetItemData(itemid);


        if (itemData is WeaponItem weaponData)
        {
            player.SetObjectInHand(weaponData.weaponPrefab);
        }
        else if (itemData is ToolItem toolData)
        {
            player.SetObjectInHand(toolData.toolPrefab);
        }
        else
        {
            player.SetObjectInHand(null);
        }
    }

    public void UpdatePlayer(Character character)
    {
        player = character;
        UpdateObjectInHand();
    }

    public bool AddItemToInventory(SlotData slotData)
    {
        Debug.Log("Add item " + slotData.itemId + " to inventory");
        for (int i = 0; i < rowCount * columnCount; i++)
        {
            if (inventorySlots[i].GetDataItemId() == -1 || inventorySlots[i].GetDataItemId() == slotData.itemId)
            {
                slotData = inventorySlots[i].SetSlot(slotData);
                if (slotData == null || slotData.itemId == -1)
                    return true;
            }
        }
        return false;
    }

    public void RemoveItemFromInventory(SlotData slotData)
    {
        for (int i = 0; i < rowCount * columnCount; i++)
        {
            if (inventorySlots[i].GetDataItemId() == slotData.itemId)
            {
                int left = inventorySlots[i].RemoveAmount(slotData.itemQuantity);
                if (left == 0) return;
                else
                {
                    slotData.itemQuantity = left;
                }
            }
        }
        if (slotData.itemQuantity > 0)
        {
            StorageUI.Instance.RemoveItem(slotData);
        }
    }

    public void PlaceBlock()
    {
        inventorySlots[currentItemPosition].PlaceBlock();
    }

    private int GetCurrentItemId()
    {
        return inventorySlots[currentItemPosition].GetDataItemId();
    }

    public void LoadData()
    {
        SlotData[] slotDatas = PlayerDataSaveSystem.Load(player.playerName);
        for (int i = 0; i < rowCount; i++)
            for (int j = 0; j < columnCount; j++)
            {
                inventorySlots[i * columnCount + j].HardSetSlot(slotDatas[i * columnCount + j]);
            }
    }

    public void HandleLeftClick(Camera camera, World world, LayerMask groundMask, LayerMask entityMask)
    {
        if (fullInventory) return;
        float range = Character.interactionRayLength;
        int itemid = GetCurrentItemId();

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
        Ray playerRay = new Ray(camera.transform.position, camera.transform.forward);
        RaycastHit hit;
        int itemId = GetCurrentItemId();
        Item item = ItemDataManager.GetItemData(itemId);
        if (Physics.Raycast(playerRay, out hit, Character.interactionRayLength, groundMask))
        {
            if (hit.collider.GetComponent<Storage>() != null)
            {
                if (fullInventory == false)
                {
                    currentStorage = hit.collider.GetComponent<Storage>();
                    currentStorage.OpenStorage();
                    ToggleInventory();
                }
            }
            else if (hit.collider.GetComponent<CraftingStation>() != null)
            {

            }
            else if (item is StorageItem storageItem)
            {
                world.PlaceStorage(hit, itemId, storageItem.prefab);
                PlaceBlock();
            }
            else if (item is CraftingStationItem craftingStationItem)
            {
                world.PlaceCraftingStation(hit, itemId, craftingStationItem.prefab);
                PlaceBlock();
            }
            else if (ItemDataManager.itemToBlockDictionary.ContainsKey(itemId))
            {
                BlockType type = ItemDataManager.itemToBlockDictionary[itemId];
                world.PlaceBlock(hit, type);
                PlaceBlock();
            }
        }
    }

    public bool IsInventoryOn()
    {
        return fullInventory;
    }

    public SlotData[] GetDataFromSlot()
    {
        SlotData[] result = inventorySlots.Select(slot => slot.GetData()).ToArray();
        return result;
    }

    public void SaveData()
    {
        PlayerDataSaveSystem.Save(player.playerName, GetDataFromSlot());
    }
}
