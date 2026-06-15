using System;
using System.Collections.Generic;
using UnityEngine;

public static class Chunk
{
    public static void LoopThroughTheBlocks(ChunkData chunkData, Action<int, int, int> actionToPerform)
    {
        for (int i = 0; i < chunkData.blocks.Length; i++)
        {
            var position = GetPositionFromIndex(chunkData, i);
            actionToPerform(position.x, position.y, position.z);
        }
    }

    private static Vector3Int GetPositionFromIndex(ChunkData chunkData, int index)
    {
        int x = index % chunkData.chunkSize;
        int y = (index / chunkData.chunkSize) % chunkData.chunkHeight;
        int z = index / (chunkData.chunkSize * chunkData.chunkHeight);
        return new Vector3Int(x, y, z);
    }

    private static int GetIndexFromPosition(ChunkData chunkData, int x, int y, int z)
    {
        return z * chunkData.chunkSize * chunkData.chunkHeight + y * chunkData.chunkSize + x;
    }

    public static Vector3Int GetBlockInChunkCoordinates(ChunkData chunkData, Vector3Int worldPosition)
    {
        return new Vector3Int
        {
            x = worldPosition.x - chunkData.worldPosition.x,
            y = worldPosition.y - chunkData.worldPosition.y,
            z = worldPosition.z - chunkData.worldPosition.z,
        };
    }

    private static bool InRange(ChunkData chunkData, int axisCoordinate)
    {
        if (axisCoordinate < 0 || axisCoordinate >= chunkData.chunkSize)
            return false;
        return true;
    }

    private static bool InRangeHeight(ChunkData chunkData, int axisCoordinate)
    {
        if (axisCoordinate < 0 || axisCoordinate >= chunkData.chunkHeight)
            return false;
        return true;
    }

    public static BlockType GetBlockFromChunkCoordinates(ChunkData chunkData, int x, int y, int z)
    {
        if (InRange(chunkData, x) && InRangeHeight(chunkData, y) && InRange(chunkData, z))
        {
            int index = GetIndexFromPosition(chunkData, x, y, z);
            return chunkData.blocks[index];
        }
        
        return chunkData.worldReference.GetBlockFromChunkCoordinates(chunkData.worldPosition.x + x, chunkData.worldPosition.y + y, chunkData.worldPosition.z + z);
    }

    public static byte GetBlockLightFromChunkCoordinates(ChunkData chunkData, int x, int y, int z)
    {
        if (InRange(chunkData, x) && InRangeHeight(chunkData, y) && InRange(chunkData, z))
        {
            int index = GetIndexFromPosition(chunkData, x, y, z);
            return chunkData.blockLight[index];
        }

        return chunkData.worldReference.GetBlockLightFromChunkCoordinates(chunkData.worldPosition.x + x, chunkData.worldPosition.y + y, chunkData.worldPosition.z + z);
    }

    public static byte GetSkyLightFromChunkCoordinates(ChunkData chunkData, int x, int y, int z)
    {
        if (InRange(chunkData, x) && InRangeHeight(chunkData, y) && InRange(chunkData, z))
        {
            int index = GetIndexFromPosition(chunkData, x, y, z);
            return chunkData.skyLight[index];
        }

        return chunkData.worldReference.GetSkyLightFromChunkCoordinates(chunkData.worldPosition.x + x, chunkData.worldPosition.y + y, chunkData.worldPosition.z + z);
    }

    public static BlockType GetBlockFromChunkCoordinates(ChunkData chunkData, Vector3Int chunkCoordinates)
    {
        return GetBlockFromChunkCoordinates(chunkData, chunkCoordinates.x, chunkCoordinates.y, chunkCoordinates.z);
    }

    public static byte GetBlockLightFromChunkCoordinates(ChunkData chunkData, Vector3Int chunkCoordinates)
    {
        return GetBlockLightFromChunkCoordinates(chunkData, chunkCoordinates.x, chunkCoordinates.y, chunkCoordinates.z);
    }

    public static byte GetSkyLightFromChunkCoordinates(ChunkData chunkData, Vector3Int chunkCoordinates)
    {
        return GetSkyLightFromChunkCoordinates(chunkData, chunkCoordinates.x, chunkCoordinates.y, chunkCoordinates.z);
    }

    public static byte GetLightFromChunkCoordinates(ChunkData chunkData, Vector3Int chunkCoordinates)
    {
        byte skyLight = GetSkyLightFromChunkCoordinates(chunkData, chunkCoordinates.x, chunkCoordinates.y, chunkCoordinates.z);
        byte blockLight = GetBlockLightFromChunkCoordinates(chunkData, chunkCoordinates.x, chunkCoordinates.y, chunkCoordinates.z);

        return (byte)Mathf.Max(skyLight, blockLight);
    }

