using UnityEngine;

[CreateAssetMenu(menuName = "Weapon Behaviours/Shoot Projectile")]
public class ShootProjectile : WeaponBehaviour
{
    public override void Use(int damage, int critChance, float range, Camera camera, LayerMask groundMask, World world, int projectileId)
    {
        Debug.Log("shoot projectile1");
        if (ItemDataManager.GetProjectileFromId(projectileId) != null) 
        {
            Debug.Log("shoot projectile2");
            GameObject temp = Instantiate(ItemDataManager.GetProjectileFromId(projectileId).gameObject, camera.transform.position, Quaternion.identity, world.projectileTransform);
            temp.GetComponent<Projectile>().Init(camera.transform.forward, damage, critChance);
            World.AddProjectile(temp.transform);
        }
    }
}
