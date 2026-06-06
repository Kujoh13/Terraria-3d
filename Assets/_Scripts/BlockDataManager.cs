using System.Collections.Generic;
using UnityEngine;

public class BlockDataManager : MonoBehaviour
{
    public static float textureOffset = 0.001f;
    public static float tileSizeX, tileSizeY;
    public static TextureData[] blockTextureDataDictionary;
    public BlockDataSO textureData;

    private void Awake()
    {
        blockTextureDataDictionary = new TextureData[textureData.textureDataList.Count + 1];
        foreach (var item in textureData.textureDataList)
        {
            blockTextureDataDictionary[(int)item.blockType] = item;
        }

        tileSizeX = textureData.textureSizeX;
        tileSizeY = textureData.textureSizeY;
    }

    public static int GetBlockEmission(BlockType blockType)
    {
        switch (blockType)
        {
            case BlockType.Torch:
                return 14;

            default:
                return 0;
        }
    }
}
