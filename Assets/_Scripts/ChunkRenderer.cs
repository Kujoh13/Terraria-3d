using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public class ChunkRenderer : MonoBehaviour
{
    private MeshRenderer parentRenderer;

    private readonly Dictionary<int, ChunkMeshSection> meshSections =
        new Dictionary<int, ChunkMeshSection>();

    private readonly Dictionary<Vector3Int, GameObject> blockEntityObjects =
    new Dictionary<Vector3Int, GameObject>();

    public bool showGizmo = false;

    public ChunkData ChunkData { get; private set; }

    public bool ModifiedByPlayer
    {
        get
        {
            return ChunkData != null && ChunkData.modifiedByPlayer;
        }
        set
        {
            if (ChunkData != null)
                ChunkData.modifiedByPlayer = value;
        }
    }

    private void Awake()
    {
        parentRenderer = GetComponent<MeshRenderer>();

        // Parent object is now only a container.
        // Child section objects render the actual meshes.
        if (parentRenderer != null)
            parentRenderer.enabled = false;
    }

    public void InitializeChunk(ChunkData data)
    {
        ChunkData = data;
    }

    public bool HasSectionMesh(int sectionIndex)
    {
        return meshSections.ContainsKey(sectionIndex) &&
               meshSections[sectionIndex].mesh != null &&
               meshSections[sectionIndex].mesh.vertexCount > 0;
    }

    public void ApplySectionMeshData(int sectionIndex, MeshData meshData)
    {
        ChunkMeshSection section = GetOrCreateSection(sectionIndex);
        RenderMesh(section, sectionIndex, meshData);
    }

    private ChunkMeshSection GetOrCreateSection(int sectionIndex)
    {
        if (meshSections.TryGetValue(sectionIndex, out ChunkMeshSection section))
            return section;

        GameObject sectionObject = new GameObject($"MeshSection_{sectionIndex}");

        sectionObject.layer = gameObject.layer;
        sectionObject.tag = gameObject.tag;

        sectionObject.transform.SetParent(transform, false);
        sectionObject.transform.localPosition = Vector3.zero;
        sectionObject.transform.localRotation = Quaternion.identity;
        sectionObject.transform.localScale = Vector3.one;

        MeshFilter meshFilter = sectionObject.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = sectionObject.AddComponent<MeshRenderer>();
        MeshCollider meshCollider = sectionObject.AddComponent<MeshCollider>();

        if (parentRenderer != null)
            meshRenderer.sharedMaterials = parentRenderer.sharedMaterials;

        Mesh mesh = new Mesh();
        mesh.name = $"ChunkSectionMesh_{sectionIndex}";
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        meshFilter.sharedMesh = mesh;

        section = new ChunkMeshSection
        {
            gameObject = sectionObject,
            meshFilter = meshFilter,
            meshRenderer = meshRenderer,
            meshCollider = meshCollider,
            mesh = mesh
        };

        meshSections.Add(sectionIndex, section);

        return section;
    }

    private void RenderMesh(ChunkMeshSection section, int sectionIndex, MeshData meshData)
    {
        Mesh mesh = section.mesh;

        mesh.Clear();

        int solidVertexCount = meshData.vertices.Count;

        mesh.subMeshCount = 2;

        mesh.vertices = meshData.vertices
            .Concat(meshData.waterMesh.vertices)
            .ToArray();

        mesh.SetTriangles(meshData.triangles.ToArray(), 0);

        mesh.SetTriangles(
            meshData.waterMesh.triangles
                .Select(index => index + solidVertexCount)
                .ToArray(),
            1
        );

        mesh.uv = meshData.uvs
            .Concat(meshData.waterMesh.uvs)
            .ToArray();

        mesh.colors = meshData.colors
            .Concat(meshData.waterMesh.colors)
            .ToArray();

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        Mesh collisionMesh = new Mesh();
        collisionMesh.name = $"ChunkSectionCollider_{sectionIndex}";
        collisionMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        collisionMesh.vertices = meshData.colliderVertices.ToArray();
        collisionMesh.triangles = meshData.colliderTriangles.ToArray();

        collisionMesh.RecalculateNormals();
        collisionMesh.RecalculateBounds();

        section.meshCollider.sharedMesh = null;
        section.meshCollider.sharedMesh = collisionMesh;

        bool hasVisibleMesh = mesh.vertexCount > 0;
        bool hasColliderMesh = collisionMesh.vertexCount > 0;

        section.gameObject.SetActive(hasVisibleMesh || hasColliderMesh);

        //// Temporary debug.
        //if (hasVisibleMesh)
        //{
        //    Debug.Log(
        //        $"{gameObject.name} section {sectionIndex} rendered. " +
        //        $"Vertices: {mesh.vertexCount}, Triangles: {mesh.triangles.Length}"
        //    );
        //}
    }

    public void ClearForReuse()
    {
        ClearBlockEntities();

        foreach (ChunkMeshSection section in meshSections.Values)
        {
            if (section.mesh != null)
                section.mesh.Clear();

            if (section.meshCollider != null)
                section.meshCollider.sharedMesh = null;

            if (section.gameObject != null)
                section.gameObject.SetActive(false);
        }
    }

    public void CreateBlockEntities(ChunkData chunkData)
    {
        ClearBlockEntities();

        for (int x = 0; x < chunkData.chunkSize; x++)
        {
            for (int y = 0; y < chunkData.chunkHeight; y++)
            {
                for (int z = 0; z < chunkData.chunkSize; z++)
                {
                    Vector3Int localPos = new Vector3Int(x, y, z);
                    Vector3Int worldPos = chunkData.worldPosition + localPos;

                    CreateBlockEntityAt(chunkData, worldPos);
                }
            }
        }
    }

    public void RefreshBlockEntityAt(ChunkData chunkData, Vector3Int worldPos)
    {
        RemoveBlockEntityAt(worldPos);
        CreateBlockEntityAt(chunkData, worldPos);
    }

    private void CreateBlockEntityAt(ChunkData chunkData, Vector3Int worldPos)
    {
        Vector3Int localPos = worldPos - chunkData.worldPosition;

        BlockType blockType = Chunk.GetBlockFromChunkCoordinates(chunkData, localPos);

        if (blockType == BlockType.Air || blockType == BlockType.Nothing)
            return;

        var blockData = BlockDataManager.blockTextureDataDictionary[(int)blockType];

        if (!blockData.createBlockEntity)
            return;

        if (blockData.entityPrefab == null)
            return;

        GameObject obj = Instantiate(
            blockData.entityPrefab,
            worldPos,
            Quaternion.identity,
            transform
        );

        obj.layer = gameObject.layer;
        obj.tag = gameObject.tag;

        blockEntityObjects[worldPos] = obj;

        if (obj.TryGetComponent(out BlockEntity blockEntity))
        {
            blockEntity.Initialize(
                chunkData.worldReference,
                chunkData,
                worldPos,
                blockType
            );
        }
    }

    private void RemoveBlockEntityAt(Vector3Int worldPos)
    {
        if (!blockEntityObjects.TryGetValue(worldPos, out GameObject obj))
            return;

        if (obj != null)
            Destroy(obj);

        blockEntityObjects.Remove(worldPos);
    }

    private void ClearBlockEntities()
    {
        foreach (GameObject obj in blockEntityObjects.Values)
        {
            if (obj != null)
                Destroy(obj);
        }

        blockEntityObjects.Clear();
    }
}

public class ChunkMeshSection
{
    public GameObject gameObject;
    public MeshFilter meshFilter;
    public MeshRenderer meshRenderer;
    public MeshCollider meshCollider;
    public Mesh mesh;
}