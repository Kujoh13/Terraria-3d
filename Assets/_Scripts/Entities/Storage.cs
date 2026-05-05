using UnityEngine;

public class Storage : MonoBehaviour
{
    private ChunkData chunkData;
    private Vector3Int pos;

    public void InitNewStorage(ChunkData chunkData, int itemId, Vector3Int blockPosition)
    {
        this.chunkData = chunkData;
        pos = blockPosition;
        if (chunkData.chunkEntityData == null)
        {
            Debug.Log("null chunk entity data");
            return;
        }
        chunkData.chunkEntityData.AddNewStorageDataByPosition(pos, itemId);
    }

    public void InitSavedStorage(ChunkData chunkData, Vector3Int blockPosition)
    {
        this.chunkData = chunkData;
        pos = blockPosition;
    }

    public void OpenStorage()
    {
        var temp = chunkData.chunkEntityData.GetDataByPosition(pos);
        if (temp != null)
        {
            StorageUI.Instance.gameObject.SetActive(true);
            for (int i = 0; i < temp.slotDatas.Length; i++)
            {
                StorageUI.Instance.inventorySlots[i].HardSetSlot(temp.slotDatas[i]);
            }
        }
    }

    public void CloseStorage()
    {
        SlotData[] slots = new SlotData[StorageUI.Instance.inventorySlots.Length];
        for (int i = 0; i < slots.Length;i++)
        {
            slots[i] = new SlotData(StorageUI.Instance.inventorySlots[i].GetData());
        }
        chunkData.chunkEntityData.SetDataByPosition(slots, pos);
        chunkData.modifiedByPlayer = true;
        StorageUI.Instance.gameObject.SetActive(false);
    }
}
