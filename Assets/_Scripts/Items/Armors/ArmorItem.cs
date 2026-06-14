using UnityEngine;

[CreateAssetMenu(menuName = "Items/Armor")]
public class ArmorItem : Item
{
    public int armorSetId;
    public int defense;
    public ArmorType armorType;
}

public enum ArmorType
{
    HELMET,
    CHESTPLATE,
    LEGGINGS,
}

public class ArmorStat
{
    public int defense;
    public int damagePercentage;
    public int movementSpeedPercentage;
    public int critPercentage;
}
