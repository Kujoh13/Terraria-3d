using System.Collections.Generic;
using UnityEngine;

public class BlockDataManager : MonoBehaviour
{
    public static float textureOffset = 0.001f;
    public static float tileSizeX, tileSizeY;
    public static Dictionary<BlockType, TextureData> blockTextureDataDictionary = new Dictionary<BlockType, TextureData>();
    public static Dictionary<BlockType, int> blockToItemDictionary = new Dictionary<BlockType, int>();
    public BlockDataSO textureData;
    public BlockToItemSO blockToItemList;

    private void Awake()
    {
        foreach (var item in textureData.textureDataList)
        {
            if (blockTextureDataDictionary.ContainsKey(item.blockType) == false)
            {
                blockTextureDataDictionary.Add(item.blockType, item);
            }
        }

        foreach (var item in blockToItemList.blockToItemList)
        {
            if (blockToItemDictionary.ContainsKey(item.blockType) == false)
            {
                blockToItemDictionary.Add(item.blockType, item.item.id);
            }
        }
        tileSizeX = textureData.textureSizeX;
        tileSizeY = textureData.textureSizeY;
    }
}
