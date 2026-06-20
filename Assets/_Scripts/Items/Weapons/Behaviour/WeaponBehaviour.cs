using UnityEngine;

public abstract class WeaponBehaviour : ScriptableObject
{
    public abstract void Use(WeaponItem weaponItem, PlayerStats playerStats, Camera camera, LayerMask groundMask, ProjectileManager projectileManager, int ammunitionId = -1);
}