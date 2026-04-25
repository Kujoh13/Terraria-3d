using UnityEngine;

[CreateAssetMenu(menuName = "Items/Armor")]
public class ArmorItem : Item
{
    public int armorSetId;
    public int defense;
    public ArmorBehaviour armorBehaviour;
    public ArmorType armorType;
}

public enum ArmorType
{
    HELMET,
    CHESTPLATE,
    LEGGINGS,
}
