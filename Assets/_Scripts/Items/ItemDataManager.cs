using System.Collections.Generic;
using UnityEngine;

public class ItemDataManager : MonoBehaviour
{
    public int tileSize;
    public int columns;
    public static Dictionary<int, ItemData> itemDataDictionary = new Dictionary<int, ItemData>();
    public static Dictionary<int, Sprite> itemSpriteDictionary = new Dictionary<int, Sprite>();
    public static Dictionary<int, BlockType> itemToBlockDictionary = new Dictionary<int, BlockType>();
    public ItemDatabase itemData;
    public BlockToItemSO blockToitemList;
    public Texture2D spriteSheet;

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

        foreach (var item in blockToitemList.blockToItemList)
        {
            if (itemToBlockDictionary.ContainsKey(item.id) == false)
            {
                itemToBlockDictionary.Add(item.id, item.blockType);
            }
        }
    }

    public static Sprite GetSprite(int itemId)
    {
        if (itemId == -1) return null;
        return itemSpriteDictionary[itemId];
    }

    public static int GetMaxStack(int itemId)
    {
        if (itemId == -1) return 0;
        return itemDataDictionary[itemId].maxStack;
    }

    public static string GetItemName(int itemId)
    {
        if (itemId == -1) return "";
        return itemDataDictionary[itemId].name;
    }

    public static string GetItemDescription(int itemId)
    {
        if (itemId == -1) return "";
        return itemDataDictionary[itemId].description;
    }
}
