using UnityEngine;

[CreateAssetMenu(menuName = "Items/Weapon")]
public class WeaponData : ItemData
{
    public int damage;
    public float attackSpeed;
    public float range;
    public WeaponBehaviour weaponBehaviour;
    public ProjectileBehaviour projectileBehaviour;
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