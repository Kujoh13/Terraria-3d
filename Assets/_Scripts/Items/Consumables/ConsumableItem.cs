using UnityEngine;

public class ConsumableItem : Item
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
