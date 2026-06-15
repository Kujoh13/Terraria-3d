using System;
using System.Collections.Generic;
using UnityEngine;

public class BiomeGenerator: MonoBehaviour
{
    public BiomeType biomeType;

    public int biomeMaxHeight;

    public NoiseSettings biomeNoiseSettings;

    public DomainWarping domainWarping;

    public bool useDomainWarping = true;

    public BlockLayerHandler startLayerHandler;

    public TreeGenerator treeGenerator;

    public List<BlockLayerHandler> additionalLayerHandlers;

    public ChunkData ProcessChunkColumn(ChunkData data, int x, int z, Vector2Int mapSeedOffset, int? terrainSurfaceHeightNoise)
    {
        biomeNoiseSettings.worldOffset = mapSeedOffset;
        int groundPosition;
        if (terrainSurfaceHeightNoise.HasValue == false)
        {
            groundPosition = GetSurfaceHeightNoise(data.worldPosition.x + x, data.worldPosition.z + z, biomeMaxHeight);
        }
        else
        {
            groundPosition = terrainSurfaceHeightNoise.Value;
        }

        for (int y = data.worldPosition.y; y < data.worldPosition.y + data.chunkHeight; y++)
        {
            startLayerHandler.Handle(data, x, y, z, groundPosition, mapSeedOffset);
        }

        foreach (var layer in additionalLayerHandlers)
        {
            layer.Handle(data, x, data.worldPosition.y, z, groundPosition, mapSeedOffset);
        }

        return data;
    }

    public TreeData GetTreeData(ChunkData data, Vector2Int mapSeedOffset)
    {
        if (treeGenerator == null)
        {
            return new TreeData();
        }
        return treeGenerator.GenerateTreeData(data, mapSeedOffset);
    }

    public int GetSurfaceHeightNoise(int x, int z, int chunkHeight)
    {
        float terrainHeight;
        if (useDomainWarping == false)
            terrainHeight = MyNoise.OctavePerlin(x, z, biomeNoiseSettings);
        else
            terrainHeight = domainWarping.GenerateDomainNoise(x, z, biomeNoiseSettings);

        terrainHeight = MyNoise.Redistribution(terrainHeight, biomeNoiseSettings);
        int surfaceHeight = MyNoise.RemapValue01ToInt(terrainHeight, 0, chunkHeight);
        return surfaceHeight;
    }
}
