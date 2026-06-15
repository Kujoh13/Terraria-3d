using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class WorldDataHelper
{
    public static Vector3Int ChunkPositionFromBlockCoords(World world, Vector3Int worldPosition)
    {
        return new Vector3Int
        {
            x = Mathf.FloorToInt(worldPosition.x / (float)world.chunkSize) * world.chunkSize,
            y = Mathf.FloorToInt(worldPosition.y / (float)world.chunkHeight) * world.chunkHeight,
            z = Mathf.FloorToInt(worldPosition.z / (float)world.chunkSize) * world.chunkSize,
        };
    }

    public static List<Vector3Int> GetChunkPositionsToCreate(World world, Vector3Int playerChunkPos, int playerBlockY)
    {
        List<Vector3Int> positions = new List<Vector3Int>();

        int localY = playerBlockY - playerChunkPos.y;

        bool nearTop = localY >= world.chunkHeight - world.verticalChunkEdgeRenderThreshold;
        bool nearBottom = localY < world.verticalChunkEdgeRenderThreshold;

        AddLayerPositions(world, positions, playerChunkPos.y, world.chunkRenderDistance, playerChunkPos);

        int aboveDistance = nearTop ? 2 : world.adjacentVerticalLayerRenderDistance;
        int belowDistance = nearBottom ? 2 : world.adjacentVerticalLayerRenderDistance;

        AddLayerPositions(world, positions, playerChunkPos.y + world.chunkHeight, aboveDistance, playerChunkPos);

        AddLayerPositions(world, positions, playerChunkPos.y - world.chunkHeight, belowDistance, playerChunkPos);

        return positions;
    }

    public static List<Vector3Int> GetChunkDataPositionsToCreate(World world, Vector3Int playerChunkPos, int playerBlockY)
    {
        List<Vector3Int> positions = new List<Vector3Int>();

        int localY = playerBlockY - playerChunkPos.y;

        bool nearTop = localY >= world.chunkHeight - world.verticalChunkEdgeRenderThreshold;
        bool nearBottom = localY < world.verticalChunkEdgeRenderThreshold;

        AddLayerPositions(world, positions, playerChunkPos.y, world.chunkRenderDistance + 1, playerChunkPos);

        int aboveDistance = nearTop ? 3 : world.adjacentVerticalLayerRenderDistance + 1;
        int belowDistance = nearBottom ? 3 : world.adjacentVerticalLayerRenderDistance + 1;

        AddLayerPositions(world, positions, playerChunkPos.y + world.chunkHeight, aboveDistance, playerChunkPos);

        AddLayerPositions(world, positions, playerChunkPos.y - world.chunkHeight, belowDistance, playerChunkPos);

        return positions;
    }

    private static void AddLayerPositions(World world, List<Vector3Int> positions, int layerY, int radius, Vector3Int playerChunkPos)
    {
        if (layerY > world.MaxChunkHeightPosition())
            return;

        if (layerY < world.MinChunkHeightPosition())
            return;

        for (int x = -radius; x <= radius; x++)
        {
            for (int z = -radius; z <= radius; z++)
            {
                Vector3Int pos = new Vector3Int(playerChunkPos.x + x * world.chunkSize, layerY, playerChunkPos.z + z * world.chunkSize);
                positions.Add(pos);
            }
        }
    }

    public static List<Vector3Int> SelectDataPositionsToCreate(WorldData worldData, List<Vector3Int> allChunkDataPositionsNeeded, Vector3Int playerPosition)
    {
        return allChunkDataPositionsNeeded
            .Where(pos => worldData.chunkDataDictionary.ContainsKey(pos) == false)
            .GroupBy(pos => new Vector2Int(pos.x, pos.z))
            .OrderBy(group =>
            {
                int dx = group.Key.x - playerPosition.x;
                int dz = group.Key.y - playerPosition.z;
                return dx * dx + dz * dz;
            })
            .ThenBy(group => group.Key.x)
            .ThenBy(group => group.Key.y)
            .SelectMany(group => group.OrderByDescending(pos => pos.y))
            .ToList();
    }

    public static List<Vector3Int> SelectPositionsToCreate(WorldData worldData, List<Vector3Int> allChunkPositionsNeeded, Vector3Int playerPosition)
    {
        return allChunkPositionsNeeded
            .Where(pos => worldData.chunkDictionary.ContainsKey(pos) == false)
            .GroupBy(pos => new Vector2Int(pos.x, pos.z))
            .OrderBy(group =>
            {
                int dx = group.Key.x - playerPosition.x;
                int dz = group.Key.y - playerPosition.z;
                return dx * dx + dz * dz;
            })
            .ThenBy(group => group.Key.x)
            .ThenBy(group => group.Key.y)
            .SelectMany(group => group.OrderByDescending(pos => pos.y))
            .ToList();
    }

    public static List<Vector3Int> GetUnneededChunks(WorldData worldData, HashSet<Vector3Int> allChunkPositionsNeeded)
    {
        List<Vector3Int> positionsToRemove = new List<Vector3Int>();
        foreach (var pos in worldData.chunkDictionary.Keys
            .Where(pos => allChunkPositionsNeeded.Contains(pos) == false))
        {
            if (worldData.chunkDictionary.ContainsKey(pos))
            {
                positionsToRemove.Add(pos);
            }
        }

        return positionsToRemove;
    }

    public static List<Vector3Int> GetUnneededData(WorldData worldData, HashSet<Vector3Int> allChunkDataPositionsNeeded)
    {
        return worldData.chunkDataDictionary.Keys
            .Where(pos => allChunkDataPositionsNeeded.Contains(pos) == false)
            .ToList();
    }

    public static void RemoveChunk(World world, Vector3Int pos)
    {
        ChunkRenderer chunkRenderer = null;
        if (world.worldData.chunkDictionary.TryGetValue(pos, out chunkRenderer))
        {
            world.worldRenderer.RemoveChunk(chunkRenderer);
            world.worldData.chunkDictionary.Remove(pos);
        }
    }

    public static void RemoveChunkData(World world, Vector3Int pos)
    {
        if (world.worldData.chunkDataDictionary.TryGetValue(pos, out ChunkData chunkData))
        {
            if (chunkData.modifiedByPlayer)
            {
                WorldDataSaveSystem.Save(world.worldName, chunkData);
            }

            world.worldData.chunkDataDictionary.TryRemove(pos, out _);
        }

        world.worldData.queuedChunkData.Remove(pos);
        world.worldData.queuedMeshSections.RemoveWhere(key => key.chunkPos == pos);
        world.worldData.queuedLighting.Remove(pos);
        world.worldData.queuedPriorityLighting.Remove(pos);
        world.worldData.lightReadyChunks.Remove(pos);
    }

    public static void SetBlock(World worldReference, Vector3Int worldBlockPosition, BlockType blockType)
    {
        ChunkData chunkData = GetChunkData(worldReference, worldBlockPosition);

        if (chunkData == null)
            return;

        Vector3Int localPosition = Chunk.GetBlockInChunkCoordinates(chunkData, worldBlockPosition);

        Chunk.SetBlock(chunkData, localPosition, blockType);
    }

    public static void SetSkyLight(World worldReference, Vector3Int worldBlockPosition, byte lightLevel)
    {
        ChunkData chunkData = GetChunkData(worldReference, worldBlockPosition);
        if (chunkData != null)
        {
            Vector3Int localPosition = Chunk.GetBlockInChunkCoordinates(chunkData, worldBlockPosition);
            Chunk.SetSkyLight(chunkData, localPosition, lightLevel);
        }
    }

    public static void SetBlockLight(World worldReference, Vector3Int worldBlockPosition, byte lightLevel)
    {
        ChunkData chunkData = GetChunkData(worldReference, worldBlockPosition);
        if (chunkData != null)
        {
            Vector3Int localPosition = Chunk.GetBlockInChunkCoordinates(chunkData, worldBlockPosition);
            Chunk.SetBlockLight(chunkData, localPosition, lightLevel);
        }
    }

    public static BlockType GetBlock(World worldReference, Vector3Int worldBlockPosition)
    {
        ChunkData chunkData = GetChunkData(worldReference, worldBlockPosition);

        if (chunkData == null)
            return BlockType.Nothing;

        Vector3Int localPos = Chunk.GetBlockInChunkCoordinates(chunkData, worldBlockPosition);

        return Chunk.GetBlockFromChunkCoordinates(chunkData, localPos);
    }

    public static byte GetSkyLight(World worldReference, Vector3Int worldBlockPosition)
    {
        ChunkData chunkData = GetChunkData(worldReference, worldBlockPosition);

        if (chunkData == null)
            return 0;

        Vector3Int localPos = Chunk.GetBlockInChunkCoordinates(chunkData, worldBlockPosition);

        return Chunk.GetSkyLightFromChunkCoordinates(chunkData, localPos);
    }

    public static byte GetBlockLight(World worldReference, Vector3Int worldBlockPosition)
    {
        ChunkData chunkData = GetChunkData(worldReference, worldBlockPosition);

        if (chunkData == null)
            return 0;

        Vector3Int localPos = Chunk.GetBlockInChunkCoordinates(chunkData, worldBlockPosition);

        return Chunk.GetBlockLightFromChunkCoordinates(chunkData, localPos);
    }

    public static byte GetLight(World worldReference, Vector3Int worldBlockPosition)
    {
        byte skyLight = GetSkyLight(worldReference, worldBlockPosition);
        byte blockLight = GetBlockLight(worldReference, worldBlockPosition);

        return (byte)Mathf.Max(skyLight, blockLight);
    }

    public static ChunkData GetChunkData(World worldReference, Vector3Int worldBlockPosition)
    {
        Vector3Int chunkPosition = ChunkPositionFromBlockCoords(worldReference, worldBlockPosition);

        worldReference.worldData.chunkDataDictionary.TryGetValue(chunkPosition, out ChunkData containerChunk);

        return containerChunk;
    }

    public static ChunkRenderer GetChunk(World worldReference, Vector3Int worldPosition)
    {
        if (worldReference.worldData.chunkDictionary.ContainsKey(worldPosition))
        {
            return worldReference.worldData.chunkDictionary[worldPosition];
        }
        return null;
    }

    public static BiomeGenerator GetBiomeGenerator(World worldReference, Vector3Int worldPosition)
    {
        return worldReference.terrainGenerator.GetBiomeGeneratorFromPosition(worldPosition);
    }

    public static int GetSurfaceHeight(World worldReference, Vector3Int worldPosition)
    {
        return  worldReference.terrainGenerator.GetTerrainHeight(worldPosition);
    }
}
