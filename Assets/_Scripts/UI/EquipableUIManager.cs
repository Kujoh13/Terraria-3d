using UnityEngine;

public class EquipableUIManager : MonoBehaviour
{
    [SerializeField] private PlayerUIManager playerUIManager;
    [SerializeField] private float gap;
    [SerializeField] private ArmorSlot[] armorSlots;
    [SerializeField] private int accessorySlotCount = 6;
    [SerializeField] private GameObject accessorySlotPrefab;
    private AccessorySlot[] accessorySlots;

    private void Start()
    {
        accessorySlots = new AccessorySlot[accessorySlotCount];
        for (int i = 0; i < accessorySlotCount; i++)
        {
            accessorySlots[i] = Instantiate(accessorySlotPrefab, transform).GetComponent<AccessorySlot>();
        }
        float slotSize = playerUIManager.slotSize;
        for (int i = 0; i < armorSlots.Length + accessorySlots.Length; i++)
        {
            float y = -i * (gap + slotSize);
            if (i < armorSlots.Length)
            {
                armorSlots[i].GetComponent<RectTransform>().localPosition = new Vector2(0, y);
            }
            else
            {
                accessorySlots[i - armorSlots.Length].GetComponent<RectTransform>().localPosition = new Vector2(0, y);
            }
        }
    }

    public void EquipItem(InventorySlot inventorySlot)
    {
        int itemId = inventorySlot.GetDataItemId();
        Item item = ItemDataManager.GetItemData(itemId);
        if (item is ArmorItem armorItem)
        {
            int type = (int)armorItem.armorType;
            armorSlots[type].EquipArmor(inventorySlot);
        }
        else
        {
            foreach (AccessorySlot slot in accessorySlots)
            {
                if (slot.GetDataItemId() == inventorySlot.GetDataItemId())
                {
                    slot.EquipAccessory(inventorySlot);
                    return;
                }
            }
            foreach (AccessorySlot slot in accessorySlots)
            {
                if (slot.GetDataItemId() == -1)
                {
                    slot.EquipAccessory(inventorySlot);
                    return;
                }
            }
            accessorySlots[0].EquipAccessory(inventorySlot);
        }
    }

    public int[] GetArmorData()
    {
        int[] res = new int[armorSlots.Length];
        for (int i = 0; i < res.Length; i++)
        {
            res[i] = armorSlots[i].GetDataItemId();
        }
        return res;
    }

    public void LoadArmorData(int[] savedArmorData)
    {
        for (int i = 0; i < savedArmorData.Length;i++)
        {
            armorSlots[i].HardSetSlot(new SlotData(savedArmorData[i], 1));
        }
    }

    public void LoadAccessoryData(int[] savedAcccesoryData)
    {
        for (int i = 0;i < savedAcccesoryData.Length; i++)
        {
            accessorySlots[i].HardSetSlot(new SlotData(savedAcccesoryData[i], 1));
        }
    }

    public int[] GetAccessoryData()
    {
        int[] res = new int[accessorySlots.Length];
        for (int i = 0; i < res.Length; i++)
        {
            res[i] = accessorySlots[i].GetDataItemId();
        }
        return res;
    }
}
