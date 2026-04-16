using UnityEngine;

public class ConsumableData : ItemData
{
    public float cooldown;
    public int value;
    public ConsumableType type;
}

public enum ConsumableType
{
    Health,
    Mana
}
