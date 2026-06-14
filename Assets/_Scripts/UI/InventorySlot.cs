using UnityEngine;

public class InventorySlot : ItemSlot
{
    public void PlaceBlock()
    {
        slotData.itemQuantity--;
        if (slotData.itemQuantity == 0)
        {
            RemoveItem();
        }
        else
        {
            UpdateItem();
        }
    }

    protected override void OnRightClick()
    {
        if (ItemDataManager.IsEquipable(slotData.itemId))
        {
            playerUIManager.EquipItem(this);
        }
        else
        {
            if (playerUIManager.ExtractFromSlot(this))
            {
                RemoveAmount(1);
            }
        }
    }
}
