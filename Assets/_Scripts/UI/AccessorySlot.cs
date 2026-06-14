using UnityEngine;

public class AccessorySlot : ItemSlot
{
    public void EquipAccessory(InventorySlot itemSlot)
    {
        int temp = slotData.itemId;
        slotData.itemId = itemSlot.GetDataItemId();
        UpdateItem();
        itemSlot.HardSetSlot(new SlotData(temp, 1));
    }
}
