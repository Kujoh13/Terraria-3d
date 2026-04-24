using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class WorldDataSaveSystem
{
    private static string path;

    public static void Initialize()
    {
        path = Application.persistentDataPath;
    }

    public static void Save(string worldName, ChunkData chunkData)
    {
        string baseFolder = Path.Combine(path, "Worlds");

        string worldFolder = Path.Combine(baseFolder, worldName);

        if (!Directory.Exists(worldFolder))
        {
            Directory.CreateDirectory(worldFolder);
        }

        Vector3Int position = chunkData.worldPosition;
        string chunkName = $"Chunk_{position.x}_{position.y}_{position.z}";

        // Final file path
        string filePath = Path.Combine(worldFolder, $"{chunkName}.json");

        ChunkSaveData data = new ChunkSaveData(chunkData.blocks, chunkData.chunkEntityData);

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(filePath, json);

        Debug.Log("Saved to: " + filePath);
    }

    public static ChunkData Load(string worldName, ChunkData chunkData)
    {
        Debug.Log(worldName);
        Debug.Log(chunkData.worldPosition);
        string baseFolder = Path.Combine(path, "Worlds");
        string world = Path.Combine(baseFolder, worldName);

        Vector3Int position = chunkData.worldPosition;
        string chunkName = $"Chunk_{position.x}_{position.y}_{position.z}";

        string filePath = Path.Combine(world, $"{chunkName}.json");

        // Check file exists
        if (!File.Exists(filePath))
        {
            Debug.LogWarning("No save file found at: " + filePath);
            return chunkData;
        }

        // Read + deserialize
        string json = File.ReadAllText(filePath);
        ChunkSaveData data = JsonUtility.FromJson<ChunkSaveData>(json);
        chunkData.blocks = data.blocks;
        chunkData.chunkEntityData = data.entityData;
        return chunkData;
    }
}

public class ChunkSaveData
{
    public BlockType[] blocks;
    public ChunkEntityData entityData;

    public ChunkSaveData(BlockType[] blocks, ChunkEntityData entityData)
    {
        this.blocks = blocks;
        this.entityData = entityData;
    }
} 
