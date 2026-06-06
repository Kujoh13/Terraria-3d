using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;

public class World : MonoBehaviour
{
    [Header("World Settings")]
    public int chunkSize = 16;
    public int chunkHeight = 128;
    public int worldHorizontalChunkSize = 80;
    public int worldVerticalChunkSize = 24;
    public int surfaceChunkSize = 8;
    public int underworldChunkSize = 4;
    public int chunksPerFrame = 8;
    
    public int chunkRenderDistance = 8;
    public int verticalChunkEdgeRenderThreshold = 24;
    public int adjacentVerticalLayerRenderDistance = 1;
    public int biomeChunkSize = 8;

    public string worldName = "New World";
    public Vector2Int mapSeedOffset;

    public static int projectileLimit = 100;
    public static int mobLimit = 16;

    [Header("References")]

    public WorldRenderer worldRenderer;

    public TerrainGenerator terrainGenerator;

    public UnityEvent OnWorldCreated;

    private CancellationTokenSource taskTokenSource;

    public WorldData worldData {  get; private set; }
    public bool IsWorldCreated { get; private set; }

    public Transform projectileTransform { get; private set; }

    public static List<Transform> projectiles = new List<Transform>();
    public static List<Transform> mobs = new List<Transform>();

    public GameObject mobPrefab;
    private bool hasSpawnedPlayer = false;

    private void Awake()
    {
        worldData = new WorldData
        {
            chunkDataDictionary = new ConcurrentDictionary<Vector3Int, ChunkData>(),
            chunkDictionary = new Dictionary<Vector3Int, ChunkRenderer>(),
            lightHeightMap = new Dictionary<Vector2Int, int>(),
            pendingTreeBlocks = new ConcurrentDictionary<Vector3Int, List<PendingBlock>>(),

            queuedChunkData = new HashSet<Vector3Int>(),
            queuedMeshes = new HashSet<Vector3Int>(),
            currentRenderChunks = new HashSet<Vector3Int>(),

            chunkDataQueue = new ConcurrentQueue<Vector3Int>(),
            generatedChunkDataQueue = new ConcurrentQueue<ChunkData>(),
            meshQueue = new ConcurrentQueue<ChunkData>(),
            createQueue = new ConcurrentQueue<(ChunkData, MeshData)>(),
            priorityMeshQueue = new ConcurrentQueue<ChunkData>(),

            lightingQueue = new ConcurrentQueue<ChunkData>(),
            litChunkQueue = new ConcurrentQueue<ChunkData>(),
            priorityLightingQueue = new ConcurrentQueue<ChunkData>(),

            queuedLighting = new HashSet<Vector3Int>(),
            queuedPriorityLighting = new HashSet<Vector3Int>(),
            lightReadyChunks = new HashSet<Vector3Int>(),
        };
    }

    private void Start()
    {
        taskTokenSource = new CancellationTokenSource();
        WorldDataSaveSystem.Initialize();
        Debug.Log($"Min chunk height: {MinChunkHeightPosition()}");
        Debug.Log($"Max chunk height: {MaxChunkHeightPosition()}");
    }

    private void Update()
    {
        ProcessGeneratedChunkData();
        ProcessLitChunks();
    }

    public void StartWorldGeneration()
    {
        hasSpawnedPlayer = false;
        StartChunkDataWorker();
        StartLightingWorker();
        StartMeshWorker();
        StartCoroutine(ChunkCreationCoroutine());
        GenerateWorldAtPosition(Vector3Int.zero, 0);
    }

    public void GenerateWorldAtPosition(Vector3Int playerChunkPosition, int playerY)
    {
        WorldGenerationData worldGenerationData = GetPositionsThatPlayerSees(playerChunkPosition, playerY);

        foreach (Vector3Int pos in worldGenerationData.chunkPositionsToRemove)
        {
            WorldDataHelper.RemoveChunk(this, pos);
        }

        foreach (Vector3Int pos in worldGenerationData.chunkDataPositionsToRemove)
        {
            WorldDataHelper.RemoveChunkData(this, pos);
        }

        worldData.currentRenderChunks.Clear();

        foreach (var pos in worldGenerationData.allChunkPositionsNeeded)
        {
            worldData.currentRenderChunks.Add(pos);
        }

        foreach (Vector3Int pos in worldGenerationData.chunkDataPositionsToCreate)
        {
            RequestChunkData(pos);
        }

        foreach (Vector3Int pos in worldGenerationData.chunkPositionsToCreate)
        {
            RequestChunkRender(pos);
        }
    }


    private void RequestChunkData(Vector3Int pos)
    {
        if (worldData.chunkDataDictionary.ContainsKey(pos))
            return;

        if (worldData.queuedChunkData.Contains(pos))
            return;

        worldData.queuedChunkData.Add(pos);

        worldData.chunkDataQueue.Enqueue(pos);
    }

    private void RequestChunkRender(Vector3Int pos, bool forceUpdate = false, bool priority = false)
    {
        if (!worldData.chunkDataDictionary.TryGetValue(pos, out ChunkData data))
            return;

        if (data.state != ChunkState.LightReady)
            return;

        if (worldData.queuedMeshes.Contains(pos))
            return;

        if (!forceUpdate && worldData.chunkDictionary.ContainsKey(pos))
            return;

        worldData.queuedMeshes.Add(pos);

        if (priority)
            worldData.priorityMeshQueue.Enqueue(data);
        else
            worldData.meshQueue.Enqueue(data);
    }

