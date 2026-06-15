using UnityEngine;

[CreateAssetMenu(menuName = "Weapon Behaviours/Shoot Projectile")]
public class ShootProjectile : WeaponBehaviour
{
    public override void Use(WeaponItem weaponItem, Camera camera, LayerMask groundMask, ProjectileManager projectileManager, int ammunitionId = -1)
    {
        if (ammunitionId != -1)
        {
            Item item = ItemDataManager.GetItemData(ammunitionId);
            if (item is AmmunitionItem ammunitionItem)
            {
                projectileManager.AddProjectile(ammunitionItem.projectilePrefab, weaponItem, camera.transform.position, camera.transform.forward);
            }
        }
    }
}
