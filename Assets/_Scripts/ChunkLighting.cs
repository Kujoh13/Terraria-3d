using System.Collections.Generic;
using UnityEngine;

public static class ChunkLighting
{
    private struct LightNode
    {
        public Vector3Int position;
        public byte light;

        public LightNode(Vector3Int position, byte light)
        {
            this.position = position;
            this.light = light;
        }
    }

    private static readonly Vector3Int[] directions =
    {
        Vector3Int.forward,
        Vector3Int.back,
        Vector3Int.left,
        Vector3Int.right,
        Vector3Int.up,
        Vector3Int.down
    };

    private static readonly Vector3Int[] horizontalDirections =
    {
        Vector3Int.forward,
        Vector3Int.back,
        Vector3Int.left,
        Vector3Int.right
    };

    public static void CalculateLighting(ChunkData chunk)
    {
        ClearChunkLight(chunk);

        Queue<LightNode> skyQueue = new Queue<LightNode>();
        Queue<LightNode> blockQueue = new Queue<LightNode>();

        InitializeSkyLight(chunk, skyQueue);
        PropagateSkyLight(chunk.worldReference, skyQueue);

        InitializeBlockLight(chunk, blockQueue);
        PropagateBlockLight(chunk.worldReference, blockQueue);
    }

    private static void ClearChunkLight(ChunkData chunk)
    {
        World world = chunk.worldReference;

        for (int x = 0; x < chunk.chunkSize; x++)
        {
            for (int y = 0; y < chunk.chunkHeight; y++)
            {
                for (int z = 0; z < chunk.chunkSize; z++)
                {
                    Vector3Int worldPos = chunk.worldPosition + new Vector3Int(x, y, z);

                    WorldDataHelper.SetSkyLight(world, worldPos, 0);
                    WorldDataHelper.SetBlockLight(world, worldPos, 0);
                }
            }
        }
    }

    private static void InitializeSkyLight(ChunkData chunk, Queue<LightNode> queue)
    {
        World world = chunk.worldReference;
        int size = chunk.chunkSize;

        int chunkMinY = chunk.worldPosition.y;
        int chunkMaxY = chunk.worldPosition.y + world.chunkHeight - 1;
        int worldTopY = world.MaxChunkHeightPosition() + world.chunkHeight - 1;

        for (int x = 0; x < size; x++)
        {
            for (int z = 0; z < size; z++)
            {
                int worldX = chunk.worldPosition.x + x;
                int worldZ = chunk.worldPosition.z + z;

                int highestBlockingY = world.GetLightHeight(worldX, worldZ);

                // This chunk is fully below the highest full skylight blocker.
                // It cannot receive direct vertical skylight.
                if (chunkMaxY <= highestBlockingY)
                    continue;

                int lowestDirectSkyY = Mathf.Max(chunkMinY, highestBlockingY + 1);

                int light;

                if (chunkMaxY >= worldTopY)
                {
                    light = 15;
                }
                else
                {
                    Vector3Int abovePos = new Vector3Int(worldX, chunkMaxY + 1, worldZ);

                    byte aboveLight = WorldDataHelper.GetSkyLight(world, abovePos);
                    BlockType aboveBlock = WorldDataHelper.GetBlock(world, abovePos);

                    light = aboveLight - GetVerticalSkyLightLoss(aboveBlock);

                    if (light < 0)
                        light = 0;
                }

                for (int y = chunkMaxY; y >= lowestDirectSkyY; y--)
                {
                    if (light <= 0)
                        break;

                    Vector3Int worldPos = new Vector3Int(worldX, y, worldZ);
                    BlockType block = WorldDataHelper.GetBlock(world, worldPos);

                    if (BlocksLightCompletely(block))
                        break;

                    byte lightByte = (byte)light;

                    WorldDataHelper.SetSkyLight(world, worldPos, lightByte);

                    if (ShouldQueueForSkySpread(world, worldPos, lightByte))
                    {
                        queue.Enqueue(new LightNode(worldPos, lightByte));
                    }

                    light -= GetVerticalSkyLightLoss(block);

                    if (light < 0)
                        light = 0;
                }
            }
        }
    }

    private const int MaxBlockLightRadius = 15;

