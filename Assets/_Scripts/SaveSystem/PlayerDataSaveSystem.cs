using System;
using System.IO;
using UnityEngine;

public class PlayerDataSaveSystem
{
    public static void Save(string playerName, SlotData[] slotDatas)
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

        InventorySaveData data = new InventorySaveData();
        data.slots = slotDatas;

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(filePath, json);

        Debug.Log("Saved to: " + filePath);
    }

    public static SlotData[] Load(string playerName)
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
        InventorySaveData data = JsonUtility.FromJson<InventorySaveData>(json);

        return data.slots;
    }
}

[Serializable]
public class InventorySaveData
{
    public SlotData[] slots;
}
