using UnityEngine;

[CreateAssetMenu(menuName = "Weapon Behaviours/Shoot Projectile")]
public class ShootProjectile : WeaponBehaviour
{
    public override void Use(int damage, int critChance, float range, Camera camera, LayerMask groundMask, World world, GameObject projectilePrefab)
    {
        if (projectilePrefab != null)
        {
            GameObject temp = Instantiate(projectilePrefab, world.projectileTransform);
            temp.GetComponent<Projectile>().Init(camera.transform.forward, damage, critChance);
            World.AddProjectile(temp.transform);
        }
    }
}
