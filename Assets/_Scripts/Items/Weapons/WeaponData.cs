using UnityEngine;

[CreateAssetMenu(menuName = "Items/Weapon")]
public class WeaponData : ItemData
{
    public int damage;
    public int critChance;
    public float attackSpeed;
    public float range;
    public WeaponBehaviour weaponBehaviour;
    public GameObject weaponPrefab;
    public GameObject projectilePrefab;
    public WeaponType weaponType;
}

public enum WeaponType
{
    Melee,
    Ranged,
    Magic
}

public struct WeaponStat
{
    public int damage;
    public int critChance;
    public float knockback;
}