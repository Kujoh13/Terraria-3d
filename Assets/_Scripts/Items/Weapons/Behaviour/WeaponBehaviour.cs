using UnityEngine;

public abstract class WeaponBehaviour : ScriptableObject
{
    public abstract void Use(WeaponItem weaponItem, Camera camera, LayerMask groundMask, ProjectileManager projectileManager, int ammunitionId = -1);
}