using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using static UnityEditor.PlayerSettings;

public class World : MonoBehaviour
{
    [Header("World Settings")]
    public int chunkSize = 16;
    public int chunkHeight = 128;
    public int worldHorizontalChunkSize = 80;
    public int worldVerticalHeight = 512;
    public int surfaceBlockHeight = 128;
    public int underworldBlockHeight = 128;
    public int chunksPerFrame = 8;
    public int meshWorkerCount = 4;
    
    public int chunkRenderDistance = 8;
    public int verticalChunkEdgeRenderThreshold = 24;
    public int adjacentVerticalLayerRenderDistance = 1;
    public int biomeChunkSize = 8;

    public string worldName = "New World";
    public Vector2Int mapSeedOffset;

    [Header("References")]

    public WorldRenderer worldRenderer;

    public TerrainGenerator terrainGenerator;

    public UnityEvent OnWorldCreated;

    private CancellationTokenSource taskTokenSource;

    public WorldData worldData {  get; private set; }
    public bool IsWorldCreated { get; private set; }

    private bool hasSpawnedPlayer = false;

    private const int meshSectionSize = 16;
    private const int maxLightRadius = 15;
    private const int lightMeshUpdateRadius = maxLightRadius + 1;

    private void Awake()
    {
        worldData = new WorldData
        {
            chunkDataDictionary = new ConcurrentDictionary<Vector3Int, ChunkData>(),
            chunkDictionary = new Dictionary<Vector3Int, ChunkRenderer>(),
            lightHeightMap = new Dictionary<Vector2Int, int>(),
            pendingTreeBlocks = new ConcurrentDictionary<Vector3Int, List<PendingBlock>>(),

            queuedChunkData = new HashSet<Vector3Int>(),
            queuedMeshSections = new HashSet<ChunkMeshSectionKey>(),
            queuedPriorityMeshSections = new HashSet<ChunkMeshSectionKey>(),
            currentRenderChunks = new HashSet<Vector3Int>(),

            chunkDataQueue = new ConcurrentQueue<Vector3Int>(),
            generatedChunkDataQueue = new ConcurrentQueue<ChunkData>(),
            meshQueue = new ConcurrentQueue<ChunkMeshRequest>(),
            createQueue = new ConcurrentQueue<ChunkMeshResult>(),
            priorityMeshQueue = new ConcurrentQueue<ChunkMeshRequest>(),
            priorityCreateQueue = new ConcurrentQueue<ChunkMeshResult>(),


            lightingQueue = new ConcurrentQueue<LightingRequest>(),
            litChunkQueue = new ConcurrentQueue<LightingResult>(),
            priorityLightingQueue = new ConcurrentQueue<LightingRequest>(),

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

    private float debugTimer;

    private void Update()
    {
        ProcessGeneratedChunkData();
        ProcessLitChunks();

        //debugTimer += Time.deltaTime;

        //if (debugTimer >= 1f)
        //{
        //    debugTimer = 0f;

        //    Debug.Log(
        //        $"DataQueue: {worldData.chunkDataQueue.Count}, " +
        //        $"GeneratedQueue: {worldData.generatedChunkDataQueue.Count}, " +
        //        $"LightingQueue: {worldData.lightingQueue.Count}, " +
        //        $"LitQueue: {worldData.litChunkQueue.Count}, " +
        //        $"MeshQueue: {worldData.meshQueue.Count}, " +
        //        $"CreateQueue: {worldData.createQueue.Count}, " +
        //        $"ChunkData: {worldData.chunkDataDictionary.Count}, " +
        //        $"RenderedChunks: {worldData.chunkDictionary.Count}"
        //    );
        //}
    }

    public void StartWorldGeneration()
    {
        hasSpawnedPlayer = false;

        if (taskTokenSource == null || taskTokenSource.IsCancellationRequested)
        {
            taskTokenSource = new CancellationTokenSource();
        }

        StartChunkDataWorker();
        StartLightingWorker();
        StartMeshWorkers();

        StopCoroutine(nameof(ChunkCreationCoroutine));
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

    private int MeshSectionCount()
    {
        return Mathf.CeilToInt((float)chunkHeight / meshSectionSize);
    }

    private void RequestChunkRender(Vector3Int chunkPos, bool forceUpdate = false, bool priority = false)
    {
        for (int i = 0; i < MeshSectionCount(); i++)
        {
            RequestChunkSectionRender(chunkPos, i, forceUpdate, priority);
        }
    }

    private void RequestChunkSectionRender(
    Vector3Int chunkPos,
    int sectionIndex,
    bool forceUpdate = false,
    bool priority = false,
    bool allowStaleLight = false)
    {
        if (!worldData.chunkDataDictionary.TryGetValue(chunkPos, out ChunkData data))
            return;

        if (!allowStaleLight && data.state != ChunkState.LightReady)
            return;

        ChunkMeshSectionKey key = new ChunkMeshSectionKey(chunkPos, sectionIndex);

        if (priority)
        {
            if (worldData.queuedPriorityMeshSections.Contains(key))
                return;

            worldData.queuedPriorityMeshSections.Add(key);
            worldData.queuedMeshSections.Add(key);

            worldData.priorityMeshQueue.Enqueue(
                new ChunkMeshRequest(data, sectionIndex, true)
            );

            return;
        }

        if (worldData.queuedMeshSections.Contains(key))
            return;

        if (!forceUpdate &&
            worldData.chunkDictionary.TryGetValue(chunkPos, out ChunkRenderer renderer) &&
            renderer.HasSectionMesh(sectionIndex))
        {
            return;
        }

        worldData.queuedMeshSections.Add(key);

        worldData.meshQueue.Enqueue(
            new ChunkMeshRequest(data, sectionIndex, false)
        );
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
                LightingRequest request = default;
                bool hasWork = false;

                if (worldData.priorityLightingQueue.TryDequeue(out LightingRequest priorityRequest))
                {
                    request = priorityRequest;
                    hasWork = true;
                }
                else if (worldData.lightingQueue.TryDequeue(out LightingRequest normalRequest))
                {
                    request = normalRequest;
                    hasWork = true;
                }

                if (hasWork && request.data != null)
                {
                    //float startTime = Time.realtimeSinceStartup;

                    await Task.Run(() =>
                    {
                        token.ThrowIfCancellationRequested();

                        ChunkLighting.CalculateLighting(request.data);

                        request.data.state = ChunkState.LightReady;

                    }, token);

                    //float ms = (Time.realtimeSinceStartup - startTime) * 1000f;

                    //if (ms > 30f)
                    //{
                    //    Debug.LogWarning(
                    //        $"Lighting chunk {request.data.worldPosition} took {ms:F1} ms"
                    //    );
                    //}

                    worldData.litChunkQueue.Enqueue(new LightingResult(request));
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
    private void StartMeshWorkers()
    {
        for (int i = 0; i < meshWorkerCount; i++)
        {
            StartMeshWorker(i);
        }
    }

    private async void StartMeshWorker(int workerId)
    {
        CancellationToken token = taskTokenSource.Token;

        while (!token.IsCancellationRequested)
        {
            try
            {
                ChunkMeshRequest request = default;
                bool hasWork = false;

                if (worldData.priorityMeshQueue.TryDequeue(out ChunkMeshRequest priorityRequest))
                {
                    request = priorityRequest;
                    hasWork = true;
                }
                else if (worldData.meshQueue.TryDequeue(out ChunkMeshRequest normalRequest))
                {
                    request = normalRequest;
                    hasWork = true;
                }

                if (hasWork)
                {
                    MeshData meshData = await Task.Run(() =>
                    {
                        token.ThrowIfCancellationRequested();

                        return Chunk.GetChunkSectionMeshData(
                            request.chunkData,
                            request.sectionIndex,
                            meshSectionSize
                        );

                    }, token);

                    ChunkMeshResult result = new ChunkMeshResult(
                        request.chunkData,
                        request.sectionIndex,
                        meshData,
                        request.priority
                    );

                    if (request.priority)
                        worldData.priorityCreateQueue.Enqueue(result);
                    else
                        worldData.createQueue.Enqueue(result);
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
                TryQueueLighting(neighbourPos);
            }

            TryQueueLighting(data.worldPosition);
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

        // Old:
        // worldData.queuedMeshes.Remove(chunkPos);

        // New:
        worldData.queuedMeshSections.RemoveWhere(key => key.chunkPos == chunkPos);

        chunk.state = ChunkState.DecoratedReady;

        if (!worldData.queuedLighting.Contains(chunkPos))
        {
            worldData.queuedLighting.Add(chunkPos);

            // Important fix:
            worldData.lightingQueue.Enqueue(new LightingRequest(chunk));
        }
    }

    private void ProcessLitChunks()
    {
        while (worldData.litChunkQueue.TryDequeue(out LightingResult result))
        {
            ChunkData data = result.data;
            Vector3Int chunkPos = data.worldPosition;

            worldData.queuedLighting.Remove(chunkPos);
            worldData.queuedPriorityLighting.Remove(chunkPos);

            data.state = ChunkState.LightReady;
            worldData.lightReadyChunks.Add(chunkPos);

            if (worldData.currentRenderChunks.Contains(chunkPos))
            {
                if (result.remeshSectionsOnly)
                {
                    RequestMeshSectionsInChunkRadius(
                        chunkPos,
                        result.centerBlockPos,
                        result.meshRadius,
                        result.priority
                    );
                }
                else
                {
                    // Render this chunk after lighting is finished.
                    RequestChunkRender(chunkPos, true);

                    // Important after bounded lighting:
                    // neighbour chunk border faces may sample this chunk's new light.
                    RequestNeighbourBorderMeshes(chunkPos);
                }
            }

            // Queue chunks that are waiting for this chunk's light/data.
            // Do NOT force relight here, or chunks can relight each other forever.
            foreach (Vector3Int neighbourPos in GetDirectNeighbourChunkPositions(chunkPos))
            {
                TryQueueLighting(neighbourPos);
            }

            Vector3Int belowPos = chunkPos + new Vector3Int(0, -chunkHeight, 0);
            TryQueueLighting(belowPos);
        }
    }

    private void RequestNeighbourBorderMeshes(Vector3Int chunkPos)
    {
        foreach (Vector3Int neighbourPos in GetDirectNeighbourChunkPositions(chunkPos))
        {
            if (!worldData.currentRenderChunks.Contains(neighbourPos))
                continue;

            if (!worldData.chunkDataDictionary.TryGetValue(neighbourPos, out ChunkData data))
                continue;

            if (data.state != ChunkState.LightReady)
                continue;

            RequestChunkRender(neighbourPos, true, false);
        }
    }

    private void RequestMeshSectionsInChunkRadius(
    Vector3Int chunkPos,
    Vector3Int centerBlockPos,
    int radius,
    bool priority)
    {
        if (!worldData.currentRenderChunks.Contains(chunkPos))
            return;

        if (!worldData.chunkDataDictionary.TryGetValue(chunkPos, out ChunkData data))
            return;

        if (data.state != ChunkState.LightReady)
            return;

        for (int sectionIndex = 0; sectionIndex < MeshSectionCount(); sectionIndex++)
        {
            if (!SectionIntersectsBlockRadius(chunkPos, sectionIndex, centerBlockPos, radius))
                continue;

            RequestChunkSectionRender(chunkPos, sectionIndex, true, priority);
        }
    }

    private bool SectionIntersectsBlockRadius(
    Vector3Int chunkPos,
    int sectionIndex,
    Vector3Int centerBlockPos,
    int radius)
    {
        Vector3Int min = chunkPos + new Vector3Int(
            0,
            sectionIndex * meshSectionSize,
            0
        );

        Vector3Int max = min + new Vector3Int(
            chunkSize - 1,
            meshSectionSize - 1,
            chunkSize - 1
        );

        int dx = DistanceFromRange(centerBlockPos.x, min.x, max.x);
        int dy = DistanceFromRange(centerBlockPos.y, min.y, max.y);
        int dz = DistanceFromRange(centerBlockPos.z, min.z, max.z);

        // Your light spreads in 6 directions, so Manhattan distance is correct.
        return dx + dy + dz <= radius;
    }

    private int DistanceFromRange(int value, int min, int max)
    {
        if (value < min)
            return min - value;

        if (value > max)
            return value - max;

        return 0;
    }

    private void TryQueueLighting(Vector3Int chunkPos, bool priority = false, bool forceRelight = false)
    {
        if (!worldData.chunkDataDictionary.TryGetValue(chunkPos, out ChunkData data))
            return;

        if (!forceRelight && data.state == ChunkState.LightReady)
            return;

        if (data.state != ChunkState.DecoratedReady && data.state != ChunkState.LightReady)
            return;

        if (!HasRequiredNeighbourData(chunkPos))
            return;

        if (!IsAboveChunkLightReady(chunkPos))
            return;

        if (forceRelight)
        {
            data.state = ChunkState.DecoratedReady;
            worldData.lightReadyChunks.Remove(chunkPos);
        }

        if (priority)
        {
            if (worldData.queuedPriorityLighting.Contains(chunkPos))
                return;

            worldData.queuedPriorityLighting.Add(chunkPos);
            worldData.queuedLighting.Add(chunkPos);

            worldData.priorityLightingQueue.Enqueue(new LightingRequest(data));
        }
        else
        {
            if (worldData.queuedLighting.Contains(chunkPos))
                return;

            worldData.queuedLighting.Add(chunkPos);
            worldData.lightingQueue.Enqueue(new LightingRequest(data));
        }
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

    private void RequestRelightAround(Vector3Int worldBlockPos, bool priority, int radius = 1)
    {
        int meshRadius = Mathf.Min(radius + 1, lightMeshUpdateRadius);

        foreach (Vector3Int chunkPos in GetChunksInBlockRadius(worldBlockPos, meshRadius))
        {
            if (!worldData.chunkDataDictionary.TryGetValue(chunkPos, out ChunkData data))
                continue;

            data.state = ChunkState.DecoratedReady;

            worldData.lightReadyChunks.Remove(chunkPos);

            LightingRequest request = new LightingRequest(
                data,
                worldBlockPos,
                meshRadius,
                priority
            );

            if (priority)
            {
                if (worldData.queuedPriorityLighting.Contains(chunkPos))
                    continue;

                worldData.queuedPriorityLighting.Add(chunkPos);
                worldData.queuedLighting.Add(chunkPos);

                worldData.priorityLightingQueue.Enqueue(request);
            }
            else
            {
                if (worldData.queuedLighting.Contains(chunkPos))
                    continue;

                worldData.queuedLighting.Add(chunkPos);
                worldData.lightingQueue.Enqueue(request);
            }
        }
    }

    private void RequestMeshUpdateAround(Vector3Int worldBlockPos, bool priority = false)
    {
        Vector3Int centerChunkPos = WorldDataHelper.ChunkPositionFromBlockCoords(this, worldBlockPos);

        if (!worldData.chunkDataDictionary.TryGetValue(centerChunkPos, out ChunkData chunkData))
            return;

        Vector3Int localPos = Chunk.GetBlockInChunkCoordinates(chunkData, worldBlockPos);

        int sectionIndex = localPos.y / meshSectionSize;

        RequestChunkSectionRender(centerChunkPos, sectionIndex, true, priority, true);

        // Same chunk, section below
        if (localPos.y % meshSectionSize == 0)
        {
            if (sectionIndex > 0)
                RequestChunkSectionRender(centerChunkPos, sectionIndex - 1, true, priority, true);
            else
                RequestChunkSectionRender(
                    centerChunkPos + new Vector3Int(0, -chunkHeight, 0),
                    MeshSectionCount() - 1,
                    true,
                    priority, true
                );
        }

        // Same chunk, section above
        if (localPos.y % meshSectionSize == meshSectionSize - 1)
        {
            if (sectionIndex < MeshSectionCount() - 1)
                RequestChunkSectionRender(centerChunkPos, sectionIndex + 1, true, priority, true);
            else
                RequestChunkSectionRender(
                    centerChunkPos + new Vector3Int(0, chunkHeight, 0),
                    0,
                    true,
                    priority, true
                );
        }

        // X chunk borders
        if (localPos.x == 0)
            RequestChunkSectionRender(centerChunkPos + new Vector3Int(-chunkSize, 0, 0), sectionIndex, true, priority, true);

        if (localPos.x == chunkSize - 1)
            RequestChunkSectionRender(centerChunkPos + new Vector3Int(chunkSize, 0, 0), sectionIndex, true, priority, true);

        // Z chunk borders
        if (localPos.z == 0)
            RequestChunkSectionRender(centerChunkPos + new Vector3Int(0, 0, -chunkSize), sectionIndex, true, priority, true);

        if (localPos.z == chunkSize - 1)
            RequestChunkSectionRender(centerChunkPos + new Vector3Int(0, 0, chunkSize), sectionIndex, true, priority, true);
    }

    private void MarkChunkModified(Vector3Int worldBlockPos)
    {
        Vector3Int chunkPos = WorldDataHelper.ChunkPositionFromBlockCoords(this, worldBlockPos);

        ChunkRenderer chunkRenderer = WorldDataHelper.GetChunk(this, chunkPos);

        if (chunkRenderer != null)
        {
            chunkRenderer.ModifiedByPlayer = true;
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
            while (worldData.priorityCreateQueue.TryDequeue(out ChunkMeshResult priorityItem))
            {
                CreateChunkSection(
                    priorityItem.chunkData.worldPosition,
                    priorityItem.sectionIndex,
                    priorityItem.meshData,
                    priorityItem.chunkData
                );
            }

            for (int i = 0; i < chunksPerFrame; i++)
            {
                if (!worldData.createQueue.TryDequeue(out ChunkMeshResult item))
                    break;

                CreateChunkSection(
                    item.chunkData.worldPosition,
                    item.sectionIndex,
                    item.meshData,
                    item.chunkData
                );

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

    private void CreateChunkSection(
    Vector3Int position,
    int sectionIndex,
    MeshData meshData,
    ChunkData chunkData)
    {
        if (!worldData.chunkDictionary.TryGetValue(position, out ChunkRenderer chunkRenderer))
        {
            chunkRenderer = worldRenderer.RenderEmptyChunk(position, chunkData);
            chunkRenderer.gameObject.name = $"Chunk_{position.x}_{position.y}_{position.z}";

            worldData.chunkDictionary[position] = chunkRenderer;

            chunkRenderer.CreateBlockEntities(chunkData);
        }

        chunkRenderer.ApplySectionMeshData(sectionIndex, meshData);

        ChunkMeshSectionKey key = new ChunkMeshSectionKey(position, sectionIndex);

        worldData.queuedMeshSections.Remove(key);
        worldData.queuedPriorityMeshSections.Remove(key);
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

    public bool RemoveBlock(RaycastHit hit, bool isStorage)
    {
        Vector3Int pos = GetHitBlockPos(hit);
        BlockType oldBlock = WorldDataHelper.GetBlock(this, pos);

        if (oldBlock == BlockType.Air || oldBlock == BlockType.Nothing)
            return false;

        WorldDataHelper.SetBlock(this, pos, BlockType.Air);

        RefreshBlockEntityAt(pos);

        if (isStorage)
        {
            RemoveStorage(pos);
        }

        MarkChunkModified(pos);

        bool blockLightChanged = BlockLightChanged(oldBlock, BlockType.Air);
        bool opacityChanged = BlockOpacityChanged(oldBlock, BlockType.Air);

        bool needsLocalBlockLightUpdate = blockLightChanged || opacityChanged;
        bool needsFullSkyRelight = false;

        if (BlocksSkyCompletely(oldBlock))
        {
            int currentLightHeight = GetLightHeight(pos.x, pos.z);

            if (pos.y >= currentLightHeight)
            {
                RecalculateLightHeightColumn(pos.x, pos.z);
                needsFullSkyRelight = true;
            }
        }

        if (needsFullSkyRelight)
        {
            InitializeLightForNewAirBlock(pos);

            RequestMeshUpdateAround(pos, true);

            int radius = GetRelightRadius(pos, oldBlock, BlockType.Air);
            RequestRelightAround(pos, true, radius);
        }
        else if (needsLocalBlockLightUpdate)
        {
            UpdateLocalBlockLightAndMesh(pos);
        }
        else
        {
            InitializeLightForNewAirBlock(pos);

            RequestMeshUpdateAround(pos, true);
        }

        return true;
    }

    public bool PlaceBlock(RaycastHit hit, BlockType newBlock, bool isStorage)
    {
        Vector3Int hitBlockPos = GetHitBlockPos(hit);
        Vector3Int placeNormal = GetGridNormal(hit);

        Vector3Int pos = hitBlockPos + placeNormal;

        BlockType oldBlock = WorldDataHelper.GetBlock(this, pos);

        if (!CanPlaceBlockAt(pos, oldBlock))
            return false;

        WorldDataHelper.SetBlock(this, pos, newBlock);

        if (isStorage)
        {
            AddStorageData(pos);
        }

        RefreshBlockEntityAt(pos);

        MarkChunkModified(pos);

        bool blockLightChanged = BlockLightChanged(oldBlock, newBlock);
        bool opacityChanged = BlockOpacityChanged(oldBlock, newBlock);

        bool needsLocalBlockLightUpdate = blockLightChanged || opacityChanged;
        bool needsFullSkyRelight = false;

        if (BlocksSkyCompletely(newBlock))
        {
            UpdateLightHeight(pos, newBlock);

            // Placing a skylight blocker can affect the vertical sky column.
            needsFullSkyRelight = true;
        }

        // Always update visible mesh immediately.
        RequestMeshUpdateAround(pos, true);

        if (needsFullSkyRelight)
        {
            int radius = GetRelightRadius(pos, oldBlock, newBlock);
            RequestRelightAround(pos, true, radius);
        }
        else if (needsLocalBlockLightUpdate)
        {
            UpdateLocalBlockLightAndMesh(pos);
        }

        return true;
    }

    private bool BlockLightChanged(BlockType oldBlock, BlockType newBlock)
    {
        return BlockDataManager.GetBlockEmission(oldBlock) != BlockDataManager.GetBlockEmission(newBlock);
    }

    private bool BlockOpacityChanged(BlockType oldBlock, BlockType newBlock)
    {
        // Use your existing light-blocking rule here.
        return BlocksSkyCompletely(oldBlock) != BlocksSkyCompletely(newBlock);
    }

    private void UpdateLocalBlockLightAndMesh(Vector3Int pos)
    {
        // Use 30 so nearby torches outside the edited 15-radius area
        // can still re-light into this area.
        ChunkLighting.RecalculateBlockLightAround(this, pos, 30);

        // Important:
        // The mined block is now Air, so it needs to inherit light from neighbours.
        // Otherwise the newly exposed faces sample 0 light and become black.
        if (WorldDataHelper.GetBlock(this, pos) == BlockType.Air)
        {
            InitializeLightForNewAirBlock(pos);
        }

        // Mesh only needs the nearby 15 light radius + 1 neighbour-sampling radius.
        RequestMeshSectionsAroundLight(pos, 16, true);
    }

    private void RequestMeshSectionsAroundLight(Vector3Int centerBlockPos, int radius, bool priority)
    {
        foreach (Vector3Int chunkPos in GetChunksInBlockRadius(centerBlockPos, radius))
        {
            RequestMeshSectionsInChunkRadius(
                chunkPos,
                centerBlockPos,
                radius,
                priority
            );
        }
    }

    private void RefreshBlockEntityAt(Vector3Int worldBlockPos)
    {
        Vector3Int chunkPos = WorldDataHelper.ChunkPositionFromBlockCoords(this, worldBlockPos);

        if (!worldData.chunkDictionary.TryGetValue(chunkPos, out ChunkRenderer chunkRenderer))
            return;

        ChunkData chunkData = WorldDataHelper.GetChunkData(this, worldBlockPos);

        if (chunkData == null)
            return;

        chunkRenderer.RefreshBlockEntityAt(chunkData, worldBlockPos);
    }

    private bool CanPlaceBlockAt(Vector3Int pos, BlockType oldBlock)
    {
        if (oldBlock == BlockType.Nothing)
            return false;

        if (BlockDataManager.IsBlockEntity(oldBlock))
            return false;

        if (oldBlock != BlockType.Air && oldBlock != BlockType.Water)
            return false;

        return true;
    }

    #endregion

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

    #region Storage
    public void AddStorageData(Vector3Int worldPosition)
    {
        Vector3Int chunkPos = WorldDataHelper.ChunkPositionFromBlockCoords(this, worldPosition);

        ChunkRenderer chunkRenderer = WorldDataHelper.GetChunk(this, chunkPos);

        if (chunkRenderer != null)
        {
            chunkRenderer.ModifiedByPlayer = true;
        }

        ChunkData chunkData = WorldDataHelper.GetChunkData(this, worldPosition);
        Vector3Int localPosition = worldPosition - chunkData.worldPosition;
        chunkData.chunkEntityData.AddNewStorageDataByPosition(localPosition);

    }

    public void RemoveStorage(Vector3Int pos)
    {
        ChunkData chunkData = WorldDataHelper.GetChunkData(this, pos);

        if (chunkData == null)
            return;

        chunkData.chunkEntityData.RemoveStorageDataByPosition(pos);

        MarkChunkModified(pos);
    }
    #endregion

    public BlockType GetBlockType(RaycastHit hit)
    {
        Vector3Int pos = GetHitBlockPos(hit);
        return GetBlockFromChunkCoordinates(pos.x, pos.y, pos.z);
    }

    private Vector3Int GetHitBlockPos(RaycastHit hit)
    {
        BlockEntity blockEntity = hit.collider.GetComponentInParent<BlockEntity>();

        if (blockEntity != null)
        {
            return blockEntity.worldPosition;
        }

        return GetBlockPosFromChunkMesh(hit);
    }

    private Vector3Int GetBlockPosFromChunkMesh(RaycastHit hit)
    {
        Vector3 pos = new Vector3
        {
            x = GetBlockPositionIn(hit.point.x, hit.normal.x),
            y = GetBlockPositionIn(hit.point.y, hit.normal.y),
            z = GetBlockPositionIn(hit.point.z, hit.normal.z),
        };

        return Vector3Int.RoundToInt(pos);
    }

    private Vector3Int GetGridNormal(RaycastHit hit)
    {
        Vector3 normal = hit.normal;

        float absX = Mathf.Abs(normal.x);
        float absY = Mathf.Abs(normal.y);
        float absZ = Mathf.Abs(normal.z);

        if (absX > absY && absX > absZ)
            return new Vector3Int(normal.x > 0 ? 1 : -1, 0, 0);

        if (absY > absX && absY > absZ)
            return new Vector3Int(0, normal.y > 0 ? 1 : -1, 0);

        return new Vector3Int(0, 0, normal.z > 0 ? 1 : -1);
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
        return 0;
    }

    public int MinChunkHeightPosition()
    {
        return -(worldVerticalHeight - surfaceBlockHeight);
    }

    public int SurfaceMinHeight()
    {
        return 0;
    }

    public int UndergroundMinHeight()
    {
        return -(worldVerticalHeight - surfaceBlockHeight - underworldBlockHeight);
    }

    public int UnderworldMinHeight()
    {
        return UndergroundMinHeight() - underworldBlockHeight;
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
    // Main thread
    public ConcurrentDictionary<Vector3Int, ChunkData> chunkDataDictionary;
    public Dictionary<Vector3Int, ChunkRenderer> chunkDictionary;
    public Dictionary<Vector2Int, int> lightHeightMap;

    public ConcurrentDictionary<Vector3Int, List<PendingBlock>> pendingTreeBlocks;

    // Chunk data
    public ConcurrentQueue<Vector3Int> chunkDataQueue;
    public ConcurrentQueue<ChunkData> generatedChunkDataQueue;

    // Mesh section queues
    public ConcurrentQueue<ChunkMeshRequest> meshQueue;
    public ConcurrentQueue<ChunkMeshRequest> priorityMeshQueue;

    public ConcurrentQueue<ChunkMeshResult> createQueue;
    public ConcurrentQueue<ChunkMeshResult> priorityCreateQueue;

    public HashSet<Vector3Int> queuedChunkData;
    public HashSet<Vector3Int> currentRenderChunks;

    public HashSet<ChunkMeshSectionKey> queuedMeshSections;
    public HashSet<ChunkMeshSectionKey> queuedPriorityMeshSections;

    // Lighting
    public ConcurrentQueue<LightingRequest> lightingQueue;
    public ConcurrentQueue<LightingRequest> priorityLightingQueue;
    public ConcurrentQueue<LightingResult> litChunkQueue;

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
