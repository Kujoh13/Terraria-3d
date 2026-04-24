using System;

[Serializable]
public class SlotData
{
    public int itemId;
    public int itemQuantity;

    public SlotData()
    {
        itemId = -1;
        itemQuantity = 0;
    }

    public void SetData(SlotData data)
    {
        itemId = data.itemId;
        itemQuantity = data.itemQuantity;
        if (itemQuantity == 0)
            this.itemId = -1;
    }

    public void SetData(int itemId, int itemQuantity)
    {
        this.itemId = itemId;
        this.itemQuantity = itemQuantity;
        if (itemQuantity == 0)
            this.itemId = -1;
    }

    public SlotData (int itemId, int itemQuantity)
    {
        this.itemId = itemId;
        this.itemQuantity = itemQuantity;
        if (itemQuantity == 0) 
            this.itemId = -1;
    }

    public SlotData(SlotData other)
    {
        this.itemId = other.itemId;
        this.itemQuantity = other.itemQuantity;
    }

    
}
