using UnityEngine;

[CreateAssetMenu(menuName = "Items/Armor")]
public class ArmorData : ItemData
{
    public int armorSetId;
    public int defense;
    public ArmorBehaviour armorBehaviour;
}
