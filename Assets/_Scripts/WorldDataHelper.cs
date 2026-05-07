using System;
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

    public static List<Vector3Int> GetChunkPositionsAroundPlayer(World world, Vector3Int playerPosition)
    {
        int startX = playerPosition.x - (world.chunkRenderDistanceHorizon) * world.chunkSize;
        int startY = playerPosition.y - (world.chunkRenderDistanceVertical) * world.chunkSize;
        int startZ = playerPosition.z - (world.chunkRenderDistanceHorizon) * world.chunkSize;
        
        
        int endX = playerPosition.x + (world.chunkRenderDistanceHorizon) * world.chunkSize;
        int endY = playerPosition.y + (world.chunkRenderDistanceVertical) * world.chunkSize;
        int endZ = playerPosition.z + (world.chunkRenderDistanceHorizon) * world.chunkSize;

        List<Vector3Int> chunkPositionToCreate = new List<Vector3Int>();
        for (int x = startX; x <= endX; x += world.chunkSize)
        {
            for (int y = startY; y <= endY; y += world.chunkSize)
            {
                for (int z = startZ; z <= endZ; z += world.chunkSize)
                {
                    var chunkPos = ChunkPositionFromBlockCoords(world, new Vector3Int(x, y, z));
                    chunkPositionToCreate.Add(chunkPos);
                }
            }
        }

        return chunkPositionToCreate;
    }

    public static List<Vector3Int> GetDataPositionsAroundPlayer(World world, Vector3Int playerPosition)
    {
        int startX = playerPosition.x - (world.chunkRenderDistanceHorizon + 1) * world.chunkSize;
        int startY = playerPosition.y - (world.chunkRenderDistanceVertical + 1) * world.chunkSize;
        int startZ = playerPosition.z - (world.chunkRenderDistanceHorizon + 1) * world.chunkSize;


        int endX = playerPosition.x + (world.chunkRenderDistanceHorizon + 1) * world.chunkSize;
        int endY = playerPosition.y + (world.chunkRenderDistanceVertical + 1) * world.chunkSize;
        int endZ = playerPosition.z + (world.chunkRenderDistanceHorizon + 1) * world.chunkSize;

        List<Vector3Int> chunkDataPositionToCreate = new List<Vector3Int>();
        for (int x = startX; x <= endX; x += world.chunkSize)
        {
            for (int y = startY; y <= endY; y += world.chunkSize)
            {
                for (int z = startZ; z <= endZ; z += world.chunkSize)
                {
                    var chunkPos = ChunkPositionFromBlockCoords(world, new Vector3Int(x, y, z));
                    chunkDataPositionToCreate.Add(chunkPos);
                }
            }
        }

        return chunkDataPositionToCreate;
    }

    public static List<Vector3Int> SelectDataPositionsToCreate(WorldData worldData, List<Vector3Int> allChunkDataPositionsNeeded, Vector3Int playerPosition)
    {
        return allChunkDataPositionsNeeded
            .Where(pos => worldData.chunkDataDictionary.ContainsKey(pos) == false)
            //.OrderBy(pos => (pos - playerPosition).sqrMagnitude)
            .ToList();
    }

    public static List<Vector3Int> SelectPositionsToCreate(WorldData worldData, List<Vector3Int> allChunkPositionsNeeded, Vector3Int playerPosition)
    {
        return allChunkPositionsNeeded
            .Where(pos => worldData.chunkDictionary.ContainsKey(pos) == false)
            //.OrderBy(pos => (pos - playerPosition).sqrMagnitude)
            .ToList();
    }

    public static List<Vector3Int> GetUnneededChunks(WorldData worldData, List<Vector3Int> allChunkPositionsNeeded)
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

    public static List<Vector3Int> GetUnneededData(WorldData worldData, List<Vector3Int> allChunkDataPositionsNeeded)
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
        ChunkData chunkData = world.worldData.chunkDataDictionary[pos];
        if (chunkData.modifiedByPlayer == true)
        {
            WorldDataSaveSystem.Save(world.worldName, chunkData);
        }
        world.worldData.chunkDataDictionary.Remove(pos);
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

    public static ChunkData GetChunkData(World worldReference, Vector3Int worldBlockPosition)
    {
        Vector3Int chunkPosition = ChunkPositionFromBlockCoords(worldReference, worldBlockPosition);

        ChunkData containerChunk = null;

        worldReference.worldData.chunkDataDictionary.TryGetValue(chunkPosition, out containerChunk);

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
