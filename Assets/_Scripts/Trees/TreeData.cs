using System.Collections.Generic;
using UnityEngine;

public class TreeData
{
    public List<Vector2Int> treePositions = new List<Vector2Int>();
    public List<Vector3Int> treeLeavesSolid = new List<Vector3Int>();
    public List<BlockType> treeLeavesType = new List<BlockType>();
}