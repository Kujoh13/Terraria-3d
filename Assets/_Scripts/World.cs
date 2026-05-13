using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.Events;

public class World : MonoBehaviour
{
    [Header("World Settings")]
    public int chunkSize = 16;
    public int worldHorizontalChunkSize = 80;
    public int worldVerticalChunkSize = 24;
    public int surfaceChunkSize = 8;
    public int underworldChunkSize = 4;
    public int chunksPerFrame = 8;
    
    public int chunkRenderDistanceHorizontal = 8;
    public int chunkRenderDistanceVertical = 1;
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
            chunkDataDictionary = new Dictionary<Vector3Int, ChunkData>(),
            chunkDictionary = new Dictionary<Vector3Int, ChunkRenderer>(),
            lightHeightMap = new Dictionary<Vector2Int, int>(),

            queuedChunkData = new HashSet<Vector3Int>(),
            queuedMeshes = new HashSet<Vector3Int>(),
            currentRenderChunks = new HashSet<Vector3Int>(),

            chunkDataQueue = new ConcurrentQueue<Vector3Int>(),
            generatedChunkDataQueue = new ConcurrentQueue<ChunkData>(),
            meshQueue = new ConcurrentQueue<ChunkData>(),
            createQueue = new ConcurrentQueue<(ChunkData, MeshData)>(),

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
        GenerateWorldAtPosition(Vector3Int.zero);
    }

    public void GenerateWorldAtPosition(Vector3Int playerChunkPosition, Vector3Int? delta = null)
    {
        WorldGenerationData worldGenerationData;
        if (delta.HasValue == false)
        {
            worldGenerationData = GetPositionsThatPlayerSees(playerChunkPosition);
        }
        else
        {
            worldGenerationData = GetPositionsThatPlayerSees(playerChunkPosition, delta.Value);
        }

        foreach (Vector3Int pos in worldGenerationData.chunkPositionsToRemove)
        {
            WorldDataHelper.RemoveChunk(this, pos);
        }

        foreach (Vector3Int pos in worldGenerationData.chunkDataPositionsToRemove)
        {
            WorldDataHelper.RemoveChunkData(this, pos);
        }

        worldData.currentRenderChunks.Clear();

        foreach (var pos in worldGenerationData.chunkPositionsToCreate)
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

    private void RequestChunkRender(Vector3Int pos, bool forceUpdate = false)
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

                        ChunkData chunkData = new ChunkData(chunkSize, this, pos);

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
                if (worldData.meshQueue.TryDequeue(out ChunkData data))
                {
                    MeshData meshData = await Task.Run(() =>
                    {
                        token.ThrowIfCancellationRequested();
                        return Chunk.GetChunkMeshData(data);
                    });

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

        if (!HasRequiredNeighbourData(chunkPos))
            return;

        AddTreeLeaves(data);

        data.state = ChunkState.DecoratedReady;

        TryQueueLighting(chunkPos);

        foreach (Vector3Int neighbourPos in GetDirectNeighbourChunkPositions(chunkPos))
        {
            TryQueueLighting(neighbourPos);
        }
    }

    private void AddTreeLeaves(ChunkData sourceChunk)
    {
        if (sourceChunk.treeData == null)
            return;

        HashSet<Vector3Int> affectedChunks = new HashSet<Vector3Int>();

        for (int i = 0; i < sourceChunk.treeData.treeLeavesSolid.Count; i++)
        {
            // treeLeavesSolid is LOCAL to sourceChunk
            Vector3Int localPos = sourceChunk.treeData.treeLeavesSolid[i];

            // Convert local chunk position to world position
            Vector3Int worldPos = sourceChunk.worldPosition + localPos;

            BlockType blockType = sourceChunk.treeData.treeLeavesType[i];

            WorldDataHelper.SetBlock(this, worldPos, blockType);

            UpdateLightHeight(worldPos, blockType);

            Vector3Int affectedChunkPos = WorldDataHelper.ChunkPositionFromBlockCoords(this, worldPos);

            affectedChunks.Add(affectedChunkPos);
        }

        sourceChunk.state = ChunkState.DecoratedReady;

        foreach (Vector3Int affectedChunkPos in affectedChunks)
        {
            TryQueueLighting(affectedChunkPos);
        }
    }

    private void ProcessLitChunks()
    {
        while (worldData.litChunkQueue.TryDequeue(out ChunkData data))
        {
            Vector3Int chunkPos = data.worldPosition;

            worldData.queuedLighting.Remove(chunkPos);
            worldData.queuedPriorityLighting.Remove(chunkPos);
            worldData.lightReadyChunks.Add(chunkPos);

            if (worldData.currentRenderChunks.Contains(chunkPos))
            {
                RequestChunkRender(chunkPos, true);
            }

            Vector3Int belowPos = chunkPos + new Vector3Int(0, -chunkSize, 0);
            TryQueueLighting(belowPos);

            foreach (Vector3Int neighbourPos in GetDirectNeighbourChunkPositions(chunkPos))
            {
                TryQueueLighting(neighbourPos);
            }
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
        Vector3Int abovePos = chunkPos + new Vector3Int(0, chunkSize, 0);

        // No chunk above world max height.
        if (abovePos.y > MaxChunkHeightPosition())
            return true;

        if (!worldData.chunkDataDictionary.TryGetValue(abovePos, out ChunkData aboveChunk))
            return false;

        return aboveChunk.state == ChunkState.LightReady;
    }

    private void RequestRelightAround(Vector3Int worldBlockPos, bool priority)
    {
        Vector3Int centerChunkPos =
            WorldDataHelper.ChunkPositionFromBlockCoords(this, worldBlockPos);

        foreach (Vector3Int chunkPos in GetRelightChunks(centerChunkPos))
        {
            if (!worldData.chunkDataDictionary.TryGetValue(chunkPos, out ChunkData data))
                continue;

            data.state = ChunkState.DecoratedReady;

            worldData.lightReadyChunks.Remove(chunkPos);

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

    private void RequestMeshUpdateAround(Vector3Int worldBlockPos)
    {
        Vector3Int centerChunkPos =
            WorldDataHelper.ChunkPositionFromBlockCoords(this, worldBlockPos);

        RequestChunkRender(centerChunkPos, true);

        if (!worldData.chunkDataDictionary.TryGetValue(centerChunkPos, out ChunkData chunkData))
            return;

        Vector3Int localPos =
            Chunk.GetBlockInChunkCoordinates(chunkData, worldBlockPos);

        if (localPos.x == 0)
            RequestChunkRender(centerChunkPos + new Vector3Int(-chunkSize, 0, 0), true);

        if (localPos.x == chunkSize - 1)
            RequestChunkRender(centerChunkPos + new Vector3Int(chunkSize, 0, 0), true);

        if (localPos.y == 0)
            RequestChunkRender(centerChunkPos + new Vector3Int(0, -chunkSize, 0), true);

        if (localPos.y == chunkSize - 1)
            RequestChunkRender(centerChunkPos + new Vector3Int(0, chunkSize, 0), true);

        if (localPos.z == 0)
            RequestChunkRender(centerChunkPos + new Vector3Int(0, 0, -chunkSize), true);

        if (localPos.z == chunkSize - 1)
            RequestChunkRender(centerChunkPos + new Vector3Int(0, 0, chunkSize), true);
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

        foreach (Vector3Int neighbourPos in GetDirectNeighbourChunkPositions(chunkPos))
        {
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
        int size = chunkSize;

        return new List<Vector3Int>
        {
            chunkPos + new Vector3Int( size, 0, 0),
            chunkPos + new Vector3Int(-size, 0, 0),

            chunkPos + new Vector3Int(0,  size, 0),
            chunkPos + new Vector3Int(0, -size, 0),

            chunkPos + new Vector3Int(0, 0,  size),
            chunkPos + new Vector3Int(0, 0, -size),
        };
    }

    private IEnumerable<Vector3Int> GetRelightChunks(Vector3Int centerChunkPos)
    {
        yield return centerChunkPos;

        int size = chunkSize;

        yield return centerChunkPos + new Vector3Int(size, 0, 0);
        yield return centerChunkPos + new Vector3Int(-size, 0, 0);
        yield return centerChunkPos + new Vector3Int(0, size, 0);
        yield return centerChunkPos + new Vector3Int(0, -size, 0);
        yield return centerChunkPos + new Vector3Int(0, 0, size);
        yield return centerChunkPos + new Vector3Int(0, 0, -size);
    }

    private bool BlockChangeNeedsRelight(Vector3Int pos, BlockType oldBlock, BlockType newBlock)
    {
        if (BlocksSkyCompletely(oldBlock) != BlocksSkyCompletely(newBlock))
            return true;

        if (oldBlock == BlockType.Water || newBlock == BlockType.Water)
            return true;

        if (WorldDataHelper.GetLight(this, pos) > 0)
            return true;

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
            if (WorldDataHelper.GetLight(this, pos + dir) > 0)
                return true;
        }

        return false;
    }

    private List<Vector3Int> GetNearbyChunkPositions(Vector3Int centerChunkPos, int radius)
    {
        List<Vector3Int> result = new List<Vector3Int>();

        int size = chunkSize;

        for (int x = -radius; x <= radius; x++)
        {
            for (int y = -radius; y <= radius; y++)
            {
                for (int z = -radius; z <= radius; z++)
                {
                    Vector3Int pos = centerChunkPos + new Vector3Int(
                        x * size,
                        y * size,
                        z * size
                    );

                    result.Add(pos);
                }
            }
        }

        return result;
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

        for (int y = MaxChunkHeightPosition() + chunkSize - 1; y >= MinChunkHeightPosition(); y--)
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

        if (blockType == BlockType.Nothing)
            return true;

        return BlockDataManager.blockTextureDataDictionary[(int)blockType].isSolid;
    }

    private void CreateChunk(Vector3Int position, MeshData meshData, ChunkData chunkData)
    {
        if (worldData.chunkDictionary.TryGetValue(position, out ChunkRenderer existingRenderer))
        {
            existingRenderer.ApplyMeshData(meshData);
            worldData.queuedMeshes.Remove(position);
            return;
        }
        ChunkRenderer chunkRenderer = worldRenderer.RenderChunk(position, meshData, chunkData);
        chunkRenderer.gameObject.name = $"Chunk_{position.x}_{position.y}_{position.z}";

        worldData.chunkDictionary[position] = chunkRenderer;
        worldData.queuedMeshes.Remove(position);

        chunkRenderer.CreateStorages(chunkData);
        chunkRenderer.CreateCraftingStations(chunkData);
    }

    private WorldGenerationData GetPositionsThatPlayerSees(Vector3Int playerChunkPosition)
    {
        List<Vector3Int> allChunkPositionsNeeded = WorldDataHelper.GetChunkPositionsAroundPlayer(this, playerChunkPosition);
        List<Vector3Int> allChunkDataPositionsNeeded = WorldDataHelper.GetDataPositionsAroundPlayer(this, playerChunkPosition);

        HashSet<Vector3Int> chunkPositionsNeededSet = new HashSet<Vector3Int> (allChunkPositionsNeeded);
        HashSet<Vector3Int> chunkDataPositionsNeededSet = new HashSet<Vector3Int>(allChunkDataPositionsNeeded);

        List<Vector3Int> chunkPositionsToCreate = WorldDataHelper.SelectPositionsToCreate(worldData, allChunkPositionsNeeded, playerChunkPosition);
        List<Vector3Int> chunkDataPositionsToCreate = WorldDataHelper.SelectDataPositionsToCreate(worldData, allChunkDataPositionsNeeded, playerChunkPosition);

        List<Vector3Int> chunkPositionsToRemove = WorldDataHelper.GetUnneededChunks(worldData, chunkPositionsNeededSet);
        List<Vector3Int> chunkDataPositionsToRemove = WorldDataHelper.GetUnneededData(worldData, chunkDataPositionsNeededSet);

        WorldGenerationData data = new WorldGenerationData
        {
            chunkPositionsToCreate = chunkPositionsToCreate,
            chunkDataPositionsToCreate = chunkDataPositionsToCreate,
            chunkPositionsToRemove = chunkPositionsToRemove,
            chunkDataPositionsToRemove = chunkDataPositionsToRemove,
        };
        return data;
    }

    private WorldGenerationData GetPositionsThatPlayerSees(Vector3Int playerChunkPosition, Vector3Int delta)
    {
        List<Vector3Int> chunkPositionsToCreate = WorldDataHelper.GetChunkPositionsToCreate(this, playerChunkPosition, delta);
        List<Vector3Int> chunkDataPositionsToCreate = WorldDataHelper.GetChunkDataPositionsToCreate(this, playerChunkPosition, delta);

        List<Vector3Int> chunkPositionsToRemove = WorldDataHelper.GetChunkPositionsToRemove(this, playerChunkPosition, delta);
        List<Vector3Int> chunkDataPositionsToRemove = WorldDataHelper.GetChunkDataPositionsToRemove(this, playerChunkPosition, delta);

        WorldGenerationData data = new WorldGenerationData
        {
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

    public bool RemoveBlock(RaycastHit hit)
    {
        Vector3Int pos = GetRemoveBlockPos(hit);

        BlockType oldBlock = WorldDataHelper.GetBlock(this, pos);

        if (oldBlock == BlockType.Air || oldBlock == BlockType.Nothing)
            return false;

        WorldDataHelper.SetBlock(this, pos, BlockType.Air);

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

        if (needsRelight)
        {
            RequestRelightAround(pos, true);
        }
        else
        {
            RequestMeshUpdateAround(pos);
        }

        return true;
    }

    public bool PlaceBlock(RaycastHit hit, BlockType newBlock)
    {
        Vector3Int pos = GetPlaceBlockPos(hit);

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

        if (needsRelight)
        {
            RequestRelightAround(pos, true);
        }
        else
        {
            RequestMeshUpdateAround(pos);
        }

        return true;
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

    private Vector3Int GetRemoveBlockPos(RaycastHit hit)
    {
        Vector3 pointInsideBlock = hit.point - hit.normal * 0.01f;
        return Vector3Int.FloorToInt(pointInsideBlock);
    }

    private Vector3Int GetPlaceBlockPos(RaycastHit hit)
    {
        Vector3 pointOutsideBlock = hit.point + hit.normal * 0.01f;
        return Vector3Int.FloorToInt(pointOutsideBlock);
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
        return (surfaceChunkSize - 1) * chunkSize;
    }

    public int MinChunkHeightPosition()
    {
        return -(worldHorizontalChunkSize - surfaceChunkSize) * chunkSize;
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
    public List<Vector3Int> chunkPositionsToCreate;
    public List<Vector3Int> chunkDataPositionsToCreate;

    public List<Vector3Int> chunkPositionsToRemove;
    public List<Vector3Int> chunkDataPositionsToRemove;
}

public class WorldData
{
    //Main thread
    public Dictionary<Vector3Int, ChunkData> chunkDataDictionary;
    public Dictionary<Vector3Int, ChunkRenderer> chunkDictionary;
    public Dictionary<Vector2Int, int> lightHeightMap;


    //ChunkData
    public ConcurrentQueue<Vector3Int> chunkDataQueue;
    public ConcurrentQueue<ChunkData> generatedChunkDataQueue;
    public ConcurrentQueue<ChunkData> meshQueue;
    public ConcurrentQueue<(ChunkData, MeshData)> createQueue;
    
    //Chunk
    public HashSet<Vector3Int> queuedChunkData;
    public HashSet<Vector3Int> currentRenderChunks;
    public HashSet<Vector3Int> queuedMeshes;


    //Light
    public ConcurrentQueue<ChunkData> lightingQueue;
    public ConcurrentQueue<ChunkData> litChunkQueue;
    public ConcurrentQueue<ChunkData> priorityLightingQueue;

    public HashSet<Vector3Int> queuedLighting;
    public HashSet<Vector3Int> queuedPriorityLighting;
    public HashSet<Vector3Int> lightReadyChunks;
}
