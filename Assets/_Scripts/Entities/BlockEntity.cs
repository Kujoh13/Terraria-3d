using UnityEngine;

public abstract class BlockEntity : MonoBehaviour
{
    public World world;
    public ChunkData chunkData;
    public Vector3Int worldPosition;
    public BlockType blockType;

    public virtual void Initialize(World world, ChunkData chunkData, Vector3Int worldPosition, BlockType blockType)
    {
        this.world = world;
        this.chunkData = chunkData;
        this.worldPosition = worldPosition;
        this.blockType = blockType;
    }
}