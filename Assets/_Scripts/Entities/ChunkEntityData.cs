using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ChunkEntityData
{
    public List<StoragePosition> storages = new List<StoragePosition>();
    public List<CraftingStationPosition> craftingStations = new List<CraftingStationPosition>();

    public StorageData GetDataByPosition(Vector3Int pos)
    {
        Debug.Log("Get storage data by position " + pos);
        foreach (StoragePosition storage in storages)
        {
            if (storage.pos == pos)
                return storage.storage;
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
                storage.storage = new StorageData(slots);
                return;
            }
        }
    }

    public bool IsPositionIsStorage(Vector3Int pos)
    {
        foreach (StoragePosition storage in storages)
        {
            if (storage.pos == pos)
                return true;
        }
        return false;
    }

    public void AddNewStorageDataByPosition(Vector3Int pos, int itemId)
    {
        Debug.Log("add new storage data in pos " + pos);
        storages.Add(new StoragePosition(pos, itemId, new StorageData()));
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

    public void AddNewCraftingStationDataByPosition(Vector3Int pos, int itemId)
    {
        craftingStations.Add(new CraftingStationPosition(pos, itemId));
    }

    public void RemoveCraftingStationDataByPosition(Vector3Int pos)
    {
        foreach (CraftingStationPosition craftingStation in craftingStations)
        {
            if (craftingStation.pos == pos)
            {
                craftingStations.Remove(craftingStation);
                return;
            }
        }
    }
}

[System.Serializable]
public class CraftingStationPosition
{
    public Vector3Int pos;
    public int itemId;

    public CraftingStationPosition(Vector3Int pos, int itemId)
    {
        this.pos = pos;
        this.itemId = itemId;
    }
}

[System.Serializable]
public class StoragePosition
{
    public Vector3Int pos;
    public int itemId;
    public StorageData storage = new StorageData();

    public StoragePosition(Vector3Int pos, int itemId, StorageData storage)
    {
        this.pos = pos;
        this.itemId = itemId;
        this.storage = storage;
    }
}
