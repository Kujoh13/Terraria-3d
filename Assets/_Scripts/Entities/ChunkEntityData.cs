using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ChunkEntityData
{
    public List<StoragePosition> storages = new List<StoragePosition>();

    public SlotData[] GetDataByPosition(Vector3Int pos)
    {
        Debug.Log("Get storage data by position " + pos);
        foreach (StoragePosition storage in storages)
        {
            if (storage.pos == pos)
                return storage.slotDatas;
        }
        return null;
    }

    public void SetDataByPosition(SlotData[] slots, Vector3Int pos)
    {
        Debug.Log("Set data by position: " + pos);
        foreach (StoragePosition storage in storages)
        {
            if (storage.pos == pos)
            {
                Debug.Log("set data successfully");
                storage.slotDatas = slots;
                return;
            }
        }
    }

    public void AddNewStorageDataByPosition(Vector3Int pos)
    {
        Debug.Log("add new storage data in pos " + pos);
        SlotData[] slotDatas = new SlotData[PlayerUIManager.Instance.GetStorageSize()];
        for (int i = 0;  i < slotDatas.Length; i++)
        {
            slotDatas[i] = new SlotData();
        }
        storages.Add(new StoragePosition(pos, slotDatas));
    }

    public void RemoveStorageDataByPosition(Vector3Int pos)
    {
        foreach (StoragePosition storage in storages)
        {
            if (storage.pos == pos)
            {
                storages.Remove(storage);
                return;
            }
        }
    }
}

[System.Serializable]
public class StoragePosition
{
    public Vector3Int pos;
    public SlotData[] slotDatas;

    public StoragePosition(Vector3Int pos, SlotData[] slotDatas)
    {
        this.pos = pos;
        this.slotDatas = slotDatas;
    }
}
