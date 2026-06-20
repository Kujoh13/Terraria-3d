using UnityEngine;

[CreateAssetMenu(menuName = "Weapon Behaviours/Shoot Projectile")]
public class ShootProjectile : WeaponBehaviour
{
    public override void Use(WeaponItem weaponItem, PlayerStats playerStats, Camera camera, LayerMask groundMask, ProjectileManager projectileManager, int ammunitionId = -1)
    {
        if (ammunitionId != -1)
        {
            Item item = ItemDataManager.GetItemData(ammunitionId);
            if (item is AmmunitionItem ammunitionItem)
            {
                DamageInfo damageInfo = PlayerDamageCalculator.GetFinalDamageInfo(weaponItem.weaponStat, playerStats);
                damageInfo.direction = camera.transform.forward;
                projectileManager.AddProjectile(ammunitionItem.projectilePrefab, damageInfo, camera.transform.position);
            }
        }
    }
}
