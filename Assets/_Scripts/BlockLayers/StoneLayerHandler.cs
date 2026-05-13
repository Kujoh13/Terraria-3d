using UnityEngine;

public class StoneLayerHandler : BlockLayerHandler
{
    [Range(0, 1)]
    public float stoneThreshHold = 0.5f; ///if swap block to stone or not

    public int stoneDepth = 20;

    [SerializeField]
    private NoiseSettings stoneNoiseSettings;

    public DomainWarping domainWarping;

    protected override bool TryHandling(ChunkData chunkData, int x, int y, int z, int surfaceHeightNoise, Vector2Int mapSeedOffset)
    {
        if (y > surfaceHeightNoise)
            return false;

        stoneNoiseSettings.worldOffset = mapSeedOffset;
        float stoneNoise = domainWarping.GenerateDomainNoise(chunkData.worldPosition.x + x, chunkData.worldPosition.z + z, stoneNoiseSettings);

        if (stoneNoise > stoneThreshHold)
        {
            int startPosition = Mathf.Max(y, surfaceHeightNoise - stoneDepth);
            int endPosition = Mathf.Min(y + chunkData.chunkSize, surfaceHeightNoise + 1);
            for (int i = startPosition; i < endPosition; i++)
            {
                Vector3Int pos = new Vector3Int(x, i - chunkData.worldPosition.y, z);
                Chunk.SetBlock(chunkData, pos, BlockType.Stone);
            }
            return true;
        }

        return false;
    }
}
