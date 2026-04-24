using UnityEngine;

public class StorageData
{
    public SlotData[] slotDatas;

    public StorageData()
    {
        slotDatas = new SlotData[Storage.storageRow * Storage.storageCol];
    }

    public StorageData(SlotData[] slotDatas)
    {
        this.slotDatas = new SlotData[slotDatas.Length];
        for (int i = 0; i < slotDatas.Length; i++)
        {
            this.slotDatas[i] = new SlotData(slotDatas[i]);
        }
    }
}
