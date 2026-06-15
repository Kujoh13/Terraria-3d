using System.Collections.Generic;
using UnityEngine;

public class WorldRenderer : MonoBehaviour
{
    public GameObject chunkPrefab;
    public Queue<ChunkRenderer> chunkPool = new Queue<ChunkRenderer>();

    public void Clear(WorldData worldData)
    {
        foreach (var item in worldData.chunkDictionary.Values)
        {
            Destroy(item.gameObject);
        }

        chunkPool.Clear();
    }

    public ChunkRenderer RenderEmptyChunk(Vector3Int position, ChunkData chunkData)
    {
        ChunkRenderer chunkRenderer = null;

        if (chunkPool.Count > 0)
        {
            chunkRenderer = chunkPool.Dequeue();

            chunkRenderer.gameObject.SetActive(true);
            chunkRenderer.transform.position = position;
            chunkRenderer.transform.rotation = Quaternion.identity;
            chunkRenderer.transform.SetParent(transform);

            chunkRenderer.ClearForReuse();
            chunkRenderer.ModifiedByPlayer = false;
        }
        else
        {
            GameObject chunkObject = Instantiate(
                chunkPrefab,
                position,
                Quaternion.identity,
                transform
            );

            chunkRenderer = chunkObject.GetComponent<ChunkRenderer>();
        }

        chunkRenderer.InitializeChunk(chunkData);

        return chunkRenderer;
    }

    public void RemoveChunk(ChunkRenderer chunk)
    {
        chunk.ClearForReuse();
        chunk.gameObject.SetActive(false);
        chunkPool.Enqueue(chunk);
    }
}