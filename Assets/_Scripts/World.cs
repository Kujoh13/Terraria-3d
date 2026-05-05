using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;

public class World : MonoBehaviour
{
    public int mapSizeInChunks = 6;
    public int chunkSize = 16, chunkHeight = 100;
    public int chunkRenderDistance = 8;
    public static int projectileLimit = 100;
    public static int mobLimit = 16;

    public string worldName = "New World";

    public WorldRenderer worldRenderer;

    public TerrainGenerator terrainGenerator;
    public Vector2Int mapSeedOffset;

    private CancellationTokenSource tasktokenSource = new CancellationTokenSource();

    public UnityEvent OnWorldCreated, OnNewChunksGenerated;

    public WorldData worldData {  get; private set; }
    public bool IsWorldCreated { get; private set; }

    public Transform projectileTransform { get; private set; }

    public static List<Transform> projectiles = new List<Transform>();
    public static List<Transform> mobs = new List<Transform>();

    public GameObject mobPrefab;

    private void Awake()
    {
        worldData = new WorldData
        {
            chunkHeight = this.chunkHeight,
            chunkSize = this.chunkSize,
            chunkDataDictionary = new Dictionary<Vector3Int, ChunkData>(),
            chunkDictionary = new Dictionary<Vector3Int, ChunkRenderer>(),
        };
    }

    private void Start()
    {
        WorldDataSaveSystem.Initialize();
    }

    public async void GenerateWorld()
    {
        await GenerateWorld(Vector3Int.zero);
    }

