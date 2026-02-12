using UnityEngine;

public class TreeGenerator : MonoBehaviour 
{
    /// Source: https://www.gdcvault.com/play/1025192/Math-for-Game-Programmers-Discrete

    public NoiseSettings treeNoiseSettings;
    public DomainWarping domainWarping;

    public TreeData GenerateTreeData(ChunkData chunkData, Vector2Int mapSeedOffset)
    {
        treeNoiseSettings.worldOffset = mapSeedOffset;
        TreeData treeData = new TreeData();
        float[,] noiseData = GenerateTreeData(chunkData, treeNoiseSettings);
        treeData.treePositions = DataProcessing.FindLocalMaxima(noiseData, chunkData.worldPosition.x, chunkData.worldPosition.z);
        return treeData;
    }

    public float[,] GenerateTreeData(ChunkData chunkData, NoiseSettings treeNoiseSettings)
    {
        float[,] noiseMax = new float[chunkData.chunkSize, chunkData.chunkSize];
        int xMax = chunkData.worldPosition.x + chunkData.chunkSize;
        int xMin = chunkData.worldPosition.x;
        int zMax = chunkData.worldPosition.z + chunkData.chunkSize;
        int zMin = chunkData.worldPosition.z;
        int xIndex = 0, zIndex = 0;
        for (int x = xMin; x < xMax; x++)
        {
            for (int z = zMin; z < zMax; z++)
            {
                noiseMax[xIndex, zIndex] = domainWarping.GenerateDomainNoise(x, z, treeNoiseSettings);
                zIndex++;
            }
            xIndex++;
            zIndex = 0;
        }
        return noiseMax;
    }
}
