using UnityEngine;

public class BlockEntity : MonoBehaviour
{
    protected World world;
    protected Vector3Int worldPosition;
    protected BlockType blockType;

    public virtual void Initialize(World world, Vector3Int worldPosition, BlockType blockType)
    {
        this.world = world;
        this.worldPosition = worldPosition;
        this.blockType = blockType;
    }
}