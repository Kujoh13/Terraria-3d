using UnityEngine;

public class ChunkData
{
    public BlockType[] blocks;
    public byte[] lightMap;
    public int chunkSize = 16;
    public World worldReference;
    public Vector3Int worldPosition;

    public bool modifiedByPlayer = false;
    public TreeData treeData;
    public ChunkEntityData chunkEntityData;

    public ChunkData(int chunkSize, World world, Vector3Int worldPosition)
    {
        this.chunkSize = chunkSize;
        this.worldReference = world;
        this.worldPosition = worldPosition;
        blocks = new BlockType[chunkSize * chunkSize * chunkSize];
        chunkEntityData = new ChunkEntityData();
    }
}
