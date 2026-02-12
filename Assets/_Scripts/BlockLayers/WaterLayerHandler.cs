using UnityEngine;

public class WaterLayerHandler : BlockLayerHandler
{
    public int waterLevel = 1;
    protected override bool TryHandling(ChunkData chunkData, int x, int y, int z, int surfaceHeightNoise, Vector2Int mapSeedOffset)
    {
        if (y > surfaceHeightNoise && y <= waterLevel)
        {
            Vector3Int position = new Vector3Int(x, y, z);
            Chunk.SetBlock(chunkData, position, BlockType.Water);
            if (y == surfaceHeightNoise + 1)
            {
                position.y = surfaceHeightNoise;
                Chunk.SetBlock(chunkData, position, BlockType.Sand);
            }
            return true;
        }
        return false;
    }
}
