using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class OreGenerator : MonoBehaviour
{
    [SerializeField]
    private List<OreSettings> ores;

    [SerializeField]
    private NoiseSettings caveNoiseSettings;

    public float caveNoiseThreshold;

    int count = 0;
    int count1 = 0;

    public bool TryGenerateOre(ChunkData chunkData, int x, int y, int z, Vector2Int mapSeedOffset, BlockType undergroundBlockType)
    {
        float caveNoise = MyNoise.OctavePerlin3D(x + mapSeedOffset.x + chunkData.worldPosition.x, y + chunkData.worldPosition.y
            , z + mapSeedOffset.y + chunkData.worldPosition.z, caveNoiseSettings);
        if (count < 50 && y < 0 && x + chunkData.worldPosition.x < 0)
        {
            //Debug.Log(caveNoise);
            count++;
        }
        if (caveNoise > caveNoiseThreshold)
        {
            Vector3Int pos = new Vector3Int(x, y - chunkData.worldPosition.y, z);
            Chunk.SetBlock(chunkData, pos, BlockType.Air);
            return true;
        }
        foreach (var ore in ores)
        {
            float oreNoise = MyNoise.OctavePerlin3D(x + mapSeedOffset.x + chunkData.worldPosition.x, y + chunkData.worldPosition.y
            , z + mapSeedOffset.y + chunkData.worldPosition.z, ore.noiseSettings);
            if (count1 < 50 && y < 0)
            {
                Debug.Log(y + " " + oreNoise);
                count1++;
            }
            if (y < ore.oreDepthThresholdStart || y > ore.oreDepthThresholdEnd)
                continue;

            

            if (oreNoise > ore.oreThreshold)
            {
                Vector3Int pos = new Vector3Int(x, y - chunkData.worldPosition.y, z);
                Chunk.SetBlock(chunkData, pos, ore.oreBlockType);
                return true;
            }
        }

        Vector3Int defaultPos = new Vector3Int(x, y - chunkData.worldPosition.y, z);
        Chunk.SetBlock(chunkData, defaultPos, undergroundBlockType);
        return true;
    }
}

[System.Serializable]
public class OreSettings
{
    public BlockType oreBlockType;
    public NoiseSettings noiseSettings;
    public int oreDepthThresholdStart = 20;
    public int oreDepthThresholdEnd = 60;
    public float oreThreshold;
}