    private static void InitializeBlockLight(ChunkData chunk, Queue<LightNode> queue)
    {
        World world = chunk.worldReference;

        int minX = chunk.worldPosition.x - MaxBlockLightRadius;
        int maxX = chunk.worldPosition.x + chunk.chunkSize - 1 + MaxBlockLightRadius;

        int minY = Mathf.Max(
            world.MinChunkHeightPosition(),
            chunk.worldPosition.y - MaxBlockLightRadius);

        int maxY = Mathf.Min(
            world.MaxChunkHeightPosition() + world.chunkHeight - 1,
            chunk.worldPosition.y + chunk.chunkHeight - 1 + MaxBlockLightRadius);

        int minZ = chunk.worldPosition.z - MaxBlockLightRadius;
        int maxZ = chunk.worldPosition.z + chunk.chunkSize - 1 + MaxBlockLightRadius;

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                for (int z = minZ; z <= maxZ; z++)
                {
                    Vector3Int worldPos = new Vector3Int(x, y, z);

                    BlockType block = WorldDataHelper.GetBlock(world, worldPos);

                    int emission = BlockDataManager.GetBlockEmission(block);

                    if (emission <= 0)
                        continue;

                    byte light = (byte)emission;

                    WorldDataHelper.SetBlockLight(world, worldPos, light);
                    queue.Enqueue(new LightNode(worldPos, light));
                }
            }
        }
    }

    private static void PropagateSkyLight(World world, Queue<LightNode> queue)
    {
        while (queue.Count > 0)
        {
            LightNode node = queue.Dequeue();

            if (node.light <= 1)
                continue;

            foreach (Vector3Int dir in directions)
            {
                Vector3Int neighbourPos = node.position + dir;

                BlockType neighbourBlock = WorldDataHelper.GetBlock(world, neighbourPos);

                if (BlocksLightCompletely(neighbourBlock))
                    continue;

                int loss = GetSpreadSkyLightLoss(neighbourBlock);
                int newLight = node.light - loss;

                if (newLight <= 0)
                    continue;

                byte currentNeighbourLight =
                    WorldDataHelper.GetSkyLight(world, neighbourPos);

                if (currentNeighbourLight >= newLight)
                    continue;

                byte newLightByte = (byte)newLight;

                WorldDataHelper.SetSkyLight(world, neighbourPos, newLightByte);

                queue.Enqueue(new LightNode(neighbourPos, newLightByte));
            }
        }
    }

    private static void PropagateBlockLight(World world, Queue<LightNode> queue)
    {
        while (queue.Count > 0)
        {
            LightNode node = queue.Dequeue();

            if (node.light <= 1)
                continue;

            foreach (Vector3Int dir in directions)
            {
                Vector3Int neighbourPos = node.position + dir;

                BlockType neighbourBlock = WorldDataHelper.GetBlock(world, neighbourPos);

                if (BlocksLightCompletely(neighbourBlock))
                    continue;

                int loss = GetBlockLightSpreadLoss(neighbourBlock);
                int newLight = node.light - loss;

                if (newLight <= 0)
                    continue;

                byte currentNeighbourLight = WorldDataHelper.GetBlockLight(world, neighbourPos);

                if (currentNeighbourLight >= newLight)
                    continue;

                byte newLightByte = (byte)newLight;

                WorldDataHelper.SetBlockLight(world, neighbourPos, newLightByte);

                queue.Enqueue(new LightNode(neighbourPos, newLightByte));
            }
        }
    }

    private static bool ShouldQueueForSkySpread(World world, Vector3Int pos, byte light)
    {
        if (light <= 1)
            return false;

        foreach (Vector3Int dir in horizontalDirections)
        {
            Vector3Int neighbourPos = pos + dir;

            BlockType neighbourBlock = WorldDataHelper.GetBlock(world, neighbourPos);

            if (BlocksLightCompletely(neighbourBlock))
                continue;

            byte neighbourLight = WorldDataHelper.GetSkyLight(world, neighbourPos);

            int possibleLight = light - GetSpreadSkyLightLoss(neighbourBlock);

            if (possibleLight > neighbourLight)
                return true;
        }

        return false;
    }

    private static int GetVerticalSkyLightLoss(BlockType blockType)
    {
        switch (blockType)
        {
            case BlockType.Air:
                return 0;

            case BlockType.Water:
                return 1;

            case BlockType.Forest_Tree_Leaf:
            case BlockType.Jungle_Tree_Leaf:
                return 1;

            default:
                return 0;
        }
    }

    private static int GetSpreadSkyLightLoss(BlockType blockType)
    {
        switch (blockType)
        {
            case BlockType.Air:
                return 1;

            case BlockType.Water:
                return 1;

            case BlockType.Forest_Tree_Leaf:
            case BlockType.Jungle_Tree_Leaf:
                return 2;

            default:
                return 1;
        }
    }

    private static int GetBlockLightSpreadLoss(BlockType blockType)
    {
        switch (blockType)
        {
            case BlockType.Water:
                return 2;

            case BlockType.Forest_Tree_Leaf:
            case BlockType.Jungle_Tree_Leaf:
                return 2;

            case BlockType.Air:
                return 1;

            default:
                return 1;
        }
    }

    private static bool BlocksLightCompletely(BlockType blockType)
    {
        if (blockType == BlockType.Air)
            return false;

        if (blockType == BlockType.Water)
            return false;

        if (blockType == BlockType.Torch)
            return false;

        if (blockType == BlockType.Forest_Tree_Leaf || blockType == BlockType.Jungle_Tree_Leaf)
            return false;

        if (blockType == BlockType.Nothing)
            return true;

        return BlockDataManager.blockTextureDataDictionary[(int)blockType].isSolid;
    }
}