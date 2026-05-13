using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Block Data", menuName = "Data/Block To Item")]
public class ItemToBlockSO : ScriptableObject
{
    public List<ItemToBlock> itemToBlockList;
}

[Serializable]
public class ItemToBlock
{
    public Item item;
    public BlockType blockType;
}