    public static void SetBlock(ChunkData chunkData, Vector3Int localPosition, BlockType block)
    {
        if (InRange(chunkData, localPosition.x) && InRangeHeight(chunkData, localPosition.y) && InRange(chunkData, localPosition.z))
        {
            int index = GetIndexFromPosition(chunkData, localPosition.x, localPosition.y, localPosition.z);
            chunkData.blocks[index] = block;
        }
    }

    public static void SetSkyLight(ChunkData chunkData, Vector3Int localPosition, byte lightLevel)
    {
        if (InRange(chunkData, localPosition.x) && InRangeHeight(chunkData, localPosition.y) && InRange(chunkData, localPosition.z))
        {
            int index = GetIndexFromPosition(chunkData, localPosition.x, localPosition.y, localPosition.z);
            chunkData.skyLight[index] = lightLevel;
        }
        else
        {
            WorldDataHelper.SetSkyLight(chunkData.worldReference, localPosition + chunkData.worldPosition, lightLevel);
        }
    }

    public static void SetBlockLight(ChunkData chunkData, Vector3Int localPosition, byte lightLevel)
    {
        if (InRange(chunkData, localPosition.x) && InRangeHeight(chunkData, localPosition.y) && InRange(chunkData, localPosition.z))
        {
            int index = GetIndexFromPosition(chunkData, localPosition.x, localPosition.y, localPosition.z);
            chunkData.blockLight[index] = lightLevel;
        }
        else
        {
            WorldDataHelper.SetBlockLight(chunkData.worldReference, localPosition + chunkData.worldPosition, lightLevel);
        }
    }

    public static MeshData GetChunkSectionMeshData(ChunkData chunkData, int sectionIndex, int sectionSize)
    {
        MeshData meshData = new MeshData(true);

        int yStart = sectionIndex * sectionSize;
        int yEnd = Mathf.Min(yStart + sectionSize, chunkData.chunkHeight);

        for (int x = 0; x < chunkData.chunkSize; x++)
        {
            for (int y = yStart; y < yEnd; y++)
            {
                for (int z = 0; z < chunkData.chunkSize; z++)
                {
                    Vector3Int localPos = new Vector3Int(x, y, z);

                    BlockType blockType = GetBlockFromChunkCoordinates(chunkData, localPos);

                    if (blockType == BlockType.Air || blockType == BlockType.Nothing)
                        continue;

                    meshData = BlockHelper.GetMeshData(chunkData, x, y, z, meshData, chunkData.blocks[GetIndexFromPosition(chunkData, x, y, z)]);
                }
            }
        }

        return meshData;
    }

    internal static Vector3Int ChunkPositionFromBlockCoords(World world, int x, int y, int z)
    {
        Vector3Int pos = new Vector3Int
        {
            x = Mathf.FloorToInt(x / (float)world.chunkSize) * world.chunkSize,
            y = Mathf.FloorToInt(y / (float)world.chunkHeight) * world.chunkHeight,
            z = Mathf.FloorToInt(z / (float)world.chunkSize) * world.chunkSize
        };
        return pos;
    }

    public static bool IsOnEdge(ChunkData chunkData, Vector3Int worldPosition)
    {
        Vector3Int chunkPosition = GetBlockInChunkCoordinates(chunkData, worldPosition);
        if (chunkPosition.x == 0 || chunkPosition.x == chunkData.chunkSize - 1 ||
            chunkPosition.y == 0 || chunkPosition.y == chunkData.chunkHeight - 1||
            chunkPosition.z == 0 || chunkPosition.z == chunkData.chunkSize - 1)
        {
            return true;
        }
        return false;
    }

    public static List<ChunkData> GetEdgeNeighbourChunk(ChunkData chunkData, Vector3Int pos)
    {
        List<ChunkData> neighboursToUpdate = new List<ChunkData>();
        Vector3Int newPos = GetBlockInChunkCoordinates(chunkData, pos);
        if (newPos.x == 0)
        {
            neighboursToUpdate.Add(WorldDataHelper.GetChunkData(chunkData.worldReference, pos - Vector3Int.right));
        }
        if (newPos.x == chunkData.chunkSize - 1)
        {
            neighboursToUpdate.Add(WorldDataHelper.GetChunkData(chunkData.worldReference, pos + Vector3Int.right));
        }
        if (newPos.y == 0)
        {
            neighboursToUpdate.Add(WorldDataHelper.GetChunkData(chunkData.worldReference, pos - Vector3Int.up));
        }
        if (newPos.y == chunkData.chunkHeight - 1)
        {
            neighboursToUpdate.Add(WorldDataHelper.GetChunkData(chunkData.worldReference, pos + Vector3Int.up));
        }
        if (newPos.z == 0)
        {
            neighboursToUpdate.Add(WorldDataHelper.GetChunkData(chunkData.worldReference, pos - Vector3Int.forward));
        }
        if (newPos.z == chunkData.chunkSize - 1)
        {
            neighboursToUpdate.Add(WorldDataHelper.GetChunkData(chunkData.worldReference, pos + Vector3Int.forward));
        }

        return neighboursToUpdate;
    }
}