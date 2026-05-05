using UnityEngine;

[System.Serializable]
public class StorageData
{
    public SlotData[] slotDatas;

    public StorageData()
    {
        slotDatas = new SlotData[StorageUI.Instance.storageRow * StorageUI.Instance.storageCol];
        for (int i = 0; i < slotDatas.Length; i++)
        {
            slotDatas[i] = new SlotData();
        }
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
