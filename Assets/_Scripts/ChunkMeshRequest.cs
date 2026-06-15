using UnityEngine;

public struct ChunkMeshRequest
{
    public ChunkData chunkData;
    public int sectionIndex;
    public bool priority;

    public ChunkMeshRequest(ChunkData chunkData, int sectionIndex, bool priority)
    {
        this.chunkData = chunkData;
        this.sectionIndex = sectionIndex;
        this.priority = priority;
    }
}

public struct ChunkMeshSectionKey
{
    public Vector3Int chunkPos;
    public int sectionIndex;

    public ChunkMeshSectionKey(Vector3Int chunkPos, int sectionIndex)
    {
        this.chunkPos = chunkPos;
        this.sectionIndex = sectionIndex;
    }
}

public struct ChunkMeshResult
{
    public ChunkData chunkData;
    public int sectionIndex;
    public MeshData meshData;
    public bool priority;

    public ChunkMeshResult(ChunkData chunkData, int sectionIndex, MeshData meshData, bool priority)
    {
        this.chunkData = chunkData;
        this.sectionIndex = sectionIndex;
        this.meshData = meshData;
        this.priority = priority;
    }
}
