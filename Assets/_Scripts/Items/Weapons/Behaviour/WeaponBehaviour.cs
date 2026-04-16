using UnityEngine;

public abstract class WeaponBehaviour : ScriptableObject
{
    public abstract void Use(float range, WeaponType type, Camera camera, LayerMask groundMask, World world);
}