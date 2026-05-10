using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TerrainGenerator: MonoBehaviour 
{
    /// article 1: https://link.springer.com/article/10.1007/s00371-020-01920-7
    /// article 2: https://en.wikipedia.org/wiki/Biome
    
    private List<Vector3Int> biomeCenters = new List<Vector3Int>();
    private List<float> biomeTemperature = new List<float>();
    private List<float> biomeHumidity = new List<float>();

    [SerializeField]
    private NoiseSettings biomeTemperatureNoise;

    [SerializeField]
    private NoiseSettings biomeHumidityNoise;

    public DomainWarping biomeDomainWarping;

    [SerializeField]
    private List<BiomeData> biomeGeneratorsData = new List<BiomeData>();

    private int[] heightMap;
    private byte[] biomeMap;
    private int minPositionX, minPositionZ;
    private int worldSizeInBlocks;
    private int biomeGridSize;

    private World world;

    private void Start()
    {
        world = FindAnyObjectByType<World>();
        worldSizeInBlocks = world.worldHorizontalChunkSize * world.chunkSize;
        heightMap = new int[worldSizeInBlocks * worldSizeInBlocks];
        biomeMap = new byte[worldSizeInBlocks * worldSizeInBlocks];
        minPositionX = -worldSizeInBlocks / 2;
        minPositionZ = -worldSizeInBlocks / 2;
        biomeGridSize = world.worldHorizontalChunkSize / world.biomeChunkSize;

        GenerateBiomePoints(world.biomeChunkSize, world.chunkSize, world.mapSeedOffset);

        PrecalculateBiomeMap(worldSizeInBlocks);

        //Debug.Log(GetBiomeGeneratorFromPosition(new Vector3Int(-16, 0, 0)).gameObject.name);
    }

    private int GetMapId(Vector3Int position)
    {
        int x = position.x - minPositionX;
        int z = position.z - minPositionZ;
        int id = x * worldSizeInBlocks + z;
        return x * worldSizeInBlocks + z;
    }

    private BiomeGenerator GetBiomeGeneratorFromPosition(Vector3Int position)
    {
        return biomeGeneratorsData[biomeMap[GetMapId(position)]].biomeGenerator;
    }

    private int GetHeightFromPosition(Vector3Int position)
    {
        return heightMap[GetMapId(position)];
    }

    private byte GetBiomeID(BiomeGenerator biomeGenerator)
    {
        for (byte i = 0; i < biomeGeneratorsData.Count; i++)
        {
            if (biomeGeneratorsData[i].biomeGenerator == biomeGenerator)
            {
                return i;
            }
        }

        return 0;
    }

    private void PrecalculateBiomeMap(int worldSizeInBlocks)
    {
        BiomeGeneratorSelection selection = null;
        for (int x = minPositionX; x < minPositionX + worldSizeInBlocks; x++)
        {
            for (int z = minPositionZ; z < minPositionZ + worldSizeInBlocks; z++)
            {

                Vector3Int worldPos = new Vector3Int(x, 0, z);

                selection = SelectBiomeGenerator(worldPos, true);

                int mapID = GetMapId(worldPos);

                // Store biome index
                biomeMap[mapID] = GetBiomeID(selection.biomeGenerator);

                // Store precalculated height
                heightMap[mapID] = selection.terrainSurfaceHeight ?? 0;
            }
        }

        Debug.Log("Finished precalculating biome map");
    }

    public ChunkData GenerateChunkData(ChunkData data, Vector2Int mapSeedOffset)
    {
        //Debug.Log($"Chunk {data.worldPosition}");
        BiomeGenerator biomeGenerator = GetBiomeGeneratorFromPosition(data.worldPosition);
        data.treeData = biomeGenerator.GetTreeData(data, mapSeedOffset);
        for (int x = 0; x < data.chunkSize; x++)
        {
            for (int z = 0; z < data.chunkSize; z++)
            {
                Vector3Int worldPos = new Vector3Int(data.worldPosition.x + x, 0, data.worldPosition.z + z);
                biomeGenerator = GetBiomeGeneratorFromPosition(worldPos);
                int height = GetHeightFromPosition(worldPos);
                data = biomeGenerator.ProcessChunkColumn(data, x, z, mapSeedOffset, height);
            }
        }
        return data;
    }

    private BiomeGeneratorSelection SelectBiomeGenerator(
    Vector3Int worldPosition,
    bool useDomainWarping = true)
    {
        if (useDomainWarping)
        {
            Vector2Int domainOffset =
                biomeDomainWarping.GenerateDomainOffsetInt(
                    worldPosition.x,
                    worldPosition.z);

            worldPosition += new Vector3Int(
                domainOffset.x,
                0,
                domainOffset.y);
        }

        int biomeSpacing = world.biomeChunkSize * world.chunkSize;

        // Current biome grid cell
        int biomeX =
            Mathf.FloorToInt(
                (worldPosition.x - minPositionX) /
                (float)biomeSpacing);

        int biomeZ =
            Mathf.FloorToInt(
                (worldPosition.z - minPositionZ) /
                (float)biomeSpacing);

        // Local position inside biome cell (0-1)
        float localX =
            ((worldPosition.x - minPositionX) % biomeSpacing)
            / (float)biomeSpacing;

        float localZ =
            ((worldPosition.z - minPositionZ) % biomeSpacing)
            / (float)biomeSpacing;

        if (localX < 0) localX += 1f;
        if (localZ < 0) localZ += 1f;

        // Neighbor biome cell
        int nextBiomeX =
            biomeX + 1;

        int nextBiomeZ =
            biomeZ + 1;

        // Clamp world bounds
        biomeX =
            Mathf.Clamp(
                biomeX,
                0,
                biomeGridSize - 1);

        biomeZ =
            Mathf.Clamp(
                biomeZ,
                0,
                biomeGridSize - 1);

        nextBiomeX =
            Mathf.Clamp(
                nextBiomeX,
                0,
                biomeGridSize - 1);

        nextBiomeZ =
            Mathf.Clamp(
                nextBiomeZ,
                0,
                biomeGridSize - 1);

        // 4 biome indices
        int bottomLeft =
            biomeX * biomeGridSize + biomeZ;

        int bottomRight =
            nextBiomeX * biomeGridSize + biomeZ;

        int topLeft =
            biomeX * biomeGridSize + nextBiomeZ;

        int topRight =
            nextBiomeX * biomeGridSize + nextBiomeZ;

        // Biomes
        BiomeGenerator biomeBL =
            SelectBiome(bottomLeft);

        BiomeGenerator biomeBR =
            SelectBiome(bottomRight);

        BiomeGenerator biomeTL =
            SelectBiome(topLeft);

        BiomeGenerator biomeTR =
            SelectBiome(topRight);

        // Heights
        float heightBL =
            biomeBL.GetSurfaceHeightNoise(
                worldPosition.x,
                worldPosition.z,
                biomeBL.biomeMaxHeight);

        float heightBR =
            biomeBR.GetSurfaceHeightNoise(
                worldPosition.x,
                worldPosition.z,
                biomeBR.biomeMaxHeight);

        float heightTL =
            biomeTL.GetSurfaceHeightNoise(
                worldPosition.x,
                worldPosition.z,
                biomeTL.biomeMaxHeight);

        float heightTR =
            biomeTR.GetSurfaceHeightNoise(
                worldPosition.x,
                worldPosition.z,
                biomeTR.biomeMaxHeight);

        // Bilinear interpolation
        float bottomHeight =
            Mathf.Lerp(
                heightBL,
                heightBR,
                localX);

        float topHeight =
            Mathf.Lerp(
                heightTL,
                heightTR,
                localX);

        float blendedHeight =
            Mathf.Lerp(
                bottomHeight,
                topHeight,
                localZ);

        // Weights
        float weightBL =
            (1f - localX) * (1f - localZ);

        float weightBR =
            localX * (1f - localZ);

        float weightTL =
            (1f - localX) * localZ;

        float weightTR =
            localX * localZ;

        // Dominant biome
        float maxWeight = weightBL;

        BiomeGenerator dominantBiome =
            biomeBL;

        if (weightBR > maxWeight)
        {
            maxWeight = weightBR;
            dominantBiome = biomeBR;
        }

        if (weightTL > maxWeight)
        {
            maxWeight = weightTL;
            dominantBiome = biomeTL;
        }

        if (weightTR > maxWeight)
        {
            dominantBiome = biomeTR;
        }

        return new BiomeGeneratorSelection(
            dominantBiome,
            Mathf.RoundToInt(blendedHeight));
    }

    private BiomeGenerator SelectBiome(int index)
    {
        float temperature = biomeTemperature[index];
        float humidity = biomeHumidity[index];
        foreach (var data in biomeGeneratorsData)
        {
            if (temperature >= data.temperatureStartThreshold && temperature < data.temperatureEndThreshold
                && humidity >= data.humidityStartThreshold && humidity < data.humidityEndThreshold)
                return data.biomeGenerator;
        }
        return biomeGeneratorsData[0].biomeGenerator;
    }

    private void GetClosestBiomeIndices(Vector3Int position, out BiomeSelectionHelper closest, out BiomeSelectionHelper secondClosest)
    {
        int biomeSpacing = world.biomeChunkSize * world.chunkSize;
        int biomeGridSize = worldSizeInBlocks / biomeSpacing;
        // Current biome cell
        int biomeX = Mathf.FloorToInt((position.x - minPositionX) / (float)biomeSpacing);

        int biomeZ = Mathf.FloorToInt((position.z - minPositionZ) / (float)biomeSpacing);

        // Local position inside biome cell (0-1)
        float localX = ((position.x - minPositionX) % biomeSpacing) / (float)biomeSpacing;

        float localZ = ((position.z - minPositionZ) % biomeSpacing) / (float)biomeSpacing;

        // Current biome
        int currentIndex = biomeX * biomeGridSize + biomeZ;

        // Decide neighboring biome
        int neighborBiomeX = biomeX;
        int neighborBiomeZ = biomeZ;

        // Horizontal neighbor
        if (localX < 0.5f)
        {
            neighborBiomeX--;
        }
        else
        {
            neighborBiomeX++;
        }

        // Vertical neighbor
        if (localZ < 0.5f)
        {
            neighborBiomeZ--;
        }
        else
        {
            neighborBiomeZ++;
        }

        // Clamp bounds
        neighborBiomeX = Mathf.Clamp(neighborBiomeX, 0, biomeGridSize - 1);

        neighborBiomeZ = Mathf.Clamp(neighborBiomeZ, 0, biomeGridSize - 1);

        int neighborIndex = neighborBiomeX * biomeGridSize + neighborBiomeZ;

        //Debug.Log($"current index: {currentIndex}");
        //Debug.Log($"neighbor index: {neighborIndex}");

        // Current biome center
        Vector3Int currentCenter = biomeCenters[currentIndex];

        // Neighbor biome center
        Vector3Int neighborCenter = biomeCenters[neighborIndex];

        closest = new BiomeSelectionHelper
        {
            Index = currentIndex,
            Distance = (currentCenter - position).sqrMagnitude
        };

        secondClosest = new BiomeSelectionHelper
        {
            Index = neighborIndex,
            Distance = (neighborCenter - position).sqrMagnitude
        };
    }

    private struct BiomeSelectionHelper
    {
        /// index in the biomeNoise list
        public int Index;
        public float Distance;
    }

    public void GenerateBiomePoints(int biomeChunkSize, int chunkSize, Vector2Int mapSeedOffset)
    {
        int biomeSpacing = biomeChunkSize * chunkSize;

        for (int x = minPositionX; x < minPositionX + worldSizeInBlocks; x += biomeSpacing)
        {
            for (int z = minPositionZ; z < minPositionZ + worldSizeInBlocks; z += biomeSpacing)
            {
                // Center of biome region
                Vector3Int biomeCenter = new Vector3Int(x + biomeSpacing / 2, 0, z + biomeSpacing / 2);

                // Apply domain warping
                Vector2Int domainOffset = biomeDomainWarping.GenerateDomainOffsetInt(biomeCenter.x, biomeCenter.z);

                biomeCenter += new Vector3Int(domainOffset.x, 0, domainOffset.y);
                biomeCenters.Add(biomeCenter);
            }
        }
        Debug.Log($"biome centers size: {biomeCenters.Count}");
        biomeTemperature = CalculateBiomeTemperature(biomeCenters, mapSeedOffset);
        biomeHumidity = CalculateBiomeHumidity(biomeCenters, mapSeedOffset);
    }

    private List<float> CalculateBiomeTemperature(List<Vector3Int> biomeCenters, Vector2Int mapSeedOffset)
    {
        biomeTemperatureNoise.worldOffset = mapSeedOffset;
        return biomeCenters.Select(center => MyNoise.OctavePerlin(center.x, center.z, biomeTemperatureNoise)).ToList();
    }

    private List<float> CalculateBiomeHumidity(List<Vector3Int> biomeCenters, Vector2Int mapSeedOffset)
    {
        biomeHumidityNoise.worldOffset = mapSeedOffset;
        return biomeCenters.Select(center => MyNoise.OctavePerlin(center.x, center.z, biomeHumidityNoise)).ToList();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.blue;

        foreach(var biomeCenterPoint in biomeCenters)
        {
            Gizmos.DrawLine(biomeCenterPoint, biomeCenterPoint + Vector3.up * 255);
        }
    }
}

[Serializable]
public class BiomeData
{
    [Range(0f, 1f)]
    public float temperatureStartThreshold, temperatureEndThreshold;

    [Range(0f, 1f)]
    public float humidityStartThreshold, humidityEndThreshold;
    public BiomeGenerator biomeGenerator;
}

public class BiomeGeneratorSelection
{
    public BiomeGenerator biomeGenerator = null;
    public int? terrainSurfaceHeight = null;

    public BiomeGeneratorSelection(BiomeGenerator biomeGenerator, int? terrainSurfaceHeight = null)
    {
        this.biomeGenerator = biomeGenerator;
        this.terrainSurfaceHeight = terrainSurfaceHeight;
    }
}
