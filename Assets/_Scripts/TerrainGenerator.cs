using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TerrainGenerator: MonoBehaviour 
{
    [SerializeField]
    List<Vector3Int> biomeCenters = new List<Vector3Int>();

    private List<float> biomeTemperature = new List<float>();
    private List<float> biomeHumidity = new List<float>();

    [SerializeField]
    private NoiseSettings biomeTemperatureNoise;

    [SerializeField]
    private NoiseSettings biomeHumidityNoise;

    public DomainWarping biomeDomainWarping;

    [SerializeField]
    private List<BiomeData> biomeGeneratorsData = new List<BiomeData>();

    public ChunkData GenerateChunkData(ChunkData data, Vector2Int mapSeedOffset)
    {
        //Debug.Log($"Chunk {data.worldPosition}");
        BiomeGeneratorSelection biomeSelection = SelectBiomeGenerator(data.worldPosition, data, true);
        data.treeData = biomeSelection.biomeGenerator.GetTreeData(data, mapSeedOffset);
        for (int x = 0; x < data.chunkSize; x++)
        {
            for (int z = 0; z < data.chunkSize; z++)
            {
                biomeSelection = SelectBiomeGenerator(new Vector3Int(data.worldPosition.x + x, 0, data.worldPosition.z + z), data);
                data = biomeSelection.biomeGenerator.ProcessChunkColumn(data, x, z, mapSeedOffset, biomeSelection.terrainSurfaceHeight);
            }
        }
        return data;
    }

    private BiomeGeneratorSelection SelectBiomeGenerator(Vector3Int worldPosition, ChunkData data, bool useDomainWarping = true)
    {
        // Apply domain warping if enabled
        if (useDomainWarping)
        {
            Vector2Int domainOffset = biomeDomainWarping.GenerateDomainOffsetInt(worldPosition.x, worldPosition.z);
            worldPosition += new Vector3Int(domainOffset.x, 0, domainOffset.y);
        }

        // Get the nearest biome centers
        List<BiomeSelectionHelper> nearestBiomes = GetClosestBiomeIndex(worldPosition, 4);

        // Calculate inverse-distance weights (closer biomes contribute more)
        float totalWeight = 0f;
        float[] weights = new float[nearestBiomes.Count];
        int[] heights = new int[nearestBiomes.Count];

        for (int i = 0; i < nearestBiomes.Count; i++)
        {
            // Distance from this point to the biome center
            float dist = nearestBiomes[i].Distance;

            // Avoid division by zero if the point is at the center
            float weight = 1f / (dist + 0.0001f);

            // Store weight and height from this biome
            weights[i] = weight;
            totalWeight += weight;

            BiomeGenerator biomeGen = SelectBiome(nearestBiomes[i].Index);
            heights[i] = biomeGen.GetSurfaceHeightNoise(worldPosition.x, worldPosition.z, biomeGen.biomeMaxHeight);
        }

        // Normalize weights
        for (int i = 0; i < nearestBiomes.Count; i++)
            weights[i] /= totalWeight;

        // Blend the heights smoothly
        float blendedHeight = 0f;
        for (int i = 0; i < nearestBiomes.Count; i++)
            blendedHeight += heights[i] * weights[i];

        // Optional: extra smoothing for even softer transitions
        blendedHeight = Mathf.Lerp(blendedHeight, Mathf.Round(blendedHeight), 0.2f);

        // Select the most influential biome (the one with highest weight)
        int dominantIndex = 0;
        float maxWeight = 0f;
        for (int i = 0; i < nearestBiomes.Count; i++)
        {
            if (weights[i] > maxWeight)
            {
                maxWeight = weights[i];
                dominantIndex = nearestBiomes[i].Index;
            }
        }

        BiomeGenerator dominantBiome = SelectBiome(dominantIndex);

        return new BiomeGeneratorSelection(dominantBiome, Mathf.RoundToInt(blendedHeight));

        /////use average height to smooth the transition between 2 biomes 
        //List<BiomeSelectionHelper> biomeSelecionHelpers = GetBiomeGeneratorSelectionHelpers(worldPosition); 
        //BiomeGenerator generator_0 = SelectBiome(biomeSelecionHelpers[0].Index); 
        //BiomeGenerator generator_1 = SelectBiome(biomeSelecionHelpers[1].Index); 
        //float distance = Vector3.Distance(biomeCenters[biomeSelecionHelpers[0].Index], biomeCenters[biomeSelecionHelpers[1].Index]); 
        //float weight_0 = biomeSelecionHelpers[0].Distance / distance; 
        //float weight_1 = 1 - weight_0; 
        //int terrainHeightNoise_0 = generator_0.GetSurfaceHeightNoise(worldPosition.x, worldPosition.z, data.chunkHeight); 
        //int terrainHeightNoise_1 = generator_1.GetSurfaceHeightNoise(worldPosition.x, worldPosition.z, data.chunkHeight); 
        //int average = Mathf.RoundToInt(terrainHeightNoise_0 * weight_0 + terrainHeightNoise_1 * weight_1); 
        //return new BiomeGeneratorSelection(generator_0, Mathf.RoundToInt(average));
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

    private List<BiomeSelectionHelper> GetClosestBiomeIndex(Vector3Int position, int amount)
    {
        position.y = 0;
        return biomeCenters.Select((center, index) => 
        new BiomeSelectionHelper
        {
            Index = index,
            Distance = Vector3.Distance(center, position),
        }).OrderBy(helper => helper.Distance).Take(amount).ToList();
    }

    private struct BiomeSelectionHelper
    {
        /// index in the biomeNoise list
        public int Index;
        public float Distance;
    }

    public void GenerateBiomePoints(Vector3 playerPosition, int biomeChunkSize, int chunkSize, Vector2Int mapSeedOffset)
    {
        biomeCenters = new List<Vector3Int>();
        //biomeCenters = BiomeCenterFinder.CalculateBiomeCenters(playerPosition, chunkRenderDistance, chunkSize);
        biomeCenters = BiomeCenterFinder.CalculateBiomeCenters(playerPosition, biomeChunkSize, chunkSize);
        for (int i = 0; i < biomeCenters.Count; i++)
        {
            Vector2Int domainWarpingOffset = biomeDomainWarping.GenerateDomainOffsetInt(biomeCenters[i].x, biomeCenters[i].z);
            biomeCenters[i] += new Vector3Int(domainWarpingOffset.x, 0, domainWarpingOffset.y);
        }

        biomeTemperature = CalculateBiomeTemperature(biomeCenters, mapSeedOffset);   
        biomeHumidity = CalculateBiomeHumidity(biomeCenters, mapSeedOffset);
        //for (int i = 0; i < biomeHumidity.Count; i++)
        //{
        //    Debug.Log($"Center: {biomeCenters[i]} temperature: {biomeTemperature[i]} humidity: {biomeHumidity[i]}");
        //}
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
public struct BiomeData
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
