using UnityEngine;

public class UndergroundLayerHandler : BlockLayerHandler
{
    public BlockType undergroundBlockType;

    public BlockType underSurfaceBlockType;

    public int surfaceDepth = 10;

    public OreGenerator oreGenerator;

    protected override bool TryHandling(
        ChunkData chunkData,
        int x, int y, int z,
        int surfaceHeightNoise,
        Vector2Int mapSeedOffset)
    {
        if (y < surfaceHeightNoise)
        {
            if (y + surfaceDepth >= surfaceHeightNoise)
            {
                Vector3Int position = new Vector3Int(x, y - chunkData.worldPosition.y, z);
                Chunk.SetBlock(chunkData, position, underSurfaceBlockType);
            }
            else if (oreGenerator != null && y + surfaceDepth < surfaceHeightNoise)
            {
                oreGenerator.TryGenerateOre(chunkData, x, y, z, mapSeedOffset, undergroundBlockType);
            }
            else
            {
                Vector3Int position = new Vector3Int(x, y - chunkData.worldPosition.y, z);
                Chunk.SetBlock(chunkData, position, undergroundBlockType);
            }
            return true;
        }

        return false;
    }
}
