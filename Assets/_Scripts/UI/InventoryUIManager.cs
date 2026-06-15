using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class InventoryUIManager : MonoBehaviour
{
    [SerializeField] private PlayerUIManager playerUIManager;
    private InventorySlot[] inventorySlots;
    
    [SerializeField] private GameObject inventorySlotPrefab;
    [SerializeField] private Transform currentItem;
    [SerializeField] private TextMeshProUGUI currentItemName;

    [SerializeField] private int rowCount;
    [SerializeField] private int columnCount;

    public List<TestInventory> testInventories = new List<TestInventory>();

    private int currentItemPosition = 0;
    private int lastPosition = 0;
    private float scroll;
    private Character player;

    private void Start()
    {
        float slotGap = playerUIManager.slotGap;
        float slotSize = playerUIManager.slotSize;

        inventorySlots = new InventorySlot[rowCount * columnCount];
        for (int i = 0; i < rowCount; i++)
            for (int j = 0; j < columnCount; j++)
            {
                inventorySlots[i * columnCount + j] = Instantiate(inventorySlotPrefab, transform).GetComponent<InventorySlot>();
                inventorySlots[i * columnCount + j].transform.localPosition = new Vector2(j * (slotGap + slotSize), -i * (slotGap + slotSize));
            }
        UseTestInventory();

        currentItem.position = inventorySlots[0].transform.position;
        currentItemName.text = ItemDataManager.GetItemName(inventorySlots[0].GetDataItemId());
        
    }

    private void Update()
    {
        CheckChangeCurrentItem();
    }

    public void ToggleInventoryUI(bool isPlayerUIOn)
    {
        for (int i = columnCount; i < rowCount * columnCount; i++)
        {
            inventorySlots[i].gameObject.SetActive(isPlayerUIOn);

        }
    }

    public void AddItem(SlotData slotData)
    {
        Debug.Log("Add item " + slotData.itemId + " to inventory");
        for (int i = 0; i < rowCount * columnCount; i++)
        {
            if (inventorySlots[i].GetDataItemId() == -1 || inventorySlots[i].GetDataItemId() == slotData.itemId)
            {
                slotData = inventorySlots[i].SetSlot(slotData);
                if (slotData == null || slotData.itemId == -1)
                    return;
            }
        }
    }

    public void RemoveItem(SlotData slotData)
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
            playerUIManager.RemoveItemFromStorage(slotData);
        }
    }

    public int HasAmmoOfType(AmmunitionType ammunitionType)
    {
        for (int i = 0; i < rowCount * columnCount; i++)
        {
            int id = inventorySlots[i].GetDataItemId();
            if (id != -1)
            {
                Item item = ItemDataManager.GetItemData(inventorySlots[i].GetDataItemId());
                if (item is AmmunitionItem ammunitionItem)
                {
                    if (ammunitionItem.ammunitionType == ammunitionType)
                    {
                        return id;
                    }
                }
            }
        }
        return -1;
    }

    public void LoadData(SlotData[] slotDatas)
    {
        for (int i = 0; i < rowCount; i++)
            for (int j = 0; j < columnCount; j++)
            {
                inventorySlots[i * columnCount + j].HardSetSlot(slotDatas[i * columnCount + j]);
            }
    }

    public void PlaceBlock()
    {
        inventorySlots[currentItemPosition].PlaceBlock();
    }

    public int GetCurrentItemId()
    {
        return inventorySlots[currentItemPosition].GetDataItemId();
    }

    public SlotData[] GetAllData()
    {
        SlotData[] result = inventorySlots.Select(slot => slot.GetData()).ToArray();
        return result;
    }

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

    public void CheckCurrentItemClicked(ItemSlot clickedSlot)
    {
        if (clickedSlot == inventorySlots[currentItemPosition])
        {
            UpdateObjectInHand();
        }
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

    public void UpdatePlayer(Character player)
    {
        this.player = player;
    }

    private void UseTestInventory()
    {
        for (int i = 0; i < testInventories.Count; i++)
        {
            inventorySlots[i].HardSetSlot(new SlotData(testInventories[i].item.id, testInventories[i].amount));
        }
    }
}

[System.Serializable]
public class TestInventory
{
    public Item item;
    public int amount;
}
