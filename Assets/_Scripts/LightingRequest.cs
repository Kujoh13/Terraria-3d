using UnityEngine;

public struct LightingRequest
{
    public ChunkData data;

    public bool remeshSectionsOnly;
    public Vector3Int centerBlockPos;
    public int meshRadius;
    public bool priority;

    public LightingRequest(ChunkData data)
    {
        this.data = data;

        remeshSectionsOnly = false;
        centerBlockPos = Vector3Int.zero;
        meshRadius = 0;
        priority = false;
    }

    public LightingRequest(ChunkData data, Vector3Int centerBlockPos, int meshRadius, bool priority)
    {
        this.data = data;

        remeshSectionsOnly = true;
        this.centerBlockPos = centerBlockPos;
        this.meshRadius = meshRadius;
        this.priority = priority;
    }
}

public struct LightingResult
{
    public ChunkData data;

    public bool remeshSectionsOnly;
    public Vector3Int centerBlockPos;
    public int meshRadius;
    public bool priority;

    public LightingResult(LightingRequest request)
    {
        data = request.data;

        remeshSectionsOnly = request.remeshSectionsOnly;
        centerBlockPos = request.centerBlockPos;
        meshRadius = request.meshRadius;
        priority = request.priority;
    }
}