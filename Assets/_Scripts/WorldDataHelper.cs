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
            y = Mathf.FloorToInt(worldPosition.y / (float)world.chunkSize) * world.chunkSize,
            z = Mathf.FloorToInt(worldPosition.z / (float)world.chunkSize) * world.chunkSize,
        };
    }

    public static List<Vector3Int> GetChunkPositionsAroundPlayer(World world, Vector3Int playerChunkPosition)
    {
        int startX = playerChunkPosition.x - (world.chunkRenderDistanceHorizontal) * world.chunkSize;
        int startZ = playerChunkPosition.z - (world.chunkRenderDistanceHorizontal) * world.chunkSize;
        
        int endX = playerChunkPosition.x + (world.chunkRenderDistanceHorizontal) * world.chunkSize;
        int endZ = playerChunkPosition.z + (world.chunkRenderDistanceHorizontal) * world.chunkSize;

        List<Vector3Int> chunkPositionToCreate = new List<Vector3Int>();
        for (int x = startX; x <= endX; x += world.chunkSize)
        {
            for (int z = startZ; z <= endZ; z += world.chunkSize)
            {
                chunkPositionToCreate.Add(new Vector3Int(x, 0, z));
                if (Mathf.Abs(playerChunkPosition.x - x) <= (world.chunkRenderDistanceVertical) * world.chunkSize
                    && Mathf.Abs(playerChunkPosition.z - z) <= (world.chunkRenderDistanceVertical) * world.chunkSize)
                {
                    int startY = world.MaxChunkHeightPosition();
                    int endY = playerChunkPosition.y - (world.chunkRenderDistanceVertical) * world.chunkSize;
                    endY = Mathf.Max(endY, world.MinChunkHeightPosition());
                    for (int y = startY; y >= endY; y -= world.chunkSize)
                    {
                        if (y != 0)
                            chunkPositionToCreate.Add(new Vector3Int(x, y, z));
                    }
                }
            }
        }

        return chunkPositionToCreate;
    }

    public static List<Vector3Int> GetDataPositionsAroundPlayer(World world, Vector3Int playerChunkPosition)
    {
        int startX = playerChunkPosition.x - (world.chunkRenderDistanceHorizontal + 1) * world.chunkSize;
        int startZ = playerChunkPosition.z - (world.chunkRenderDistanceHorizontal + 1) * world.chunkSize;

        int endX = playerChunkPosition.x + (world.chunkRenderDistanceHorizontal + 1) * world.chunkSize;
        int endZ = playerChunkPosition.z + (world.chunkRenderDistanceHorizontal + 1) * world.chunkSize;

        List<Vector3Int> chunkDataPositionToCreate = new List<Vector3Int>();
        for (int x = startX; x <= endX; x += world.chunkSize)
        {
            for (int z = startZ; z <= endZ; z += world.chunkSize)
            {
                chunkDataPositionToCreate.Add(new Vector3Int(x, 0, z));
                if (Mathf.Abs(playerChunkPosition.x - x) <= (world.chunkRenderDistanceVertical + 1) * world.chunkSize
                    && Mathf.Abs(playerChunkPosition.z - z) <= (world.chunkRenderDistanceVertical + 1) * world.chunkSize)
                {
                    int endY = playerChunkPosition.y - (world.chunkRenderDistanceVertical + 1) * world.chunkSize;
                    endY = Mathf.Max(world.MinChunkHeightPosition(), endY);
                    for (int y = world.MaxChunkHeightPosition(); y >= endY; y -= world.chunkSize)
                    {
                        if (y != 0)
                        {
                            chunkDataPositionToCreate.Add(new Vector3Int(x, y, z));
                        }
                    }
                }
            }
        }

        return chunkDataPositionToCreate;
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

    #region New Increamental Data Load
    public static List<Vector3Int> GetChunkPositionsToCreate(World world, Vector3Int playerPosition, Vector3Int delta)
    {
        HashSet<Vector3Int> positions = new HashSet<Vector3Int>();

        int chunkSize = world.chunkSize;
        int horizontal = world.chunkRenderDistanceHorizontal;
        int vertical = world.chunkRenderDistanceVertical;

        // RIGHT
        if (delta.x > 0)
        {
            int x = playerPosition.x + horizontal * chunkSize;

            for (int z = playerPosition.z - horizontal * chunkSize; z <= playerPosition.z + horizontal * chunkSize; z += chunkSize)
            {
                AddChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        // LEFT
        else if (delta.x < 0)
        {
            int x = playerPosition.x - horizontal * chunkSize;

            for (int z = playerPosition.z - horizontal * chunkSize; z <= playerPosition.z + horizontal * chunkSize; z += chunkSize)
            {
                AddChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        // FORWARD
        if (delta.z > 0)
        {
            int z = playerPosition.z + horizontal * chunkSize;

            for (int x = playerPosition.x - horizontal * chunkSize; x <= playerPosition.x + horizontal * chunkSize; x += chunkSize)
            {
                AddChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        // BACKWARD
        else if (delta.z < 0)
        {
            int z = playerPosition.z - horizontal * chunkSize;

            for (int x = playerPosition.x - horizontal * chunkSize; x <= playerPosition.x + horizontal * chunkSize; x += chunkSize)
            {
                AddChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        return positions.ToList()
            .OrderBy(pos => {
                int dx = pos.x - playerPosition.x;
                int dz = pos.z - playerPosition.z;
                return dx * dx + dz * dz;
            })
            .ThenByDescending(pos => pos.y)
            .ToList();
    }

    public static List<Vector3Int> GetChunkDataPositionsToCreate(World world, Vector3Int playerPosition, Vector3Int delta)
    {
        HashSet<Vector3Int> positions = new HashSet<Vector3Int>();

        int chunkSize = world.chunkSize;
        int horizontal = world.chunkRenderDistanceHorizontal + 1;
        int vertical = world.chunkRenderDistanceVertical + 1;

        // RIGHT
        if (delta.x > 0)
        {
            int x = playerPosition.x + horizontal * chunkSize;

            for (int z = playerPosition.z - horizontal * chunkSize; z <= playerPosition.z + horizontal * chunkSize; z += chunkSize)
            {
                AddChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        // LEFT
        else if (delta.x < 0)
        {
            int x = playerPosition.x - horizontal * chunkSize;

            for (int z = playerPosition.z - horizontal * chunkSize; z <= playerPosition.z + horizontal * chunkSize; z += chunkSize)
            {
                AddChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        // FORWARD
        if (delta.z > 0)
        {
            int z = playerPosition.z + horizontal * chunkSize;

            for (int x = playerPosition.x - horizontal * chunkSize; x <= playerPosition.x + horizontal * chunkSize; x += chunkSize)
            {
                AddChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        // BACKWARD
        else if (delta.z < 0)
        {
            int z = playerPosition.z - horizontal * chunkSize;

            for (int x = playerPosition.x - horizontal * chunkSize; x <= playerPosition.x + horizontal * chunkSize; x += chunkSize)
            {
                AddChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        return positions.ToList()
            .OrderBy(pos => {
                int dx = pos.x - playerPosition.x;
                int dz = pos.z - playerPosition.z;
                return dx * dx + dz * dz;
            })
            .ThenByDescending(pos => pos.y)
            .ToList();
    }

    private static void AddChunkColumn(World world, HashSet<Vector3Int> positions, int x, int z, int playerY, int verticalRenderDistance)
    {
        int chunkSize = world.chunkSize;

        bool underground = playerY < 0;

        // surface
        if (!underground)
        {
            positions.Add(new Vector3Int(x, 0, z));
            int startY = world.MaxChunkHeightPosition();
            int endY = -verticalRenderDistance * chunkSize;

            for (int y = startY; y >= endY; y -= chunkSize)
            {
                positions.Add(new Vector3Int(x, y, z));
            }
        }

        // underground
        else
        {
            int startY = playerY + verticalRenderDistance * chunkSize;
            int endY = playerY - verticalRenderDistance * chunkSize;

            startY = Mathf.Min(startY, world.MaxChunkHeightPosition());
            endY = Mathf.Max(endY, world.MinChunkHeightPosition());

            for (int y = startY; y >= endY; y -= chunkSize)
            {
                Vector3Int pos = new Vector3Int(x, y, z);

                positions.Add(pos);
            }
        }
    }

    public static List<Vector3Int> GetChunkPositionsToRemove(World world, Vector3Int playerPosition, Vector3Int delta)
    {
        HashSet<Vector3Int> positions = new HashSet<Vector3Int>();

        int chunkSize = world.chunkSize;

        int horizontal = world.chunkRenderDistanceHorizontal;

        int vertical = world.chunkRenderDistanceVertical;

        // RIGHT
        if (delta.x > 0)
        {
            int x = playerPosition.x - (horizontal + 1) * chunkSize;

            for (int z = playerPosition.z - horizontal * chunkSize; z <= playerPosition.z + horizontal * chunkSize; z += chunkSize)
            {
                RemoveChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        // LEFT
        else if (delta.x < 0)
        {
            int x = playerPosition.x + (horizontal + 1) * chunkSize;

            for (int z = playerPosition.z - horizontal * chunkSize; z <= playerPosition.z + horizontal * chunkSize; z += chunkSize)
            {
                RemoveChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        // FORWARD
        if (delta.z > 0)
        {
            int z = playerPosition.z - (horizontal + 1) * chunkSize;

            for (int x = playerPosition.x - horizontal * chunkSize; x <= playerPosition.x + horizontal * chunkSize; x += chunkSize)
            {
                RemoveChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        // BACKWARD
        else if (delta.z < 0)
        {
            int z = playerPosition.z + (horizontal + 1) * chunkSize;

            for (int x = playerPosition.x - horizontal * chunkSize; x <= playerPosition.x + horizontal * chunkSize; x += chunkSize)
            {
                RemoveChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        return positions.ToList()
            .OrderBy(pos => {
                int dx = pos.x - playerPosition.x;
                int dz = pos.z - playerPosition.z;
                return dx * dx + dz * dz;
            })
            .ThenByDescending(pos => pos.y)
            .ToList();
    }

    public static List<Vector3Int> GetChunkDataPositionsToRemove(World world, Vector3Int playerPosition, Vector3Int delta)
    {
        HashSet<Vector3Int> positions = new HashSet<Vector3Int>();

        int chunkSize = world.chunkSize;

        int horizontal = world.chunkRenderDistanceHorizontal + 1;

        int vertical = world.chunkRenderDistanceVertical + 1;

        // RIGHT
        if (delta.x > 0)
        {
            int x = playerPosition.x - (horizontal + 1) * chunkSize;

            for (int z = playerPosition.z - horizontal * chunkSize; z <= playerPosition.z + horizontal * chunkSize; z += chunkSize)
            {
                RemoveChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        // LEFT
        else if (delta.x < 0)
        {
            int x = playerPosition.x + (horizontal + 1) * chunkSize;

            for (int z = playerPosition.z - horizontal * chunkSize; z <= playerPosition.z + horizontal * chunkSize; z += chunkSize)
            {
                RemoveChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        // FORWARD
        if (delta.z > 0)
        {
            int z = playerPosition.z - (horizontal + 1) * chunkSize;

            for (int x = playerPosition.x - horizontal * chunkSize; x <= playerPosition.x + horizontal * chunkSize; x += chunkSize)
            {
                RemoveChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        // BACKWARD
        else if (delta.z < 0)
        {
            int z = playerPosition.z + (horizontal + 1) * chunkSize;

            for (int x = playerPosition.x - horizontal * chunkSize; x <= playerPosition.x + horizontal * chunkSize; x += chunkSize)
            {
                RemoveChunkColumn(world, positions, x, z, playerPosition.y, vertical);
            }
        }

        return positions.ToList()
            .OrderBy(pos => {
                int dx = pos.x - playerPosition.x;
                int dz = pos.z - playerPosition.z;
                return dx * dx + dz * dz;
            })
            .ThenByDescending(pos => pos.y)
            .ToList();
    }

    private static void RemoveChunkColumn(World world, HashSet<Vector3Int> positions, int x, int z, int playerY, int verticalRenderDistance)
    {
        AddChunkColumn(world, positions, x, z, playerY, verticalRenderDistance);
    }

    #endregion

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
            if (chunkData.modifiedByPlayer == true)
            {
                WorldDataSaveSystem.Save(world.worldName, chunkData);
            }

            world.worldData.chunkDataDictionary.Remove(pos);
        }

        world.worldData.queuedChunkData.Remove(pos);
        world.worldData.queuedMeshes.Remove(pos);
        world.worldData.queuedLighting.Remove(pos);
        world.worldData.lightReadyChunks.Remove(pos);
    }

    public static void SetBlock(World worldReference, Vector3Int worldBlockPosition, BlockType blockType)
    {
        ChunkData chunkData = GetChunkData(worldReference, worldBlockPosition);
        if (chunkData != null)
        {
            Vector3Int localPosition = Chunk.GetBlockInChunkCoordinates(chunkData, worldBlockPosition);
            Chunk.SetBlock(chunkData, localPosition, blockType);
        }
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
        return worldReference.GetBlockFromChunkCoordinates(worldBlockPosition.x, worldBlockPosition.y, worldBlockPosition.z);
    }

    public static byte GetSkyLight(World worldReference, Vector3Int worldBlockPosition)
    {
        return worldReference.GetSkyLightFromChunkCoordinates(worldBlockPosition.x, worldBlockPosition.y, worldBlockPosition.z);
    }

    public static byte GetLight(World worldReference, Vector3Int worldBlockPosition)
    {
        byte skyLight = GetSkyLight(worldReference, worldBlockPosition);
        byte blockLight = GetBlockLight(worldReference, worldBlockPosition);

        return (byte)Mathf.Max(skyLight, blockLight);
    }

    public static byte GetBlockLight(World worldReference, Vector3Int worldBlockPosition)
    {
        return worldReference.GetBlockLightFromChunkCoordinates(worldBlockPosition.x, worldBlockPosition.y, worldBlockPosition.z);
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
}
