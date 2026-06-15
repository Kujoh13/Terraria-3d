using System.Collections.Generic;
using UnityEngine;
using System.Diagnostics;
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
        //Stopwatch stopwatch = Stopwatch.StartNew();

        ClearChunkLight(chunk);
        //long clearMs = stopwatch.ElapsedMilliseconds;

        Queue<LightNode> skyQueue = new Queue<LightNode>();
        Queue<LightNode> blockQueue = new Queue<LightNode>();

        InitializeSkyLight(chunk, skyQueue);
        //long initSkyMs = stopwatch.ElapsedMilliseconds;

        SeedSkyLightFromNeighbours(chunk, skyQueue);

        PropagateSkyLight(chunk, skyQueue);
        //long propSkyMs = stopwatch.ElapsedMilliseconds;

        InitializeBlockLight(chunk, blockQueue);
        //long initBlockMs = stopwatch.ElapsedMilliseconds;

        SeedBlockLightFromNeighbours(chunk, blockQueue);

        PropagateBlockLight(chunk, blockQueue);
        //long propBlockMs = stopwatch.ElapsedMilliseconds;

        //stopwatch.Stop();

        //UnityEngine.Debug.Log(
        //    $"Lighting {chunk.worldPosition} " +
        //    $"Clear: {clearMs} ms, " +
        //    $"InitSky: {initSkyMs - clearMs} ms, " +
        //    $"PropSky: {propSkyMs - initSkyMs} ms, " +
        //    $"InitBlock: {initBlockMs - propSkyMs} ms, " +
        //    $"PropBlock: {propBlockMs - initBlockMs} ms, " +
        //    $"Total: {propBlockMs} ms"
        //);
    }

    private static void SeedSkyLightFromNeighbours(ChunkData chunk, Queue<LightNode> queue)
    {
        World world = chunk.worldReference;

        for (int x = 0; x < chunk.chunkSize; x++)
        {
            for (int y = 0; y < chunk.chunkHeight; y++)
            {
                for (int z = 0; z < chunk.chunkSize; z++)
                {
                    bool isBorder =
                        x == 0 ||
                        x == chunk.chunkSize - 1 ||
                        y == 0 ||
                        y == chunk.chunkHeight - 1 ||
                        z == 0 ||
                        z == chunk.chunkSize - 1;

                    if (!isBorder)
                        continue;

                    Vector3Int worldPos = chunk.worldPosition + new Vector3Int(x, y, z);

                    BlockType currentBlock = WorldDataHelper.GetBlock(world, worldPos);

                    if (BlocksLightCompletely(currentBlock))
                        continue;

                    foreach (Vector3Int dir in directions)
                    {
                        Vector3Int neighbourPos = worldPos + dir;

                        if (IsInsideChunk(chunk, neighbourPos))
                            continue;

                        byte neighbourLight = WorldDataHelper.GetSkyLight(world, neighbourPos);

                        if (neighbourLight <= 1)
                            continue;

                        int loss = GetSpreadSkyLightLoss(currentBlock);
                        int newLight = neighbourLight - loss;

                        if (newLight <= 0)
                            continue;

                        byte currentLight = WorldDataHelper.GetSkyLight(world, worldPos);

                        if (currentLight >= newLight)
                            continue;

                        byte newLightByte = (byte)newLight;

                        WorldDataHelper.SetSkyLight(world, worldPos, newLightByte);
                        queue.Enqueue(new LightNode(worldPos, newLightByte));
                    }
                }
            }
        }
    }

    private static void SeedBlockLightFromNeighbours(ChunkData chunk, Queue<LightNode> queue)
    {
        World world = chunk.worldReference;

        for (int x = 0; x < chunk.chunkSize; x++)
        {
            for (int y = 0; y < chunk.chunkHeight; y++)
            {
                for (int z = 0; z < chunk.chunkSize; z++)
                {
                    bool isBorder =
                        x == 0 ||
                        x == chunk.chunkSize - 1 ||
                        y == 0 ||
                        y == chunk.chunkHeight - 1 ||
                        z == 0 ||
                        z == chunk.chunkSize - 1;

                    if (!isBorder)
                        continue;

                    Vector3Int worldPos = chunk.worldPosition + new Vector3Int(x, y, z);

                    BlockType currentBlock = WorldDataHelper.GetBlock(world, worldPos);

                    if (BlocksLightCompletely(currentBlock))
                        continue;

                    foreach (Vector3Int dir in directions)
                    {
                        Vector3Int neighbourPos = worldPos + dir;

                        if (IsInsideChunk(chunk, neighbourPos))
                            continue;

                        byte neighbourLight = WorldDataHelper.GetBlockLight(world, neighbourPos);

                        if (neighbourLight <= 1)
                            continue;

                        int loss = GetBlockLightSpreadLoss(currentBlock);
                        int newLight = neighbourLight - loss;

                        if (newLight <= 0)
                            continue;

                        byte currentLight = WorldDataHelper.GetBlockLight(world, worldPos);

                        if (currentLight >= newLight)
                            continue;

                        byte newLightByte = (byte)newLight;

                        WorldDataHelper.SetBlockLight(world, worldPos, newLightByte);
                        queue.Enqueue(new LightNode(worldPos, newLightByte));
                    }
                }
            }
        }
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

                    if (lightByte > 1)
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

        for (int x = 0; x < chunk.chunkSize; x++)
        {
            for (int y = 0; y < chunk.chunkHeight; y++)
            {
                for (int z = 0; z < chunk.chunkSize; z++)
                {
                    Vector3Int worldPos = chunk.worldPosition + new Vector3Int(x, y, z);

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

    private static void PropagateSkyLight(ChunkData chunk, Queue<LightNode> queue)
    {
        World world = chunk.worldReference;

        while (queue.Count > 0)
        {
            LightNode node = queue.Dequeue();

            if (node.light <= 1)
                continue;

            foreach (Vector3Int dir in directions)
            {
                Vector3Int neighbourPos = node.position + dir;

                // Important: do not let one chunk lighting job spread into many chunks.
                if (!IsInsideChunk(chunk, neighbourPos))
                    continue;

                BlockType neighbourBlock = WorldDataHelper.GetBlock(world, neighbourPos);

                if (BlocksLightCompletely(neighbourBlock))
                    continue;

                int loss = GetSpreadSkyLightLoss(neighbourBlock);
                int newLight = node.light - loss;

                if (newLight <= 0)
                    continue;

                byte currentNeighbourLight = WorldDataHelper.GetSkyLight(world, neighbourPos);

                if (currentNeighbourLight >= newLight)
                    continue;

                byte newLightByte = (byte)newLight;

                WorldDataHelper.SetSkyLight(world, neighbourPos, newLightByte);

                queue.Enqueue(new LightNode(neighbourPos, newLightByte));
            }
        }
    }

    private static void PropagateBlockLight(ChunkData chunk, Queue<LightNode> queue)
    {
        World world = chunk.worldReference;

        while (queue.Count > 0)
        {
            LightNode node = queue.Dequeue();

            if (node.light <= 1)
                continue;

            foreach (Vector3Int dir in directions)
            {
                Vector3Int neighbourPos = node.position + dir;

                // Important: keep this lighting job inside this chunk.
                if (!IsInsideChunk(chunk, neighbourPos))
                    continue;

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

    public static void RecalculateBlockLightAround(World world, Vector3Int center, int radius)
    {
        Queue<LightNode> queue = new Queue<LightNode>();

        // Clear old block light in radius
        for (int x = center.x - radius; x <= center.x + radius; x++)
        {
            for (int y = center.y - radius; y <= center.y + radius; y++)
            {
                for (int z = center.z - radius; z <= center.z + radius; z++)
                {
                    Vector3Int pos = new Vector3Int(x, y, z);

                    int distance =
                        Mathf.Abs(pos.x - center.x) +
                        Mathf.Abs(pos.y - center.y) +
                        Mathf.Abs(pos.z - center.z);

                    if (distance > radius)
                        continue;

                    WorldDataHelper.SetBlockLight(world, pos, 0);
                }
            }
        }

        // Find emitting blocks in radius
        for (int x = center.x - radius; x <= center.x + radius; x++)
        {
            for (int y = center.y - radius; y <= center.y + radius; y++)
            {
                for (int z = center.z - radius; z <= center.z + radius; z++)
                {
                    Vector3Int pos = new Vector3Int(x, y, z);

                    int distance =
                        Mathf.Abs(pos.x - center.x) +
                        Mathf.Abs(pos.y - center.y) +
                        Mathf.Abs(pos.z - center.z);

                    if (distance > radius)
                        continue;

                    BlockType block = WorldDataHelper.GetBlock(world, pos);
                    int emission = BlockDataManager.GetBlockEmission(block);

                    if (emission <= 0)
                        continue;

                    byte light = (byte)emission;

                    WorldDataHelper.SetBlockLight(world, pos, light);
                    queue.Enqueue(new LightNode(pos, light));
                }
            }
        }

        PropagateBlockLightBounded(world, queue, center, radius);
    }

    private static void PropagateBlockLightBounded(
    World world,
    Queue<LightNode> queue,
    Vector3Int center,
    int radius)
    {
        while (queue.Count > 0)
        {
            LightNode node = queue.Dequeue();

            if (node.light <= 1)
                continue;

            foreach (Vector3Int dir in directions)
            {
                Vector3Int neighbourPos = node.position + dir;

                int distance =
                    Mathf.Abs(neighbourPos.x - center.x) +
                    Mathf.Abs(neighbourPos.y - center.y) +
                    Mathf.Abs(neighbourPos.z - center.z);

                if (distance > radius)
                    continue;

                BlockType neighbourBlock = WorldDataHelper.GetBlock(world, neighbourPos);

                if (BlocksLightCompletely(neighbourBlock))
                    continue;

                int loss = GetBlockLightSpreadLoss(neighbourBlock);
                int newLight = node.light - loss;

                if (newLight <= 0)
                    continue;

                byte currentNeighbourLight =
                    WorldDataHelper.GetBlockLight(world, neighbourPos);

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
    private static bool IsInsideChunk(ChunkData chunk, Vector3Int worldPos)
    {
        return worldPos.x >= chunk.worldPosition.x &&
               worldPos.x < chunk.worldPosition.x + chunk.chunkSize &&
               worldPos.y >= chunk.worldPosition.y &&
               worldPos.y < chunk.worldPosition.y + chunk.chunkHeight &&
               worldPos.z >= chunk.worldPosition.z &&
               worldPos.z < chunk.worldPosition.z + chunk.chunkSize;
    }
}