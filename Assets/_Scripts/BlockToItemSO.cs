using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Block Data", menuName = "Data/Block To Item")]
public class BlockToItemSO : ScriptableObject
{
    public List<BlockToItem> blockToItemList;
}

[Serializable]
public struct BlockToItem
{
    public BlockType blockType;
    public Item item;
}
