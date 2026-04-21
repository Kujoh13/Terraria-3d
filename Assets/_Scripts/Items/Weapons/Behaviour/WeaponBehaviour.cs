using UnityEngine;

public abstract class WeaponBehaviour : ScriptableObject
{
    public abstract void Use(int damage, int critChance, float range, Camera camera, LayerMask groundMask, World world, GameObject projectilePrefab);
}