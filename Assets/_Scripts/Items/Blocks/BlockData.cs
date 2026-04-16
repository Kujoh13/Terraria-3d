using UnityEngine;

[CreateAssetMenu(menuName = "Items/Block")]
public class BlockData : ItemData
{
    public BlockToolType toolType;
    public int powerNeeded;
}

public enum BlockToolType
{
    Pickaxe,
    Axe
}
