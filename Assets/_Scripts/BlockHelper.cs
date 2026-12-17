using UnityEngine;
using UnityEngine.LightTransport;

public static class BlockHelper
{
    private static Direction[] directions =
    {
        Direction.back,
        Direction.down,
        Direction.forward,
        Direction.left,
        Direction.right,
        Direction.up
    };

    public static MeshData GetMeshData (ChunkData chunk, int x, int y, int z, MeshData meshData, BlockType blockType)
    {
        if (blockType == BlockType.Air || blockType == BlockType.Nothing || blockType == BlockType.Torch)
            return meshData;

        var blockData = BlockDataManager.blockTextureDataDictionary[(int)blockType];

        if (blockData.renderAsCube == false)
            return meshData;

        foreach (Direction direction in directions)
        {
            var neighbourBlockCoordinates = new Vector3Int(x, y, z) + direction.GetVector();
            var neighbourBlockType = Chunk.GetBlockFromChunkCoordinates(chunk, neighbourBlockCoordinates);

            if (ShouldRenderFace(neighbourBlockType))
            {
                if (blockType == BlockType.Water)
                {
                    if (neighbourBlockType == BlockType.Air)
                        meshData.waterMesh = GetFaceDataIn(direction, chunk, x, y, z, meshData.waterMesh, blockType, neighbourBlockCoordinates);
                }
                else
                {
                    meshData = GetFaceDataIn(direction, chunk, x, y, z, meshData, blockType, neighbourBlockCoordinates);
                }
            }
        }

        return meshData;
    }

    private static bool ShouldRenderFace(BlockType neighbor)
    {
        // Missing chunk
        if (neighbor == BlockType.Nothing)
            return false;

        // Transparent block
        return !BlockDataManager.blockTextureDataDictionary[(int)neighbor].isSolid;
    }

    public static MeshData GetFaceDataIn(Direction direction, ChunkData chunk, int x, int y, int z, MeshData meshData, BlockType blockType, Vector3Int neighbourPosition)
    {
        GetFaceVertices(direction, x, y, z, meshData, blockType);

        meshData.AddQuadTriangles(BlockDataManager.blockTextureDataDictionary[(int)blockType].generatesCollider);

        meshData.uvs.AddRange(FaceUVs(direction, blockType));

        World world = chunk.worldReference;

        Vector3Int currentWorldPos = chunk.worldPosition + new Vector3Int(x, y, z);

        Vector3Int worldLightPosition = chunk.worldPosition + neighbourPosition;

        // Read both lighting channels separately.
        byte skyLight = WorldDataHelper.GetSkyLight(
            world, worldLightPosition
        );

        byte blockLight = WorldDataHelper.GetBlockLight(
            world, worldLightPosition
        );

        // Transparent blocks should not become black just because the neighbor air has 0.
        if (blockType == BlockType.Water || blockType == BlockType.Forest_Tree_Leaf || blockType == BlockType.Jungle_Tree_Leaf)
        {
            byte currentSkyLight = WorldDataHelper.GetSkyLight(world, currentWorldPos);

            byte currentBlockLight = WorldDataHelper.GetBlockLight(world, currentWorldPos);

            skyLight = (byte)Mathf.Max(skyLight, currentSkyLight);

            blockLight = (byte)Mathf.Max(blockLight, currentBlockLight);
        }

        float faceShade = GetFaceLight(direction);

        // R = Skylight
        // G = Block light
        // B = Directional face shading
        // A = Alpha
        meshData.AddQuadColors(new Color(skyLight / 15f, blockLight / 15f, faceShade, 1f));

        return meshData;
    }

