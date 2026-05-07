using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public static class BiomeCenterFinder
{
    /// article 1: https://link.springer.com/article/10.1007/s00371-020-01920-7
    /// article 2: https://en.wikipedia.org/wiki/Biome
    public static List<Vector2Int> directions = new List<Vector2Int>
    {
        new Vector2Int(0, 1),
        new Vector2Int(1, 1),
        new Vector2Int(-1, 1),
        new Vector2Int(0, -1),
        new Vector2Int(-1, -1),
        new Vector2Int(1, -1),
        new Vector2Int(-1, 0),
        new Vector2Int(1, 0),
    };

    public static List<Vector3Int> CalculateBiomeCenters(Vector3 playerPosition, int chunkRenderDistance, int chunkSize)
    {
        int biomeLength = chunkRenderDistance * chunkSize;

        Vector3Int origin = new Vector3Int(
            Mathf.RoundToInt(playerPosition.x / biomeLength) * biomeLength,
            0,
            Mathf.RoundToInt(playerPosition.z / biomeLength) * biomeLength);

        HashSet<Vector3Int> biomeCentersTemp = new HashSet<Vector3Int>();

        biomeCentersTemp.Add(origin);

        foreach (Vector2Int offsetXZ in directions)
        {
            Vector3Int newBiomePoint_1 = new Vector3Int(origin.x + offsetXZ.x * biomeLength, 0, origin.z + offsetXZ.y * biomeLength);
            Vector3Int newBiomePoint_2 = new Vector3Int(origin.x + offsetXZ.x * biomeLength, 0, origin.z + offsetXZ.y * 2 * biomeLength);
            Vector3Int newBiomePoint_3 = new Vector3Int(origin.x + offsetXZ.x * 2 * biomeLength, 0, origin.z + offsetXZ.y * biomeLength);
            Vector3Int newBiomePoint_4 = new Vector3Int(origin.x + offsetXZ.x * 2 * biomeLength, 0, origin.z + offsetXZ.y * 2 * biomeLength);
            biomeCentersTemp.Add(newBiomePoint_1);
            biomeCentersTemp.Add(newBiomePoint_2);
            biomeCentersTemp.Add(newBiomePoint_3);
            biomeCentersTemp.Add(newBiomePoint_4);
        }

        return new List<Vector3Int>(biomeCentersTemp);
    }
}
