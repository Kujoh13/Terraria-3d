using UnityEngine;

[CreateAssetMenu(menuName = "Items/Tool")]
public class ToolItem : Item
{
    public int damage;
    public float attackSpeed;
    public int critChance;
    public float range;
    public int power;
    public ToolBehaviour toolBehaviour;
    public GameObject toolPrefab;
    public ToolType toolType;
}

public enum ToolType
{
    PickAxe,
    Axe,
}
