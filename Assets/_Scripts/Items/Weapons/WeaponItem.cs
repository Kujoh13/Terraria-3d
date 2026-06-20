using UnityEngine;

[CreateAssetMenu(menuName = "Items/Weapon")]
public class WeaponItem : Item
{
    public WeaponStat weaponStat;
    public float range;
    public WeaponBehaviour weaponBehaviour;
    public GameObject weaponPrefab;
    public GameObject projectilePrefab;
    public AmmunitionType amunitionType;
}

[System.Serializable]
public enum DamageType
{
    Melee,
    Ranged,
    Magic,
    Summon
}

[System.Serializable]
public struct WeaponStat
{
    public int damage;
    public int critChance;
    public float attackCoolDown;
    public float knockback;
    public DamageType damageType;
}