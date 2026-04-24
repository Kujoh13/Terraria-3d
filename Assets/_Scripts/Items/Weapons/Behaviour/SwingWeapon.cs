using UnityEngine;

[CreateAssetMenu(menuName = "Weapon Behaviours/Swing")]
public class SwingWeapon : WeaponBehaviour
{
    public override void Use(int damage, int critChance, float range, Camera camera, LayerMask groundMask, World world, int projectileId)
    {
        Ray ray = new Ray(camera.transform.position, camera.transform.forward);

        RaycastHit[] hits = Physics.SphereCastAll(ray, 0.5f, range);
        Debug.Log("hit " + hits.Length + " objects");

        foreach (var hit in hits)
        {
            var health = hit.transform.GetComponent<Health>();
            var character = hit.transform.GetComponent<Character>();
            if (health != null && character == null)
            {
                Debug.Log("Hit mob");
                Vector3 direction = (hit.transform.position - camera.transform.position).normalized;
                health.TakeDamage(damage, critChance, direction);
            }
        }

        if (ItemDataManager.GetProjectileFromId(projectileId) != null)
        {
            GameObject temp = Instantiate(ItemDataManager.GetProjectileFromId(projectileId).gameObject, world.projectileTransform);
            temp.GetComponent<Projectile>().Init(camera.transform.forward, damage, critChance);
            World.AddProjectile(temp.transform);
        }
    }
}
