using System.Linq;
using UnityEditor;
using UnityEngine;

[RequireComponent (typeof(MeshFilter))]
[RequireComponent (typeof(MeshRenderer))]
[RequireComponent (typeof(MeshCollider))]
public class ChunkRenderer : MonoBehaviour
{
    MeshFilter meshFilter;
    MeshCollider meshCollider;
    Mesh mesh;
    public bool showGizmo = false;

    public ChunkData ChunkData {  get; private set; }

    public bool ModifiedByPlayer
    {
        get
        {
            return ChunkData.modifiedByPlayer;
        }
        set
        {
            ChunkData.modifiedByPlayer = value;
        }
    }

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshCollider = GetComponent<MeshCollider>();
        mesh = meshFilter.mesh;
    }

    public void InitializeChunk(ChunkData data)
    {
        this.ChunkData = data;
    }

    private void RenderMesh(MeshData meshData)
    {
        mesh.Clear();

        mesh.subMeshCount = 2;
        mesh.vertices = meshData.vertices.Concat(meshData.waterMesh.vertices).ToArray();

        mesh.SetTriangles(meshData.triangles.ToArray(), 0);
        mesh.SetTriangles(meshData.waterMesh.triangles.Select(val => val + meshData.vertices.Count).ToArray(), 1);

        mesh.uv = meshData.uvs.Concat(meshData.waterMesh.uvs).ToArray();
        mesh.RecalculateNormals();

        meshCollider.sharedMesh = null;
        Mesh collisionMesh = new Mesh();
        collisionMesh.vertices = meshData.colliderVertices.ToArray();
        collisionMesh.triangles = meshData.colliderTriangles.ToArray();
        collisionMesh.RecalculateNormals();

        meshCollider.sharedMesh = collisionMesh;
    }

    public void UpdateChunk()
    {
        RenderMesh(Chunk.GetChunkMeshData(ChunkData));
    }

    public void UpdateChunk(MeshData data)
    {
        RenderMesh(data);
    }

    public void CreateStorages(ChunkData chunkData)
    {
        if (chunkData.chunkEntityData.storages != null)
        {
            foreach (var storagePosition in chunkData.chunkEntityData.storages)
            {
                Vector3Int pos = storagePosition.pos;
                Item item = ItemDataManager.GetItemData(storagePosition.itemId);
                if (item is StorageItem storageItem)
                {
                    Storage storage = Instantiate(storageItem.prefab, pos, Quaternion.identity, transform).GetComponent<Storage>();
                    storage.InitSavedStorage(ChunkData, pos);
                }
            }
        }
    }

    public void CreateCraftingStations(ChunkData chunkData)
    {
        if (chunkData.chunkEntityData.craftingStations != null)
        {
            foreach (var craftingStationPosition in ChunkData.chunkEntityData.craftingStations)
            {
                Vector3Int pos = craftingStationPosition.pos;
                int itemId = craftingStationPosition.itemId;
                Item item = ItemDataManager.GetItemData(itemId);
                if (item is CraftingStationItem craftingStationItem)
                {
                    Instantiate(craftingStationItem.prefab, pos, Quaternion.identity, transform);
                }
            }
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (showGizmo)
        {
            if (Application.isPlaying && ChunkData != null)
            {
                if (Selection.activeObject == gameObject)
                {
                    Gizmos.color = new Color(0, 1, 0, 0.4f);
                }
                else
                {
                    Gizmos.color = new Color(1, 0, 1, 0.4f);
                }

                Gizmos.DrawCube(transform.position + new Vector3(ChunkData.chunkSize / 2f, ChunkData.chunkHeight / 2f, ChunkData.chunkSize / 2f)
                    , new Vector3(ChunkData.chunkSize, ChunkData.chunkHeight, ChunkData.chunkSize));
            }
        }

    }
#endif
}


