using UnityEngine;

[CreateAssetMenu(menuName = "Items/Ammunition")]
public class AmmunitionItem : Item
{
    public AmmunitionType ammunitionType;
    public GameObject projectilePrefab;
}

public enum AmmunitionType
{
    None,
    Arrow,
    Bullet,
    Dart,
} 