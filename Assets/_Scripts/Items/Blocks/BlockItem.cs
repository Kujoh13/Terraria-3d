using UnityEngine;

[CreateAssetMenu(menuName = "Items/Block")]
public class BlockItem : Item
{
    public BlockToolType toolType;
    public int powerNeeded;
}

public enum BlockToolType
{
    Pickaxe,
    Axe
}