    public static void GetFaceVertices(Direction direction, int x, int y, int z, MeshData meshData, BlockType blockType)
    {
        var generatesCollider = BlockDataManager.blockTextureDataDictionary[(int)blockType].generatesCollider;
        //order of vertices matters for the normals and how we render the mesh
        switch (direction)
        {
            case Direction.back:
                meshData.AddVertex(new Vector3(x - 0.5f, y - 0.5f, z - 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x - 0.5f, y + 0.5f, z - 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x + 0.5f, y + 0.5f, z - 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x + 0.5f, y - 0.5f, z - 0.5f), generatesCollider);
                break;
            case Direction.forward:
                meshData.AddVertex(new Vector3(x + 0.5f, y - 0.5f, z + 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x + 0.5f, y + 0.5f, z + 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x - 0.5f, y + 0.5f, z + 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x - 0.5f, y - 0.5f, z + 0.5f), generatesCollider);
                break;
            case Direction.left:
                meshData.AddVertex(new Vector3(x - 0.5f, y - 0.5f, z + 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x - 0.5f, y + 0.5f, z + 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x - 0.5f, y + 0.5f, z - 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x - 0.5f, y - 0.5f, z - 0.5f), generatesCollider);
                break;

            case Direction.right:
                meshData.AddVertex(new Vector3(x + 0.5f, y - 0.5f, z - 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x + 0.5f, y + 0.5f, z - 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x + 0.5f, y + 0.5f, z + 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x + 0.5f, y - 0.5f, z + 0.5f), generatesCollider);
                break;
            case Direction.down:
                meshData.AddVertex(new Vector3(x - 0.5f, y - 0.5f, z - 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x + 0.5f, y - 0.5f, z - 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x + 0.5f, y - 0.5f, z + 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x - 0.5f, y - 0.5f, z + 0.5f), generatesCollider);
                break;
            case Direction.up:
                meshData.AddVertex(new Vector3(x - 0.5f, y + 0.5f, z + 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x + 0.5f, y + 0.5f, z + 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x + 0.5f, y + 0.5f, z - 0.5f), generatesCollider);
                meshData.AddVertex(new Vector3(x - 0.5f, y + 0.5f, z - 0.5f), generatesCollider);
                break;
            default:
                break;
        }
    }

    public static Vector2[] FaceUVs(Direction direction, BlockType blockType)
    {
        Vector2[] UVs = new Vector2[4];
        var tilePos = TexturePosition(direction, blockType);

        UVs[0] = new Vector2(BlockDataManager.tileSizeX * tilePos.x + BlockDataManager.tileSizeX - BlockDataManager.textureOffset,
            BlockDataManager.tileSizeY * tilePos.y + BlockDataManager.textureOffset);

        UVs[1] = new Vector2(BlockDataManager.tileSizeX * tilePos.x + BlockDataManager.tileSizeX - BlockDataManager.textureOffset,
            BlockDataManager.tileSizeY * tilePos.y + BlockDataManager.tileSizeY - BlockDataManager.textureOffset);

        UVs[2] = new Vector2(BlockDataManager.tileSizeX * tilePos.x + BlockDataManager.textureOffset,
            BlockDataManager.tileSizeY * tilePos.y + BlockDataManager.tileSizeY - BlockDataManager.textureOffset);

        UVs[3] = new Vector2(BlockDataManager.tileSizeX * tilePos.x + BlockDataManager.textureOffset,
            BlockDataManager.tileSizeY * tilePos.y + BlockDataManager.textureOffset);

        return UVs;
    }

    private static float GetFaceLight(Direction direction)
    {
        switch (direction)
        {
            case Direction.up:
                return 1f;

            case Direction.down:
                return 0.55f;

            case Direction.left:
            case Direction.right:
                return 0.8f;

            case Direction.forward:
            case Direction.back:
                return 0.7f;

            default:
                return 1f;
        }
    }

    public static Vector2Int TexturePosition(Direction direction, BlockType blockType)
    {
        return direction switch
        {
            Direction.up => BlockDataManager.blockTextureDataDictionary[(int)blockType].up,
            Direction.down => BlockDataManager.blockTextureDataDictionary[(int)blockType].down,
            _ => BlockDataManager.blockTextureDataDictionary[(int)blockType].side
        };
    }
}