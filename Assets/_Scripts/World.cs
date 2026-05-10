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

            queuedChunkData = new HashSet<Vector3Int>(),
            queuedMeshes = new HashSet<Vector3Int>(),
            currentRenderChunks = new HashSet<Vector3Int>(),

            chunkDataQueue = new ConcurrentQueue<Vector3Int>(),
            generatedChunkDataQueue = new ConcurrentQueue<ChunkData>(),
            meshQueue = new ConcurrentQueue<ChunkData>(),
            createQueue = new ConcurrentQueue<(ChunkData, MeshData)>()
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
    }

    public void StartWorldGeneration()
    {
        hasSpawnedPlayer = false;
        StartChunkDataWorker();
        StartMeshWorker();
        StartCoroutine(ChunkCreationCoroutine());
        GenerateWorldAtPosition(Vector3Int.zero);
    }

    public void GenerateWorldAtPosition(Vector3Int position)
    {
        WorldGenerationData worldGenerationData = GetPositionsThatPlayerSees(position);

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

        // Queue NEW chunk data requests
        foreach (Vector3Int pos in worldGenerationData.chunkDataPositionsToCreate)
        {
            RequestChunkData(pos);
            //Debug.Log($"Request chunk data {pos}");
        }

        foreach (Vector3Int pos in worldGenerationData.chunkPositionsToCreate)
        {
            RequestChunkRender(pos);
            //Debug.Log($"Request chunk renderer {pos}");
        }
    }

    private void AddTreeLeaves(ChunkData chunkData)
    {
        for (int i = 0; i < chunkData.treeData.treeLeavesSolid.Count; i++)
        {
            Vector3Int pos = chunkData.treeData.treeLeavesSolid[i];
            BlockType type = chunkData.treeData.treeLeavesType[i];
            Chunk.SetBlock(chunkData, pos, type);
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

    private void RequestChunkRender(Vector3Int pos)
    {
        // Already rendered
        if (worldData.chunkDictionary.ContainsKey(pos))
            return;

        // No chunk data yet
        if (!worldData.chunkDataDictionary.TryGetValue(pos, out ChunkData data))
            return;

        // Already queued for mesh generation
        if (worldData.queuedMeshes.Contains(pos))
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
                    });

                    if (worldData.currentRenderChunks.Contains(pos))
                        worldData.meshQueue.Enqueue(data);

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

            //AddTreeLeaves(data);
        }
    }


    private IEnumerator ChunkCreationCoroutine()
    {
        while (true)
        {
            int chunksPerFrame = 8;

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

    private void CreateChunk(Vector3Int position, MeshData meshData, ChunkData chunkData)
    {
        if (worldData.chunkDictionary.ContainsKey(position))
        {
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

    private WorldGenerationData GetPositionsThatPlayerSees(Vector3Int playerPosition)
    {
        List<Vector3Int> allChunkPositionsNeeded = WorldDataHelper.GetChunkPositionsAroundPlayer(this, playerPosition);
        List<Vector3Int> allChunkDataPositionsNeeded = WorldDataHelper.GetDataPositionsAroundPlayer(this, playerPosition);

        HashSet<Vector3Int> chunkPositionsNeededSet = new HashSet<Vector3Int> (allChunkPositionsNeeded);
        HashSet<Vector3Int> chunkDataPositionsNeededSet = new HashSet<Vector3Int>(allChunkDataPositionsNeeded);

        List<Vector3Int> chunkPositionsToCreate = WorldDataHelper.SelectPositionsToCreate(worldData, allChunkPositionsNeeded, playerPosition);
        List<Vector3Int> chunkDataPositionsToCreate = WorldDataHelper.SelectDataPositionsToCreate(worldData, allChunkDataPositionsNeeded, playerPosition);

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

    internal BlockType GetBlockFromChunkCoordinates(ChunkData chunkData, int x, int y, int z)
    {
        Vector3Int pos = Chunk.ChunkPositionFromBlockCoords(this, x, y, z);
        ChunkData containerChunk = null;

        worldData.chunkDataDictionary.TryGetValue(pos, out containerChunk);

        if (containerChunk == null)
            return BlockType.Nothing;

        Vector3Int blockInChunkCoordinates = Chunk.GetBlockInChunkCoordinates(containerChunk, new Vector3Int(x, y, z));
        return Chunk.GetBlockFromChunkCoordinates(containerChunk, blockInChunkCoordinates);
    }

    internal byte GetLightFromChunkCoordinates(ChunkData chunkData, int x, int y, int z)
    {
        Vector3Int pos = Chunk.ChunkPositionFromBlockCoords(this, x, y, z);
        ChunkData containerChunk = null;

        worldData.chunkDataDictionary.TryGetValue(pos, out containerChunk);

        if (containerChunk == null)
            return 0;

        Vector3Int blockInChunkCoordinates = Chunk.GetBlockInChunkCoordinates(containerChunk, new Vector3Int(x, y, z));
        return Chunk.GetLightFromChunkCoordinates(containerChunk, blockInChunkCoordinates);
    }

    public bool SetBlock(RaycastHit hit, BlockType blockType)
    {
        ChunkRenderer chunkRenderer = hit.collider.GetComponent<ChunkRenderer>();
        if (chunkRenderer == null)
            return false;

        Vector3Int pos = GetBlockPos(hit);
        WorldDataHelper.SetBlock(chunkRenderer.ChunkData.worldReference, pos, blockType);
        chunkRenderer.ModifiedByPlayer = true;

        if (Chunk.IsOnEdge(chunkRenderer.ChunkData, pos))
        {
            List<ChunkData> neighbourDataList = Chunk.GetEdgeNeighbourChunk(chunkRenderer.ChunkData, pos);
            foreach (ChunkData neighbourData in neighbourDataList)
            {
                ChunkRenderer chunkToUpdate = WorldDataHelper.GetChunk(neighbourData.worldReference, neighbourData.worldPosition);
                if (chunkToUpdate != null)
                    chunkToUpdate.UpdateChunk();
            }
        }

        chunkRenderer.UpdateChunk();
        return true;
    }

    public bool PlaceBlock(RaycastHit hit, BlockType blockType)
    {
        Vector3Int pos = GetBlockPos(hit) + Vector3Int.RoundToInt(hit.normal);
        Vector3Int chunkPos = WorldDataHelper.ChunkPositionFromBlockCoords(this, pos);
        ChunkRenderer chunkRenderer = WorldDataHelper.GetChunk(this, chunkPos);
        if (chunkRenderer == null) 
            return false;

        WorldDataHelper.SetBlock(chunkRenderer.ChunkData.worldReference, pos, blockType);
        chunkRenderer.ModifiedByPlayer = true;

        if (Chunk.IsOnEdge(chunkRenderer.ChunkData, pos))
        {
            List<ChunkData> neighbourDataList = Chunk.GetEdgeNeighbourChunk(chunkRenderer.ChunkData, pos);
            foreach (ChunkData neighbourData in neighbourDataList)
            {
                ChunkRenderer chunkToUpdate = WorldDataHelper.GetChunk(neighbourData.worldReference, neighbourData.worldPosition);
                if (chunkToUpdate != null)
                    chunkToUpdate.UpdateChunk();
            }
        }

        chunkRenderer.UpdateChunk();
        return true;
    }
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
        return GetBlockFromChunkCoordinates(chunkRenderer.ChunkData, pos.x, pos.y, pos.z);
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

public struct WorldData
{
    //Main thread
    public Dictionary<Vector3Int, ChunkData> chunkDataDictionary;
    public Dictionary<Vector3Int, ChunkRenderer> chunkDictionary;


    //Worker queues
    public ConcurrentQueue<Vector3Int> chunkDataQueue;
    public ConcurrentQueue<ChunkData> generatedChunkDataQueue;
    public ConcurrentQueue<ChunkData> meshQueue;
    public ConcurrentQueue<(ChunkData, MeshData)> createQueue;


    public HashSet<Vector3Int> queuedChunkData;
    public HashSet<Vector3Int> currentRenderChunks;
    public HashSet<Vector3Int> queuedMeshes;
}
