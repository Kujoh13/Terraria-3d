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
    public int spawnChunkRadius = 5;
    public float despawnDistance = 128f;

    private List<GameObject> activeMobs = new();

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
        if (player == null) return;

        Vector3Int playerChunkPos = WorldDataHelper.ChunkPositionFromBlockCoords(world, Vector3Int.FloorToInt(player.position));

        ChunkData chunkData = GetRandomLoadedChunkAroundPlayer(playerChunkPos);

        if (chunkData == null)
            return;

        Vector3Int spawnPos;

        if (!TryGetRandomSpawnPositionInChunk(chunkData, out spawnPos))
            return;

        BiomeType biomeType = WorldDataHelper.GetBiomeGenerator(world, spawnPos).biomeType;

        List<MobSpawnEntry> possibleMobs = spawnData.GetMobsForBiome(biomeType);

        if (possibleMobs == null || possibleMobs.Count == 0)
            return;

        MobSpawnEntry entry = PickWeightedMob(possibleMobs);

        if (entry == null)
            return;

        if (!IsValidSpawnPosition(spawnPos, entry))
            return;

        GameObject mob = Instantiate(entry.prefab, spawnPos + new Vector3(0.5f, 0f, 0.5f), Quaternion.identity, transform);
        activeMobs.Add(mob);
    }

    private ChunkData GetRandomLoadedChunkAroundPlayer(Vector3Int playerChunkPos)
    {
        List<ChunkData> candidates = new();

        for (int x = -spawnChunkRadius; x <= spawnChunkRadius; x++)
        {
            for (int z = -spawnChunkRadius; z <= spawnChunkRadius; z++)
            {
                Vector3Int chunkPos = new Vector3Int(playerChunkPos.x + x * world.chunkSize,
                    playerChunkPos.y, playerChunkPos.z + z * world.chunkSize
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

    private bool TryGetRandomSpawnPositionInChunk(ChunkData chunkData, out Vector3Int spawnPos)
    {
        int x = Random.Range(0, chunkData.chunkSize);
        int z = Random.Range(0, chunkData.chunkSize);

        int worldX = chunkData.worldPosition.x + x;
        int worldZ = chunkData.worldPosition.z + z;

        // Surface spawn example.
        int surfaceY = WorldDataHelper.GetSurfaceHeight(world, new Vector3Int(worldX, 0, worldZ));

        spawnPos = new Vector3Int(worldX, surfaceY + 1, worldZ);
        return true;
    }

    private bool IsValidSpawnPosition(Vector3Int pos, MobSpawnEntry entry)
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

        BlockType blockBelow = WorldDataHelper.GetBlock(world, pos + Vector3Int.down);
        BlockType feetBlock = WorldDataHelper.GetBlock(world, pos);
        BlockType headBlock = WorldDataHelper.GetBlock(world, pos + Vector3Int.up);

        if (BlockDataManager.GetBlockData(blockBelow) == null)
            return false;

        if (!BlockDataManager.GetBlockData(blockBelow).isSolid)
            return false;

        if (feetBlock != BlockType.Air)
            return false;

        if (headBlock != BlockType.Air)
            return false;

        return true;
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
