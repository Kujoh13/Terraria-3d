public class ArmorSlot : ItemSlot
{
    public void EquipArmor(InventorySlot itemSlot)
    {
        int temp = slotData.itemId;
        slotData.itemId = itemSlot.GetDataItemId();
        UpdateItem();
        itemSlot.HardSetSlot(new SlotData(temp, 1));
    }
}
