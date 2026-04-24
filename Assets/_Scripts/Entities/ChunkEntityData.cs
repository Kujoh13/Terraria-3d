using System.Collections.Generic;
using UnityEngine;

public class ChunkEntityData
{
    public List<StoragePosition> storages;
    public List<CraftingStationPosition> craftingStations;

    public ChunkEntityData()
    {
        storages = new List<StoragePosition>();
        craftingStations = new List<CraftingStationPosition>();
    }

    public StorageData GetDataByPosition(Vector3Int pos)
    {
        foreach (StoragePosition storage in storages)
        {
            if (storage.pos == pos)
                return storage.storage;
        }
        return null;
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

    public void AddNewStorageDataByPosition(Vector3Int pos)
    {
        storages.Add(new StoragePosition(pos, new StorageData()));
    }
}

public struct CraftingStationPosition
{
    public Vector3Int pos;
    public int itemId;
}

public class StoragePosition
{
    public Vector3Int pos;
    public StorageData storage;

    public StoragePosition(Vector3Int pos, StorageData storage)
    {
        this.pos = pos;
        this.storage = storage;
    }
}
