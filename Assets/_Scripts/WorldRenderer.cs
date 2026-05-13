using System;
using System.Collections;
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

    public ChunkRenderer RenderChunk(Vector3Int position, MeshData meshData, ChunkData chunkData)
    {
        ChunkRenderer newChunk = null;
        if (chunkPool.Count > 0)
        {
            newChunk = chunkPool.Dequeue();
            if (newChunk.transform.childCount > 0)
            {
                for (int i = newChunk.transform.childCount - 1; i >= 0; i--)
                {
                    Destroy(newChunk.transform.GetChild(i).gameObject);
                }
            }
            newChunk.transform.position = position;
            newChunk.gameObject.SetActive(true);
            newChunk.ModifiedByPlayer = false;
        }
        else
        {
            GameObject chunkObject = Instantiate(chunkPrefab, position, Quaternion.identity, transform);
            newChunk = chunkObject.GetComponent<ChunkRenderer>();
        }
        //newChunk.gameObject.name = "Chunk " + position.ToString();

        newChunk.InitializeChunk(chunkData);
        newChunk.ApplyMeshData(meshData);
        return newChunk;
    }

    public void RemoveChunk(ChunkRenderer chunk)
    {
        chunk.gameObject.SetActive(false);
        chunkPool.Enqueue(chunk);
    }
}