    private async void StartChunkDataWorker()
    {
        CancellationToken token = taskTokenSource.Token;

        while (!token.IsCancellationRequested)
        {
            try
            {
                if (worldData.chunkDataQueue.TryDequeue(out Vector3Int pos))
                {
                    ChunkData data = await Task.Run(() =>
                    {
                        token.ThrowIfCancellationRequested();

                        ChunkData chunkData = new ChunkData(chunkSize, chunkHeight, this, pos);

                        ChunkData generated = terrainGenerator.GenerateChunkData(chunkData, mapSeedOffset);

                        return WorldDataSaveSystem.Load(worldName, generated);
                    }, token);

                    data.state = ChunkState.BlocksReady;

                    worldData.generatedChunkDataQueue.Enqueue(data);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }

            await Task.Yield();
        }
    }

    private async void StartLightingWorker()
    {
        CancellationToken token = taskTokenSource.Token;

        while (!token.IsCancellationRequested)
        {
            try
            {
                ChunkData data = null;
                bool hasWork = false;

                // Player mining/placing lighting first
                if (worldData.priorityLightingQueue.TryDequeue(out ChunkData priorityData))
                {
                    data = priorityData;
                    hasWork = true;
                }
                // Normal chunk loading lighting second
                else if (worldData.lightingQueue.TryDequeue(out ChunkData normalData))
                {
                    data = normalData;
                    hasWork = true;
                }

                if (hasWork && data != null)
                {
                    await Task.Run(() =>
                    {
                        token.ThrowIfCancellationRequested();

                        ChunkLighting.CalculateLighting(data);

                        data.state = ChunkState.LightReady;
                    }, token);

                    worldData.litChunkQueue.Enqueue(data);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }

            await Task.Yield();
        }
    }

    private async void StartMeshWorker()
    {
        CancellationToken token = taskTokenSource.Token;

        while (!token.IsCancellationRequested)
        {
            try
            {
                ChunkData data = null;

                if (worldData.priorityMeshQueue.TryDequeue(out ChunkData priorityData))
                {
                    data = priorityData;
                }
                else if (worldData.meshQueue.TryDequeue(out ChunkData normalData))
                {
                    data = normalData;
                }

                if (data != null)
                {
                    MeshData meshData = await Task.Run(() =>
                    {
                        token.ThrowIfCancellationRequested();
                        return Chunk.GetChunkMeshData(data);
                    }, token);

                    worldData.createQueue.Enqueue((data, meshData));
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }

            await Task.Yield();
        }
    }


    private void ProcessGeneratedChunkData()
    {
        while (worldData.generatedChunkDataQueue.TryDequeue(out ChunkData data))
        {
            worldData.chunkDataDictionary[data.worldPosition] = data;
            worldData.queuedChunkData.Remove(data.worldPosition);

            data.state = ChunkState.BlocksReady;

            ApplyPendingTreeBlocks(data);

            TryDecorateChunk(data.worldPosition);

            foreach (Vector3Int neighbourPos in GetDirectNeighbourChunkPositions(data.worldPosition))
            {
                TryDecorateChunk(neighbourPos);
            }
        }
    }

    private void TryDecorateChunk(Vector3Int chunkPos)
    {
        if (!worldData.chunkDataDictionary.TryGetValue(chunkPos, out ChunkData data))
            return;

        if (data.state != ChunkState.BlocksReady)
            return;

        AddTreeLeaves(data);

        data.state = ChunkState.DecoratedReady;

        TryQueueLighting(chunkPos);

        foreach (Vector3Int neighbourPos in GetDirectNeighbourChunkPositions(chunkPos))
        {
            TryQueueLighting(neighbourPos);
        }
    }

    private List<Vector3Int> GetDecorationNeighbourChunkPositions(Vector3Int chunkPos)
    {
        List<Vector3Int> result = new List<Vector3Int>();

        for (int x = -1; x <= 1; x++)
        {
            for (int z = -1; z <= 1; z++)
            {
                result.Add(chunkPos + new Vector3Int(
                    x * chunkSize,
                    0,
                    z * chunkSize));
            }
        }

        return result;
    }

    private void AddTreeLeaves(ChunkData sourceChunk)
    {
        if (sourceChunk.treeData == null)
            return;

        HashSet<Vector3Int> affectedChunks = new HashSet<Vector3Int>();

        for (int i = 0; i < sourceChunk.treeData.treeLeavesSolid.Count; i++)
        {
            Vector3Int localPos = sourceChunk.treeData.treeLeavesSolid[i];
            Vector3Int worldPos = sourceChunk.worldPosition + localPos;

            BlockType blockType = sourceChunk.treeData.treeLeavesType[i];

            Vector3Int targetChunkPos = WorldDataHelper.ChunkPositionFromBlockCoords(this, worldPos);

            if (worldData.chunkDataDictionary.TryGetValue(targetChunkPos, out ChunkData targetChunk))
            {
                WorldDataHelper.SetBlock(this, worldPos, blockType);
                UpdateLightHeight(worldPos, blockType);

                affectedChunks.Add(targetChunkPos);
            }
            else
            {
                AddPendingTreeBlock(targetChunkPos, worldPos, blockType);
            }
        }

        sourceChunk.state = ChunkState.DecoratedReady;

        foreach (Vector3Int affectedChunkPos in affectedChunks)
        {
            MarkChunkNeedsRelightAfterDecoration(affectedChunkPos);

            foreach (Vector3Int neighbourPos in GetDirectNeighbourChunkPositions(affectedChunkPos))
            {
                MarkChunkNeedsRelightAfterDecoration(neighbourPos);
            }
        }
    }

    private void AddPendingTreeBlock(Vector3Int targetChunkPos, Vector3Int worldPos, BlockType blockType)
    {
        List<PendingBlock> list = worldData.pendingTreeBlocks.GetOrAdd(
            targetChunkPos,
            _ => new List<PendingBlock>());

        lock (list)
        {
            list.Add(new PendingBlock(worldPos, blockType));
        }
    }

    private void ApplyPendingTreeBlocks(ChunkData chunk)
    {
        Vector3Int chunkPos = chunk.worldPosition;

        if (!worldData.pendingTreeBlocks.TryRemove(chunkPos, out List<PendingBlock> pendingBlocks))
            return;

        lock (pendingBlocks)
        {
            for (int i = 0; i < pendingBlocks.Count; i++)
            {
                PendingBlock pending = pendingBlocks[i];

                WorldDataHelper.SetBlock(this, pending.worldPosition, pending.blockType);
                UpdateLightHeight(pending.worldPosition, pending.blockType);
            }
        }
    }

    private void MarkChunkNeedsRelightAfterDecoration(Vector3Int chunkPos)
    {
        if (!worldData.chunkDataDictionary.TryGetValue(chunkPos, out ChunkData chunk))
            return;

        if (chunk.state == ChunkState.BlocksReady)
            return;

        worldData.lightReadyChunks.Remove(chunkPos);
        worldData.queuedMeshes.Remove(chunkPos);

        chunk.state = ChunkState.DecoratedReady;

        if (!worldData.queuedLighting.Contains(chunkPos))
        {
            worldData.queuedLighting.Add(chunkPos);
            worldData.lightingQueue.Enqueue(chunk);
        }
    }

    private void ProcessLitChunks()
    {
        while (worldData.litChunkQueue.TryDequeue(out ChunkData data))
        {
            Vector3Int chunkPos = data.worldPosition;

            worldData.queuedLighting.Remove(chunkPos);
            worldData.queuedPriorityLighting.Remove(chunkPos);

            data.state = ChunkState.LightReady;
            worldData.lightReadyChunks.Add(chunkPos);

            if (worldData.currentRenderChunks.Contains(chunkPos))
            {
                RequestChunkRender(chunkPos, true);
            }

            // Important: remesh neighbours too, because their edge faces may sample this chunk's light
            foreach (Vector3Int neighbourPos in GetDirectNeighbourChunkPositions(chunkPos))
            {
                if (worldData.currentRenderChunks.Contains(neighbourPos) &&
                    worldData.chunkDataDictionary.TryGetValue(neighbourPos, out ChunkData neighbourData) &&
                    neighbourData.state == ChunkState.LightReady)
                {
                    RequestChunkRender(neighbourPos, true);
                }

                TryQueueLighting(neighbourPos);
            }

            Vector3Int belowPos = chunkPos + new Vector3Int(0, -chunkHeight, 0);
            TryQueueLighting(belowPos);
        }
    }

    private void TryQueueLighting(Vector3Int chunkPos)
    {
        if (!worldData.chunkDataDictionary.TryGetValue(chunkPos, out ChunkData data))
            return;

        if (data.state != ChunkState.DecoratedReady)
            return;

        if (worldData.queuedLighting.Contains(chunkPos))
            return;

        if (worldData.lightReadyChunks.Contains(chunkPos))
            return;

        if (!HasRequiredNeighbourData(chunkPos))
            return;

        // Important for skylight continuity.
        if (!IsAboveChunkLightReady(chunkPos))
            return;

        worldData.queuedLighting.Add(chunkPos);
        worldData.lightingQueue.Enqueue(data);
    }

    private bool IsAboveChunkLightReady(Vector3Int chunkPos)
    {
        Vector3Int abovePos = chunkPos + new Vector3Int(0, chunkHeight, 0);

        // No chunk above world max height.
        if (abovePos.y > MaxChunkHeightPosition())
            return true;

        if (!worldData.chunkDataDictionary.TryGetValue(abovePos, out ChunkData aboveChunk))
            return false;

        return aboveChunk.state == ChunkState.LightReady;
    }

    private void RequestRelightAround(
    Vector3Int worldBlockPos,
    bool priority,
    int radius = 1)
    {
        foreach (Vector3Int chunkPos in GetChunksInBlockRadius(worldBlockPos, radius))
        {
            if (!worldData.chunkDataDictionary.TryGetValue(chunkPos, out ChunkData data))
                continue;

            data.state = ChunkState.DecoratedReady;

            worldData.lightReadyChunks.Remove(chunkPos);
            worldData.queuedMeshes.Remove(chunkPos);

            if (priority)
            {
                if (worldData.queuedPriorityLighting.Contains(chunkPos))
                    continue;

                worldData.queuedPriorityLighting.Add(chunkPos);
                worldData.queuedLighting.Add(chunkPos);

                worldData.priorityLightingQueue.Enqueue(data);
            }
            else
            {
                if (worldData.queuedLighting.Contains(chunkPos))
                    continue;

                worldData.queuedLighting.Add(chunkPos);
                worldData.lightingQueue.Enqueue(data);
            }
        }
    }

    private void RequestMeshUpdateAround(Vector3Int worldBlockPos, bool priority = false)
    {
        Vector3Int centerChunkPos = WorldDataHelper.ChunkPositionFromBlockCoords(this, worldBlockPos);

        RequestChunkRender(centerChunkPos, true, priority);

        if (!worldData.chunkDataDictionary.TryGetValue(centerChunkPos, out ChunkData chunkData))
            return;

        Vector3Int localPos =
            Chunk.GetBlockInChunkCoordinates(chunkData, worldBlockPos);

        if (localPos.x == 0)
            RequestChunkRender(centerChunkPos + new Vector3Int(-chunkSize, 0, 0), true, priority);

        if (localPos.x == chunkSize - 1)
            RequestChunkRender(centerChunkPos + new Vector3Int(chunkSize, 0, 0), true, priority);

        if (localPos.y == 0)
            RequestChunkRender(centerChunkPos + new Vector3Int(0, -chunkHeight, 0), true, priority);

        if (localPos.y == chunkHeight - 1)
            RequestChunkRender(centerChunkPos + new Vector3Int(0, chunkHeight, 0), true, priority);

        if (localPos.z == 0)
            RequestChunkRender(centerChunkPos + new Vector3Int(0, 0, -chunkSize), true, priority);

        if (localPos.z == chunkSize - 1)
            RequestChunkRender(centerChunkPos + new Vector3Int(0, 0, chunkSize), true, priority);
    }

    private void MarkChunkModified(Vector3Int worldBlockPos)
    {
        Vector3Int chunkPos = WorldDataHelper.ChunkPositionFromBlockCoords(this, worldBlockPos);

        ChunkRenderer chunkRenderer = WorldDataHelper.GetChunk(this, chunkPos);

        if (chunkRenderer != null)
        {
            chunkRenderer.ModifiedByPlayer = true;
        }

        if (worldData.chunkDataDictionary.TryGetValue(chunkPos, out ChunkData chunkData))
        {
            chunkData.modifiedByPlayer = true;
        }
    }

    private bool HasRequiredNeighbourData(Vector3Int chunkPos)
    {
        if (!worldData.chunkDataDictionary.ContainsKey(chunkPos))
            return false;

        Vector3Int[] required =
        {
        new Vector3Int( chunkSize, 0, 0),
        new Vector3Int(-chunkSize, 0, 0),
        new Vector3Int(0, 0,  chunkSize),
        new Vector3Int(0, 0, -chunkSize),

        // Need chunk above for skylight continuation
        new Vector3Int(0, chunkHeight, 0),
    };

        foreach (Vector3Int offset in required)
        {
            Vector3Int neighbourPos = chunkPos + offset;

            if (neighbourPos.y > MaxChunkHeightPosition())
                continue;

            if (neighbourPos.y < MinChunkHeightPosition())
                continue;

            if (!worldData.chunkDataDictionary.ContainsKey(neighbourPos))
                return false;
        }

        return true;
    }


    private IEnumerator ChunkCreationCoroutine()
    {
        while (true)
        {
            for (int i = 0; i < chunksPerFrame; i++)
            {
                if (!worldData.createQueue.TryDequeue(out var item))
                    break;

                Vector3Int chunkPos = item.Item1.worldPosition;

                CreateChunk(chunkPos, item.Item2, item.Item1);

                // Fire world created once nearby chunk exists
                if (!hasSpawnedPlayer)
                {
                    if (IsSpawnAreaReady(Vector3Int.zero))
                    {
                        hasSpawnedPlayer = true;

                        OnWorldCreated?.Invoke();
                    }
                }
            }

            yield return null;
        }
    }

    private bool IsSpawnAreaReady(Vector3Int playerChunk)
    {
        for (int x = -1; x <= 1; x++)
        {
            for (int z = -1; z <= 1; z++)
            {
                Vector3Int checkPos = playerChunk + new Vector3Int(x * chunkSize, 0, z * chunkSize);

                if (!worldData.chunkDictionary.ContainsKey(checkPos))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private List<Vector3Int> GetDirectNeighbourChunkPositions(Vector3Int chunkPos)
    {
        return new List<Vector3Int>
        {
            chunkPos + new Vector3Int( chunkSize, 0, 0),
            chunkPos + new Vector3Int(-chunkSize, 0, 0),

            chunkPos + new Vector3Int(0,  chunkHeight, 0),
            chunkPos + new Vector3Int(0, -chunkHeight, 0),

            chunkPos + new Vector3Int(0, 0,  chunkSize),
            chunkPos + new Vector3Int(0, 0, -chunkSize),
        };
    }

    private IEnumerable<Vector3Int> GetRelightChunks(Vector3Int centerChunkPos, Vector3Int worldBlockPos)
    {
        yield return centerChunkPos;

        if (!worldData.chunkDataDictionary.TryGetValue(centerChunkPos, out ChunkData chunkData))
            yield break;

        Vector3Int localPos = Chunk.GetBlockInChunkCoordinates(chunkData, worldBlockPos);

        if (localPos.x == 0)
            yield return centerChunkPos + new Vector3Int(-chunkSize, 0, 0);

        if (localPos.x == chunkSize - 1)
            yield return centerChunkPos + new Vector3Int(chunkSize, 0, 0);

        if (localPos.y == 0)
            yield return centerChunkPos + new Vector3Int(0, -chunkHeight, 0);

        if (localPos.y == chunkHeight - 1)
            yield return centerChunkPos + new Vector3Int(0, chunkHeight, 0);

        if (localPos.z == 0)
            yield return centerChunkPos + new Vector3Int(0, 0, -chunkSize);

        if (localPos.z == chunkSize - 1)
            yield return centerChunkPos + new Vector3Int(0, 0, chunkSize);
    }

    private bool BlockChangeNeedsRelight(Vector3Int pos, BlockType oldBlock, BlockType newBlock)
    {
        // Torch / glowing blocks
        if (BlockDataManager.GetBlockEmission(oldBlock) > 0 || BlockDataManager.GetBlockEmission(newBlock) > 0)
            return true;

        // Transparent blocks affect light passing through them
        if (IsLightTransparentSpecial(oldBlock) || IsLightTransparentSpecial(newBlock))
            return true;

        bool oldBlocksLight = BlocksSkyCompletely(oldBlock);
        bool newBlocksLight = BlocksSkyCompletely(newBlock);

        if (oldBlocksLight != newBlocksLight)
        {
            // Surface / direct skylight column changed
            if (pos.y >= GetLightHeight(pos.x, pos.z) - 1)
                return true;

            // Existing light nearby
            if (WorldDataHelper.GetLight(this, pos) > 0)
                return true;

            foreach (Vector3Int dir in directions)
            {
                if (WorldDataHelper.GetLight(this, pos + dir) > 0)
                    return true;
            }

            // Completely dark underground block: mesh update only
            return false;
        }

        return false;
    }

    public void UpdateLightHeight(Vector3Int worldPos, BlockType blockType)
    {
        if (!BlocksSkyCompletely(blockType))
            return;

        Vector2Int key = new Vector2Int(worldPos.x, worldPos.z);

        int currentHeight = GetLightHeight(worldPos.x, worldPos.z);

        if (worldPos.y > currentHeight)
            worldData.lightHeightMap[key] = worldPos.y;
    }

    public void RecalculateLightHeightColumn(int worldX, int worldZ)
    {
        Vector2Int key = new Vector2Int(worldX, worldZ);

        for (int y = MaxChunkHeightPosition() + chunkHeight - 1; y >= MinChunkHeightPosition(); y--)
        {
            BlockType block = WorldDataHelper.GetBlock(this, new Vector3Int(worldX, y, worldZ));

            if (BlocksSkyCompletely(block))
            {
                worldData.lightHeightMap[key] = y;
                return;
            }
        }

        worldData.lightHeightMap[key] = MinChunkHeightPosition() - 1;
    }

    private bool BlocksSkyCompletely(BlockType blockType)
    {
        if (blockType == BlockType.Air)
            return false;

        if (blockType == BlockType.Water)
            return false;

        if (blockType == BlockType.Forest_Tree_Leaf || blockType == BlockType.Jungle_Tree_Leaf)
            return false;

        if (blockType == BlockType.Torch)
            return false;

        if (blockType == BlockType.Nothing)
            return true;

        return BlockDataManager.blockTextureDataDictionary[(int)blockType].isSolid;
    }

    private void CreateChunk(Vector3Int position, MeshData meshData, ChunkData chunkData)
    {
        if (worldData.chunkDictionary.TryGetValue(position, out ChunkRenderer existingRenderer))
        {
            existingRenderer.ApplyMeshData(meshData);
            existingRenderer.CreateBlockEntities(chunkData);

            worldData.queuedMeshes.Remove(position);
            return;
        }
        ChunkRenderer chunkRenderer = worldRenderer.RenderChunk(position, meshData, chunkData);
        chunkRenderer.gameObject.name = $"Chunk_{position.x}_{position.y}_{position.z}";

        worldData.chunkDictionary[position] = chunkRenderer;
        worldData.queuedMeshes.Remove(position);

        chunkRenderer.CreateStorages(chunkData);
        chunkRenderer.CreateCraftingStations(chunkData);
        chunkRenderer.CreateBlockEntities(chunkData);
    }

    private WorldGenerationData GetPositionsThatPlayerSees(Vector3Int playerChunkPosition, int playerY)
    {
        List<Vector3Int> allChunkPositionsNeeded = WorldDataHelper.GetChunkPositionsToCreate(this, playerChunkPosition, playerY);
        List<Vector3Int> allChunkDataPositionsNeeded = WorldDataHelper.GetChunkDataPositionsToCreate(this, playerChunkPosition, playerY);

        HashSet<Vector3Int> chunkPositionsNeededSet = new HashSet<Vector3Int> (allChunkPositionsNeeded);
        HashSet<Vector3Int> chunkDataPositionsNeededSet = new HashSet<Vector3Int>(allChunkDataPositionsNeeded);

        List<Vector3Int> chunkPositionsToCreate = WorldDataHelper.SelectPositionsToCreate(worldData, allChunkPositionsNeeded, playerChunkPosition);
        List<Vector3Int> chunkDataPositionsToCreate = WorldDataHelper.SelectDataPositionsToCreate(worldData, allChunkDataPositionsNeeded, playerChunkPosition);

        List<Vector3Int> chunkPositionsToRemove = WorldDataHelper.GetUnneededChunks(worldData, chunkPositionsNeededSet);
        List<Vector3Int> chunkDataPositionsToRemove = WorldDataHelper.GetUnneededData(worldData, chunkDataPositionsNeededSet);

        WorldGenerationData data = new WorldGenerationData
        {
            allChunkPositionsNeeded = allChunkPositionsNeeded,
            chunkPositionsToCreate = chunkPositionsToCreate,
            chunkDataPositionsToCreate = chunkDataPositionsToCreate,
            chunkPositionsToRemove = chunkPositionsToRemove,
            chunkDataPositionsToRemove = chunkDataPositionsToRemove,
        };
        return data;
    }

    internal BlockType GetBlockFromChunkCoordinates(int x, int y, int z)
    {
        Vector3Int pos = Chunk.ChunkPositionFromBlockCoords(this, x, y, z);

        worldData.chunkDataDictionary.TryGetValue(pos, out ChunkData containerChunk);

        if (containerChunk == null)
            return BlockType.Nothing;

        Vector3Int blockInChunkCoordinates = Chunk.GetBlockInChunkCoordinates(containerChunk, new Vector3Int(x, y, z));
        return Chunk.GetBlockFromChunkCoordinates(containerChunk, blockInChunkCoordinates);
    }

    internal byte GetBlockLightFromChunkCoordinates(int x, int y, int z)
    {
        Vector3Int pos = Chunk.ChunkPositionFromBlockCoords(this, x, y, z);

        worldData.chunkDataDictionary.TryGetValue(pos, out ChunkData containerChunk);

        if (containerChunk == null)
            return 0;

        Vector3Int blockInChunkCoordinates = Chunk.GetBlockInChunkCoordinates(containerChunk, new Vector3Int(x, y, z));
        return Chunk.GetBlockLightFromChunkCoordinates(containerChunk, blockInChunkCoordinates);
    }

    internal byte GetSkyLightFromChunkCoordinates(int x, int y, int z)
    {
        Vector3Int pos = Chunk.ChunkPositionFromBlockCoords(this, x, y, z);

        worldData.chunkDataDictionary.TryGetValue(pos, out ChunkData containerChunk);

        if (containerChunk == null)
            return 0;

        Vector3Int blockInChunkCoordinates = Chunk.GetBlockInChunkCoordinates(containerChunk, new Vector3Int(x, y, z));
        return Chunk.GetSkyLightFromChunkCoordinates(containerChunk, blockInChunkCoordinates);
    }

    public int GetLightHeight(int worldX, int worldZ)
    {
        Vector2Int key = new Vector2Int(worldX, worldZ);

        if (worldData.lightHeightMap.TryGetValue(key, out int height))
            return height;

        return terrainGenerator.GetTerrainHeight(worldX, worldZ);
    }

    #region Player modifies block

    public bool RemoveBlock(Vector3Int pos)
    {
        BlockType oldBlock = WorldDataHelper.GetBlock(this, pos);

        if (oldBlock == BlockType.Air || oldBlock == BlockType.Nothing)
            return false;

        WorldDataHelper.SetBlock(this, pos, BlockType.Air);

        InitializeLightForNewAirBlock(pos);

        MarkChunkModified(pos);

        bool needsRelight = BlockChangeNeedsRelight(pos, oldBlock, BlockType.Air);

        if (BlocksSkyCompletely(oldBlock))
        {
            int currentLightHeight = GetLightHeight(pos.x, pos.z);

            if (pos.y >= currentLightHeight)
            {
                RecalculateLightHeightColumn(pos.x, pos.z);
                needsRelight = true;
            }
        }
        RequestMeshUpdateAround(pos, true);

        if (needsRelight)
        {
            int radius = GetRelightRadius(pos, oldBlock, BlockType.Air);
            RequestRelightAround(pos, true, GetRelightRadius(pos, oldBlock, BlockType.Air));
        }

        return true;
    }

    public bool RemoveBlock(RaycastHit hit)
    {
        return RemoveBlock(GetBlockPos(hit));
    }

    public bool PlaceBlock(RaycastHit hit, BlockType newBlock)
    {
        Vector3Int pos = GetBlockPos(hit) + Vector3Int.RoundToInt(hit.normal);

        BlockType oldBlock = WorldDataHelper.GetBlock(this, pos);

        if (oldBlock != BlockType.Air && oldBlock != BlockType.Water)
            return false;

        WorldDataHelper.SetBlock(this, pos, newBlock);

        MarkChunkModified(pos);

        bool needsRelight = BlockChangeNeedsRelight(pos, oldBlock, newBlock);

        if (BlocksSkyCompletely(newBlock))
        {
            UpdateLightHeight(pos, newBlock);
            needsRelight = true;
        }
        RequestMeshUpdateAround(pos, true);

        if (needsRelight)
        {
            int radius = GetRelightRadius(pos, oldBlock, newBlock);
            RequestRelightAround(pos, true, radius);
        }

        return true;
    }

    private void InitializeLightForNewAirBlock(Vector3Int pos)
    {
        byte bestSkyLight = 0;
        byte bestBlockLight = 0;

        Vector3Int[] dirs =
        {
            Vector3Int.up,
            Vector3Int.down,
            Vector3Int.left,
            Vector3Int.right,
            Vector3Int.forward,
            Vector3Int.back
        };

        foreach (Vector3Int dir in dirs)
        {
            Vector3Int neighbourPos = pos + dir;

            byte neighbourSky = WorldDataHelper.GetSkyLight(this, neighbourPos);
            byte neighbourBlock = WorldDataHelper.GetBlockLight(this, neighbourPos);

            if (neighbourSky > 1)
                bestSkyLight = (byte)Mathf.Max(bestSkyLight, neighbourSky - 1);

            if (neighbourBlock > 1)
                bestBlockLight = (byte)Mathf.Max(bestBlockLight, neighbourBlock - 1);
        }

        // Special case: if opened directly to sky
        if (pos.y > GetLightHeight(pos.x, pos.z))
        {
            bestSkyLight = 15;
        }

        WorldDataHelper.SetSkyLight(this, pos, bestSkyLight);
        WorldDataHelper.SetBlockLight(this, pos, bestBlockLight);
    }

    private static readonly Vector3Int[] directions =
    {
        Vector3Int.up,
        Vector3Int.down,
        Vector3Int.left,
        Vector3Int.right,
        Vector3Int.forward,
        Vector3Int.back
    };

    private bool IsLightTransparentSpecial(BlockType blockType)
    {
        return blockType == BlockType.Water ||
               blockType == BlockType.Forest_Tree_Leaf ||
               blockType == BlockType.Jungle_Tree_Leaf;
    }

    private int GetRelightRadius(Vector3Int pos, BlockType oldBlock, BlockType newBlock)
    {
        int emission = Mathf.Max(
            BlockDataManager.GetBlockEmission(oldBlock),
            BlockDataManager.GetBlockEmission(newBlock));

        if (emission > 0)
            return emission + 1;

        if (WorldDataHelper.GetLight(this, pos) > 0)
            return 15;

        foreach (Vector3Int dir in directions)
        {
            if (WorldDataHelper.GetLight(this, pos + dir) > 0)
                return 15;
        }

        return 1;
    }

    private IEnumerable<Vector3Int> GetChunksInBlockRadius(Vector3Int centerBlockPos, int radius)
    {
        Vector3Int minChunk =
            WorldDataHelper.ChunkPositionFromBlockCoords(
                this,
                centerBlockPos - new Vector3Int(radius, radius, radius));

        Vector3Int maxChunk =
            WorldDataHelper.ChunkPositionFromBlockCoords(
                this,
                centerBlockPos + new Vector3Int(radius, radius, radius));

        for (int x = minChunk.x; x <= maxChunk.x; x += chunkSize)
        {
            for (int y = minChunk.y; y <= maxChunk.y; y += chunkHeight)
            {
                if (y < MinChunkHeightPosition() || y > MaxChunkHeightPosition())
                    continue;

                for (int z = minChunk.z; z <= maxChunk.z; z += chunkSize)
                {
                    yield return new Vector3Int(x, y, z);
                }
            }
        }
    }

    #endregion

    #region Storage
    public bool PlaceStorage(RaycastHit hit, int itemId, GameObject storagePrefab)
    {
        Vector3Int pos = GetBlockPos(hit) + Vector3Int.RoundToInt(hit.normal);
        Vector3Int chunkPos = WorldDataHelper.ChunkPositionFromBlockCoords(this, pos);
        ChunkRenderer chunkRenderer = WorldDataHelper.GetChunk(this, chunkPos);
        if (chunkRenderer == null)
            return false;

        ChunkData chunkData = WorldDataHelper.GetChunkData(this, pos);
        if (chunkData == null)
        {
            Debug.Log("null chunk data");
            return false;
        }
        Storage storage = Instantiate(storagePrefab, pos, Quaternion.identity, chunkRenderer.transform).GetComponent<Storage>();
        if (storage == null)
        {
            Debug.Log("null storage data");
            return false;
        }
        storage.InitNewStorage(chunkData, itemId, pos);
        chunkRenderer.ModifiedByPlayer = true;

        Debug.Log("Storage placed");

        return true;
    }

    public void RemoveStorage(RaycastHit hit)
    {
        ChunkRenderer chunkRenderer = hit.collider.GetComponent<ChunkRenderer>();
        if (chunkRenderer == null)
            return;

        Vector3Int pos = GetBlockPos(hit);
        ChunkData chunkData = WorldDataHelper.GetChunkData(this, pos);
        
        chunkData.chunkEntityData.RemoveStorageDataByPosition(pos);
        chunkRenderer.ModifiedByPlayer = true;
    }
    #endregion

    #region Crafting Station

    public bool PlaceCraftingStation(RaycastHit hit, int itemId, GameObject craftingStationPrefab)
    {
        Vector3Int pos = GetBlockPos(hit) + Vector3Int.RoundToInt(hit.normal);
        Vector3Int chunkPos = WorldDataHelper.ChunkPositionFromBlockCoords(this, pos);
        ChunkRenderer chunkRenderer = WorldDataHelper.GetChunk(this, chunkPos);
        if (chunkRenderer == null)
            return false;

        ChunkData chunkData = WorldDataHelper.GetChunkData(this, pos);
        if (chunkData == null)
        {
            Debug.Log("null chunk data");
            return false;
        }
        Instantiate(craftingStationPrefab, pos, Quaternion.identity, chunkRenderer.transform);
        chunkData.chunkEntityData.AddNewCraftingStationDataByPosition(pos, itemId);
        chunkRenderer.ModifiedByPlayer = true;

        Debug.Log("Crafting station placed");

        return true;
    }

    public void RemoveCraftingStation(RaycastHit hit)
    {
        ChunkRenderer chunkRenderer = hit.collider.GetComponent<ChunkRenderer>();
        if (chunkRenderer == null)
            return;

        Vector3Int pos = GetBlockPos(hit);
        ChunkData chunkData = WorldDataHelper.GetChunkData(this, pos);
        chunkData.chunkEntityData.RemoveCraftingStationDataByPosition(pos);
        chunkRenderer.ModifiedByPlayer = true;
    }
    #endregion


    public BlockType GetBlockType(RaycastHit hit)
    {
        ChunkRenderer chunkRenderer = hit.collider.GetComponent<ChunkRenderer>();
        if (chunkRenderer == null)
            return BlockType.Nothing;

        Vector3Int pos = GetBlockPos(hit);
        return GetBlockFromChunkCoordinates(pos.x, pos.y, pos.z);
    }

    private Vector3Int GetBlockPos(RaycastHit hit)
    {
        Vector3 pos = new Vector3
        {
            x = GetBlockPositionIn(hit.point.x, hit.normal.x),
            y = GetBlockPositionIn(hit.point.y, hit.normal.y),
            z = GetBlockPositionIn(hit.point.z, hit.normal.z),
        };

        return Vector3Int.RoundToInt(pos);
    }

    private float GetBlockPositionIn(float pos, float normal)
    {
        if (Mathf.Abs(pos % 1) == 0.5f)
        {
            pos -= (normal / 2);
        }
        return (float)pos;
    }

    public int MaxChunkHeightPosition()
    {
        return (surfaceChunkSize - 1) * chunkHeight;
    }

    public int MinChunkHeightPosition()
    {
        return -(worldVerticalChunkSize - surfaceChunkSize) * chunkHeight;
    }

    public static void AddMob(Transform mob)
    {
        if (mobs.Count < mobLimit)
        {
            mobs.Add(mob);
        }
        else
        {
            Destroy(mob.gameObject);
        }
    }

    public static void RemoveMob(Transform mob)
    {
        if (mobs.Contains(mob))
        {
            mobs.Remove(mob);
            Destroy(mob.gameObject);
        }
    }

    public static void AddProjectile(Transform projectile)
    {
        if (projectiles.Count < projectileLimit)
        {
            projectiles.Add(projectile);
        }
        else
        {
            Destroy(projectile.gameObject);
        }
    }

    public static void RemoveProjectile(Transform projectile)
    {
        if (projectiles.Contains(projectile))
        {
            projectiles.Remove(projectile);
            Destroy(projectile.gameObject);
        }
    }

    public void GenerateMob()
    {
        GameObject mob = Instantiate(mobPrefab, new Vector3(0, 20, 0), Quaternion.identity);
        AddMob(mob.transform);
    }

    public void SaveWorld()
    {
        foreach (ChunkData chunkData in worldData.chunkDataDictionary.Values)
        {
            if (chunkData.modifiedByPlayer == true)
            {
                WorldDataSaveSystem.Save(worldName, chunkData);
            }
        }
    }

    private void OnDestroy()
    {
        StopWorldGeneration();
    }

    private void OnApplicationQuit()
    {
        StopWorldGeneration();
    }

    private void StopWorldGeneration()
    {
        if (taskTokenSource != null && !taskTokenSource.IsCancellationRequested)
        {
            taskTokenSource.Cancel();
        }
    }
}

public struct WorldGenerationData
{
    public List<Vector3Int> allChunkPositionsNeeded;
    public List<Vector3Int> chunkPositionsToCreate;
    public List<Vector3Int> chunkDataPositionsToCreate;

    public List<Vector3Int> chunkPositionsToRemove;
    public List<Vector3Int> chunkDataPositionsToRemove;
}

public class WorldData
{
    //Main thread
    public ConcurrentDictionary<Vector3Int, ChunkData> chunkDataDictionary;
    public Dictionary<Vector3Int, ChunkRenderer> chunkDictionary;
    public Dictionary<Vector2Int, int> lightHeightMap;

    public ConcurrentDictionary<Vector3Int, List<PendingBlock>> pendingTreeBlocks;


    //ChunkData
    public ConcurrentQueue<Vector3Int> chunkDataQueue;
    public ConcurrentQueue<ChunkData> generatedChunkDataQueue;
    public ConcurrentQueue<ChunkData> meshQueue;
    public ConcurrentQueue<(ChunkData, MeshData)> createQueue;
    
    //Chunk
    public HashSet<Vector3Int> queuedChunkData;
    public HashSet<Vector3Int> currentRenderChunks;
    public HashSet<Vector3Int> queuedMeshes;
    public ConcurrentQueue<ChunkData> priorityMeshQueue;

    //Light
    public ConcurrentQueue<ChunkData> lightingQueue;
    public ConcurrentQueue<ChunkData> litChunkQueue;
    public ConcurrentQueue<ChunkData> priorityLightingQueue;

    public HashSet<Vector3Int> queuedLighting;
    public HashSet<Vector3Int> queuedPriorityLighting;
    public HashSet<Vector3Int> lightReadyChunks;
}

public class PendingBlock
{
    public Vector3Int worldPosition;
    public BlockType blockType;

    public PendingBlock(Vector3Int worldPosition, BlockType blockType)
    {
        this.worldPosition = worldPosition;
        this.blockType = blockType;
    }
}
