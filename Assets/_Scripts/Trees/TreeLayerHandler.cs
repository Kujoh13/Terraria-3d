using System.Collections.Generic;
using UnityEngine;

public class TreeLayerHandler : BlockLayerHandler
{
    public float terrainHeightLimit = 25;

    public static List<Vector3Int> treeLeafesStaticLayout = new List<Vector3Int>
    {
        new Vector3Int(-2, 0, -2),
        new Vector3Int(-2, 0, -1),
        new Vector3Int(-2, 0, 0),
        new Vector3Int(-2, 0, 1),
        new Vector3Int(-2, 0, 2),
        new Vector3Int(-1, 0, -2),
        new Vector3Int(-1, 0, -1),
        new Vector3Int(-1, 0, 0),
        new Vector3Int(-1, 0, 1),
        new Vector3Int(-1, 0, 2),
        new Vector3Int(0, 0, -2),
        new Vector3Int(0, 0, -1),
        new Vector3Int(0, 0, 0),
        new Vector3Int(0, 0, 1),
        new Vector3Int(0, 0, 2),
        new Vector3Int(1, 0, -2),
        new Vector3Int(1, 0, -1),
        new Vector3Int(1, 0, 0),
        new Vector3Int(1, 0, 1),
        new Vector3Int(1, 0, 2),
        new Vector3Int(2, 0, -2),
        new Vector3Int(2, 0, -1),
        new Vector3Int(2, 0, 0),
        new Vector3Int(2, 0, 1),
        new Vector3Int(2, 0, 2),
        new Vector3Int(-1, 1, -1),
        new Vector3Int(-1, 1, 0),
        new Vector3Int(-1, 1, 1),
        new Vector3Int(0, 1, -1),
        new Vector3Int(0, 1, 0),
        new Vector3Int(0, 1, 1),
        new Vector3Int(1, 1, -1),
        new Vector3Int(1, 1, 0),
        new Vector3Int(1, 1, 1),
        new Vector3Int(0, 2, 0)
    };

    protected override bool TryHandling(ChunkData chunkData, int x, int y, int z, int surfaceHeightNoise, Vector2Int mapSeedOffset)
    {
        if (chunkData.worldPosition.y < 0)
            return false;
        Vector2Int pos = new Vector2Int(chunkData.worldPosition.x + x, chunkData.worldPosition.z + z);
        if (surfaceHeightNoise < terrainHeightLimit && chunkData.treeData.treePositions.Contains(pos))
        {
            Vector3Int chunkCoordinates = new Vector3Int(x, surfaceHeightNoise, z);
            BlockType type = Chunk.GetBlockFromChunkCoordinates(chunkData, chunkCoordinates);
            BlockType type2 = Chunk.GetBlockFromChunkCoordinates(chunkData, chunkCoordinates + Vector3Int.up);

            if (type2 == BlockType.Water) 
                return false;

            if (type == BlockType.Grass_Dirt)
            {
                ///add forest trees
                Chunk.SetBlock(chunkData, chunkCoordinates, BlockType.Dirt);
                for (int i = 1; i < 5; i++)
                {
                    chunkCoordinates.y = surfaceHeightNoise + i;
                    Chunk.SetBlock(chunkData, chunkCoordinates, BlockType.Forest_Tree_Trunk);
                }

                foreach (Vector3Int leafPosition in treeLeafesStaticLayout)
                {
                    chunkData.treeData.treeLeavesSolid.Add(new Vector3Int(x + leafPosition.x, surfaceHeightNoise + 5 + leafPosition.y, z +  leafPosition.z));
                    chunkData.treeData.treeLeavesType.Add(BlockType.Forest_Tree_Leaf);
                }
            }
            else if (type == BlockType.Sand)
            {
                ///add cactus
                for (int i = 1; i < 3; i++)
                {
                    chunkCoordinates.y = surfaceHeightNoise + i;
                    Chunk.SetBlock(chunkData, chunkCoordinates, BlockType.Cactus);
                }
                chunkCoordinates.y = surfaceHeightNoise + 3;
                Chunk.SetBlock(chunkData, chunkCoordinates, BlockType.Cactus_Top);
            }
            else if (type == BlockType.Grass_Mud)
            {
                ///add jungle trees
                Chunk.SetBlock(chunkData, chunkCoordinates, BlockType.Mud);
                for (int i = 1; i < 5; i++)
                {
                    chunkCoordinates.y = surfaceHeightNoise + i;
                    Chunk.SetBlock(chunkData, chunkCoordinates, BlockType.Jungle_Tree_Trunk);
                }

                foreach (Vector3Int leafPosition in treeLeafesStaticLayout)
                {
                    chunkData.treeData.treeLeavesSolid.Add(new Vector3Int(x + leafPosition.x, surfaceHeightNoise + 5 + leafPosition.y, z + leafPosition.z));
                    chunkData.treeData.treeLeavesType.Add(BlockType.Jungle_Tree_Leaf);
                }
            }
        }
        return false;
    }
}