    private async Task GenerateWorld(Vector3Int position)
    {
        terrainGenerator.GenerateBiomePoints(position, chunkRenderDistance, chunkSize, mapSeedOffset);

        WorldGenerationData worldGenerationData = await Task.Run(() => GetPositionsThatPlayerSees(position), tasktokenSource.Token);

        foreach (Vector3Int pos in worldGenerationData.chunkPositionsToRemove)
        {
            WorldDataHelper.RemoveChunk(this, pos);
        }

        foreach (Vector3Int pos in worldGenerationData.chunkDataPositionsToRemove)
        {
            WorldDataHelper.RemoveChunkData(this, pos);
        }

        ConcurrentDictionary<Vector3Int, ChunkData> dataDictionary = null;
        try
        {
            dataDictionary = await CalculateWorldChunkData(worldGenerationData.chunkDataPositionsToCreate);
        }
        catch (Exception e)
        {
            Debug.Log("Task cancelled");
            Debug.Log(e);
            return;
        }
        
        foreach (var calculatedData in dataDictionary)
        {
            worldData.chunkDataDictionary.Add(calculatedData.Key, calculatedData.Value);
        }

        foreach(var chunkData in worldData.chunkDataDictionary.Values)
        {
            AddTreeLeaves(chunkData);
        }

        ConcurrentDictionary<Vector3Int, MeshData> meshDataDictionary = new ConcurrentDictionary<Vector3Int, MeshData>();

        List<ChunkData> dataToRender = worldData.chunkDataDictionary
            .Where(keyvaluepair => worldGenerationData.chunkPositionsToCreate.Contains(keyvaluepair.Key))
            .Select(keyvauepair => keyvauepair.Value)
            .ToList();

        try
        {
            meshDataDictionary = await CreateMeshDataAsync(dataToRender);
        }
        catch (Exception)
        {
            Debug.Log("Task cancelled");
            return;
        }
        

        StartCoroutine(ChunkCreationCoroutine(meshDataDictionary));

        OnWorldCreated?.Invoke();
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

    private Task<ConcurrentDictionary<Vector3Int, MeshData>> CreateMeshDataAsync(List<ChunkData> dataToRender)
    {
        ConcurrentDictionary < Vector3Int, MeshData > dictionary = new ConcurrentDictionary<Vector3Int, MeshData> ();

        return Task.Run(() =>
        {
            foreach (ChunkData data in dataToRender)
            {
                if (tasktokenSource.Token.IsCancellationRequested)
                {
                    tasktokenSource.Token.ThrowIfCancellationRequested();
                }
                MeshData meshData = Chunk.GetChunkMeshData(data);
                dictionary.TryAdd(data.worldPosition, meshData);
            }
            return dictionary;
        },
        tasktokenSource.Token);
    }

    private Task<ConcurrentDictionary<Vector3Int, ChunkData>> CalculateWorldChunkData(List<Vector3Int> chunkDataPositionsToCreate)
    {
        ConcurrentDictionary<Vector3Int, ChunkData> dictionary = new ConcurrentDictionary<Vector3Int, ChunkData>();

        return Task.Run(() =>
        {
            foreach (Vector3Int pos in chunkDataPositionsToCreate)
            {
                if (tasktokenSource.Token.IsCancellationRequested)
                {
                    tasktokenSource.Token.ThrowIfCancellationRequested();
                }
                ChunkData data = new ChunkData(chunkSize, chunkHeight, this, pos);
                ChunkData newData = terrainGenerator.GenerateChunkData(data, mapSeedOffset);
                ChunkData loadedData = WorldDataSaveSystem.Load(worldName, newData);
                dictionary.TryAdd(pos, loadedData);
            }
            return dictionary;
        },
        tasktokenSource.Token); 
    }

    IEnumerator ChunkCreationCoroutine(ConcurrentDictionary<Vector3Int, MeshData> meshDataDictionary)
    {
        foreach (var item in meshDataDictionary)
        {
            CreateChunk(worldData, item.Key, item.Value);
            yield return new WaitForEndOfFrame();
        }

        if (IsWorldCreated == false)
        {
            IsWorldCreated = true;
            OnWorldCreated?.Invoke();
        }
    }

    private void CreateChunk(WorldData worldData, Vector3Int position, MeshData meshData)
    {
        ChunkRenderer chunkRenderer = worldRenderer.RenderChunk(worldData, position, meshData);
        chunkRenderer.gameObject.name = $"Chunk_{position.x}_{position.y}_{position.z}";
        worldData.chunkDictionary.Add(position, chunkRenderer);

        ChunkData chunkData = worldData.chunkDataDictionary[position];
        chunkRenderer.CreateStorages(chunkData);
        chunkRenderer.CreateCraftingStations(chunkData);
    }

    private WorldGenerationData GetPositionsThatPlayerSees(Vector3Int playerPosition)
    {
        List<Vector3Int> allChunkPositionsNeeded = WorldDataHelper.GetChunkPositionsAroundPlayer(this, playerPosition);
        List<Vector3Int> allChunkDataPositionsNeeded = WorldDataHelper.GetDataPositionsAroundPlayer(this, playerPosition);

        List<Vector3Int> chunkPositionsToCreate = WorldDataHelper.SelectPositionsToCreate(worldData, allChunkPositionsNeeded, playerPosition);
        List<Vector3Int> chunkDataPositionsToCreate = WorldDataHelper.SelectDataPositionsToCreate(worldData, allChunkDataPositionsNeeded, playerPosition);

        List<Vector3Int> chunkPositionsToRemove = WorldDataHelper.GetUnneededChunks(worldData, allChunkPositionsNeeded);
        List<Vector3Int> chunkDataPositionsToRemove = WorldDataHelper.GetUnneededData(worldData, allChunkDataPositionsNeeded);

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

    public async void LoadAdditionalChunksRequest(GameObject player)
    {
        Debug.Log("Load more chunks");
        await GenerateWorld(Vector3Int.RoundToInt(player.transform.position));
        OnNewChunksGenerated?.Invoke();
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

        //Debug.Log("position is " + (pos - Vector3Int.RoundToInt(hit.normal)));
        //Debug.Log("position place is " + pos);
        //Debug.Log(blockType);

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

    public void OnDisable()
    {
        tasktokenSource.Cancel();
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
        //GameObject mob = Instantiate(mobPrefab, new Vector3(0, 20, 0), Quaternion.identity);
        //AddMob(mob.transform);
        ItemDropManager.Instance.CreateItemDrop(0, 1, new Vector3(0, 20, 0));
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
    public int chunkSize;
    public int chunkHeight;
    public Dictionary<Vector3Int, ChunkData> chunkDataDictionary;
    public Dictionary<Vector3Int, ChunkRenderer> chunkDictionary;
}
