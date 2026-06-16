using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "MobSpawnData", menuName = "Scriptable Objects/MobSpawnData")]
public class MobSpawnData : ScriptableObject
{
    public List<BiomeMobSpawnTable> biomeSpawnTables;

    public List<MobSpawnEntry> GetMobsForBiome(BiomeType biomeType)
    {
        foreach (var table in biomeSpawnTables)
        {
            if (table.biomeType == biomeType)
                return table.mobs;
        }

        return null;
    }
}

public enum SpawnArea
{
    Surface,
    Underground,
    Underworld
}

public enum EnemySpawnType
{
    Ground,
    Flying,
    Worm
}

[System.Serializable]
public class MobSpawnEntry
{
    public GameObject prefab;

    public int weight = 1;

    public SpawnArea spawnArea = SpawnArea.Surface;

    public EnemySpawnType enemySpawnType = EnemySpawnType.Ground;

    public float minDistanceFromPlayer = 24f;
    public float maxDistanceFromPlayer = 96f;
}

[System.Serializable]
public class BiomeMobSpawnTable
{
    public BiomeType biomeType;
    public List<MobSpawnEntry> mobs;
}
