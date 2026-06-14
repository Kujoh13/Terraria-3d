using System;
using System.IO;
using UnityEngine;

public class PlayerDataSaveSystem
{
    public static void Save(string playerName, PlayerSaveData playerSaveData)
    {
        string baseFolder = Path.Combine(Application.persistentDataPath, "Players");

        // Player-specific folder inside it
        string playerFolder = Path.Combine(baseFolder, playerName);

        if (!Directory.Exists(playerFolder))
        {
            Directory.CreateDirectory(playerFolder);
        }

        // Final file path
        string filePath = Path.Combine(playerFolder, "inventory.json");

        string json = JsonUtility.ToJson(playerSaveData, true);
        File.WriteAllText(filePath, json);

        Debug.Log("Saved to: " + filePath);
    }

    public static PlayerSaveData Load(string playerName)
    {
        // Build paths
        string baseFolder = Path.Combine(Application.persistentDataPath, "Players");
        string playerFolder = Path.Combine(baseFolder, playerName);
        string filePath = Path.Combine(playerFolder, "inventory.json");

        // Check file exists (NOT folder)
        if (!File.Exists(filePath))
        {
            Debug.LogWarning("No save file found at: " + filePath);
            return null;
        }

        // Read + deserialize
        string json = File.ReadAllText(filePath);
        PlayerSaveData data = JsonUtility.FromJson<PlayerSaveData>(json);

        return data;
    }
}

[Serializable]
public class PlayerSaveData
{
    public SlotData[] slots;
    public int[] armors;
    public int[] accessories;
}
