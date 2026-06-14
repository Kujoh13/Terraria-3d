using System.Collections.Generic;
using UnityEngine;

public class ItemDataManager : MonoBehaviour
{
    public int tileSize;
    public int columns;
    public static Dictionary<int, Item> itemDataDictionary = new Dictionary<int, Item>();
    public static Dictionary<int, Sprite> itemSpriteDictionary = new Dictionary<int, Sprite>();
    public static Dictionary<int, BlockType> itemToBlockDictionary = new Dictionary<int, BlockType>();
    public static List<Projectile> projectiles = new List<Projectile>();
    public ItemDatabase itemData;
    public ItemToBlockSO itemToBlockList;
    public Texture2D spriteSheet;
    public ProjectileSO projectileList;

    private void Awake()
    {
        foreach (var item in itemData.items)
        {
            if (itemDataDictionary.ContainsKey(item.id) == false)
            {
                itemDataDictionary.Add(item.id, item);
                int x = item.col, y = item.row;
                Rect rect = new Rect(
                    x * tileSize,
                    spriteSheet.height - (y + 1) * tileSize,
                    tileSize,
                    tileSize
                );
                itemSpriteDictionary.Add(item.id, Sprite.Create(spriteSheet, rect, new Vector2(0.5f, 0.5f)));
            }
        }

        foreach (var item in itemToBlockList.itemToBlockList)
        {
            if (itemToBlockDictionary.ContainsKey(item.item.id) == false)
            {
                itemToBlockDictionary.Add(item.item.id, item.blockType);
            }
        }

        projectiles = new List<Projectile>(projectileList.projectiles);
    }

    public static Sprite GetSprite(int itemId)
    {
        if (itemSpriteDictionary.ContainsKey(itemId) == false) return null;
        return itemSpriteDictionary[itemId];
    }

    public static int GetMaxStack(int itemId)
    {
        if (itemDataDictionary.ContainsKey(itemId) == false) return 0;
        return itemDataDictionary[itemId].maxStack;
    }

    public static string GetItemName(int itemId)
    {
        if (itemDataDictionary.ContainsKey(itemId) == false) return "";
        return itemDataDictionary[itemId].name;
    }

    public static string GetItemDescription(int itemId)
    {
        if (itemDataDictionary.ContainsKey(itemId) == false) return "";
        return itemDataDictionary[itemId].description;
    }

    public static Item GetItemData(int itemId)
    {
        if (itemDataDictionary.ContainsKey(itemId) == false) return null;
        return itemDataDictionary[itemId];
    }

    public static Projectile GetProjectileFromId(int id)
    {
        if (id == -1 || id >= projectiles.Count) return null;
        return projectiles[id];
    }

    public static bool IsEquipable(int itemId)
    {
        Item item = GetItemData(itemId);
        if (item is ArmorItem || item is AccessoryItem)
        {
            return true;
        }
        return false;
    }
}
