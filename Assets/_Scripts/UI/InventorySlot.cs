using UnityEngine;
using UnityEngine.UI;

public class InventorySlot : MonoBehaviour
{
    public int itemId;
    public int itemQuantity;
    public Image itemSprite;

    public InventorySlot(int itemId, int itemQuantity)
    {
        this.itemId = itemId;
        this.itemQuantity = itemQuantity;
    }
}
