using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MobSpawnManager : MonoBehaviour
{
    [Header("Reference")]
    public World world;
    public Transform player;
    public MobSpawnData spawnData;

    [Header("Spawn Settings")]
    public float spawnInterval = 2f;
    public int spawnAttemptsPerInterval = 8;
    public int maxMobs = 16;
    public int spawnChunkRadius = 8;
    public float despawnDistance = 128f;

    private readonly List<GameObject> activeMobs = new();

    private void Start()
    {
        StartCoroutine(SpawnLoop());
    }

    private void Update()
    {
        for (int i = activeMobs.Count - 1; i >= 0; i--)
        {
            GameObject mob = activeMobs[i];

            if (mob == null)
            {
                activeMobs.RemoveAt(i);
                continue;
            }

            float distance = Vector3.Distance(player.position, mob.transform.position);

            if (distance > despawnDistance)
            {
                Destroy(mob);
                activeMobs.RemoveAt(i);
            }
        }
    }

    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);

            CleanupNullMobs();

            if (activeMobs.Count >= maxMobs)
                continue;

            for (int i = 0; i < spawnAttemptsPerInterval; i++)
            {
                TrySpawnMob();
            }
        }
    }

    private void TrySpawnMob()
    {
        if (player == null)
            return;

        Vector3Int playerChunkPos = WorldDataHelper.ChunkPositionFromBlockCoords(world, Vector3Int.FloorToInt(player.position));

        ChunkData chunkData = GetRandomLoadedChunkAroundPlayer(playerChunkPos);

        if (chunkData == null)
            return;

        // Pick x/z first. The biome only depends on x/z in your world.
        int worldX = chunkData.worldPosition.x + Random.Range(0, chunkData.chunkSize);
        int worldZ = chunkData.worldPosition.z + Random.Range(0, chunkData.chunkSize);

        BiomeType biomeType = WorldDataHelper.GetBiomeGenerator(world, new Vector3Int(worldX, 0, worldZ)).biomeType;

        List<MobSpawnEntry> possibleMobs = spawnData.GetMobsForBiome(biomeType);

        if (possibleMobs == null || possibleMobs.Count == 0)
            return;

        MobSpawnEntry entry = PickWeightedMob(possibleMobs);

        if (entry == null)
            return;

        Vector3Int spawnPos;

        if (!TryGetSpawnPositionByEnemyType(chunkData, worldX, worldZ, entry, out spawnPos))
            return;

        GameObject mob = Instantiate(entry.prefab, spawnPos + new Vector3(0.5f, 0f, 0.5f), Quaternion.identity, transform);
        activeMobs.Add(mob);
    }

    private bool TryGetSpawnPositionByEnemyType(ChunkData chunkData, int worldX, int worldZ, MobSpawnEntry entry, out Vector3Int spawnPos)
    {
        switch (entry.enemySpawnType)
        {
            case EnemySpawnType.Ground:
                return TryGetGroundSpawnPosition(chunkData, worldX, worldZ, entry, out spawnPos);

            case EnemySpawnType.Flying:
                return TryGetFlyingSpawnPosition(chunkData, worldX, worldZ, entry, out spawnPos);

            case EnemySpawnType.Worm:
                return TryGetWormSpawnPosition(chunkData, worldX, worldZ, entry, out spawnPos);
        }

        spawnPos = default;
        return false;
    }

    private bool TryGetGroundSpawnPosition(ChunkData chunkData, int worldX, int worldZ, MobSpawnEntry entry, out Vector3Int spawnPos)
    {
        // This is a block-system raycast downward.
        // It does not use Physics.Raycast, so it still works with unloaded/loaded chunk data correctly.
        int minY = GetChunkMinY(chunkData);
        int maxYExclusive = GetChunkMaxYExclusive(chunkData);

        spawnPos = default;

        // Need ground block + 2 air blocks above it.
        if (maxYExclusive - minY < 3)
            return false;

        int startGroundY = Random.Range(minY, maxYExclusive - 2);

        for (int y = startGroundY; y >= minY; y--)
        {
            Vector3Int groundPos = new Vector3Int(worldX, y, worldZ);
            Vector3Int feetPos = groundPos + Vector3Int.up;
            Vector3Int headPos = groundPos + Vector3Int.up * 2;

            if (!PassesCommonSpawnRules(feetPos, entry))
                continue;

            if (!IsSolidBlock(groundPos))
                continue;

            if (!IsAirBlock(feetPos))
                continue;

            if (!IsAirBlock(headPos))
                continue;

            spawnPos = feetPos;
            return true;
        }

        return false;
    }

    private bool TryGetFlyingSpawnPosition(ChunkData chunkData, int worldX, int worldZ, MobSpawnEntry entry, out Vector3Int spawnPos)
    {
        int minY = GetChunkMinY(chunkData);
        int maxYExclusive = GetChunkMaxYExclusive(chunkData);

        spawnPos = new Vector3Int(worldX, Random.Range(minY, maxYExclusive), worldZ);

        if (!PassesCommonSpawnRules(spawnPos, entry))
            return false;

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    Vector3Int checkPos = spawnPos + new Vector3Int(x, y, z);

                    if (!IsAirBlock(checkPos))
                        return false;
                }
            }
        }

        return true;
    }

    private bool TryGetWormSpawnPosition(ChunkData chunkData, int worldX, int worldZ, MobSpawnEntry entry, out Vector3Int spawnPos)
    {
        int minY = GetChunkMinY(chunkData);
        int maxYExclusive = GetChunkMaxYExclusive(chunkData);

        spawnPos = new Vector3Int(worldX, Random.Range(minY, maxYExclusive), worldZ);

        if (!PassesCommonSpawnRules(spawnPos, entry))
            return false;

        // if (IsAirBlock(spawnPos)) return false;

        return true;
    }

    private bool PassesCommonSpawnRules(Vector3Int pos, MobSpawnEntry entry)
    {
        float distance = Vector3.Distance(player.position, pos);

        if (distance < entry.minDistanceFromPlayer)
            return false;

        if (distance > entry.maxDistanceFromPlayer)
            return false;

        if (entry.spawnArea == SpawnArea.Surface)
        {
            if (pos.y < world.SurfaceMinHeight())
                return false;
        }
        else if (entry.spawnArea == SpawnArea.Underground)
        {
            if (pos.y < world.UndergroundMinHeight() || pos.y >= world.SurfaceMinHeight())
                return false;
        }
        else if (entry.spawnArea == SpawnArea.Underworld)
        {
            if (pos.y >= world.UndergroundMinHeight())
                return false;
        }

        return true;
    }

    private bool IsAirBlock(Vector3Int pos)
    {
        BlockType block = WorldDataHelper.GetBlock(world, pos);
        return block == BlockType.Air;
    }

    private bool IsSolidBlock(Vector3Int pos)
    {
        BlockType block = WorldDataHelper.GetBlock(world, pos);

        if (block == BlockType.Air || block == BlockType.Nothing)
            return false;

        var blockData = BlockDataManager.GetBlockData(block);

        return blockData != null && blockData.isSolid;
    }

    private int GetChunkMinY(ChunkData chunkData)
    {
        return chunkData.worldPosition.y;
    }

    private int GetChunkMaxYExclusive(ChunkData chunkData)
    {
        return chunkData.worldPosition.y + world.chunkHeight;
    }

    private ChunkData GetRandomLoadedChunkAroundPlayer(Vector3Int playerChunkPos)
    {
        List<ChunkData> candidates = new();

        for (int x = -spawnChunkRadius; x <= spawnChunkRadius; x++)
        {
            for (int z = -spawnChunkRadius; z <= spawnChunkRadius; z++)
            {
                Vector3Int chunkPos = new Vector3Int(
                    playerChunkPos.x + x * world.chunkSize,
                    playerChunkPos.y,
                    playerChunkPos.z + z * world.chunkSize
                );

                if (world.worldData.chunkDataDictionary.TryGetValue(chunkPos, out ChunkData data))
                {
                    if (data != null && data.state >= ChunkState.DecoratedReady)
                    {
                        candidates.Add(data);
                    }
                }
            }
        }

        if (candidates.Count == 0)
            return null;

        return candidates[Random.Range(0, candidates.Count)];
    }

    private MobSpawnEntry PickWeightedMob(List<MobSpawnEntry> entries)
    {
        int totalWeight = entries.Sum(e => e.weight);

        if (totalWeight <= 0)
            return null;

        int random = Random.Range(0, totalWeight);
        int current = 0;

        foreach (MobSpawnEntry entry in entries)
        {
            current += entry.weight;

            if (random < current)
                return entry;
        }

        return entries[0];
    }

    private void CleanupNullMobs()
    {
        activeMobs.RemoveAll(mob => mob == null);
    }

    public void UpdatePlayer(Transform player)
    {
        this.player = player;
    }
}
