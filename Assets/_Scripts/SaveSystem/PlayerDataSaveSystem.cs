using System;
using System.IO;
using UnityEngine;

public class PlayerDataSaveSystem
{
    private static string path = Application.persistentDataPath + "/inventory.json";

    public static void Save(SlotData[] slotDatas)
    {
        InventorySaveData data = new InventorySaveData();
        data.slots = slotDatas;

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(path, json);

        Debug.Log("Saved to: " + path);
    }

    public static SlotData[] Load()
    {
        if (!File.Exists(path))
        {
            Debug.LogWarning("No save file found");
            return null;
        }

        string json = File.ReadAllText(path);
        InventorySaveData data = JsonUtility.FromJson<InventorySaveData>(json);

        return data.slots;
    }
}

[Serializable]
public class InventorySaveData
{
    public SlotData[] slots;
}
