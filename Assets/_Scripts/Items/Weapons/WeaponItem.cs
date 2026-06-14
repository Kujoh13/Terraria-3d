using UnityEngine;

[CreateAssetMenu(menuName = "Items/Weapon")]
public class WeaponItem : Item
{
    public int damage;
    public int critChance;
    public float attackSpeed;
    public float range;
    public WeaponBehaviour weaponBehaviour;
    public GameObject weaponPrefab;
    public int projectileId = -1;
    public WeaponClass weaponClass;
}

public enum WeaponClass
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