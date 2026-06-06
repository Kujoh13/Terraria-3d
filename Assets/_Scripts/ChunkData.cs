using UnityEngine;

public class ChunkData
{
    public BlockType[] blocks;
    public byte[] skyLight;
    public byte[] blockLight;
    public int chunkSize = 16;
    public int chunkHeight = 128;
    public World worldReference;
    public Vector3Int worldPosition;
    public ChunkState state;

    public bool modifiedByPlayer = false;
    public TreeData treeData;
    public ChunkEntityData chunkEntityData;

    public ChunkData(int chunkSize, int chunkHeight, World world, Vector3Int worldPosition)
    {
        this.chunkSize = chunkSize;
        this.chunkHeight = chunkHeight;
        this.worldReference = world;
        this.worldPosition = worldPosition;

        int totalBlocks = chunkSize * chunkHeight * chunkSize;
        blocks = new BlockType[totalBlocks];
        skyLight = new byte[totalBlocks];
        blockLight = new byte[totalBlocks];

        chunkEntityData = new ChunkEntityData();
        this.state = ChunkState.Empty;
    }
}
public enum ChunkState
{
    Empty,
    BlocksReady,
    DecoratedReady,
    LightReady,
}
