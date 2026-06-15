using UnityEngine;

[CreateAssetMenu(menuName = "Weapon Behaviours/Swing")]
public class SwingWeapon : WeaponBehaviour
{
    public override void Use(WeaponItem weaponItem, Camera camera, LayerMask groundMask, ProjectileManager projectileManager, int ammunitionId = -1)
    {
        float range = weaponItem.range;
        int damage = weaponItem.damage;
        int critChance = weaponItem.critChance;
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

        if (weaponItem.projectilePrefab != null)
        {
            projectileManager.AddProjectile(weaponItem.projectilePrefab, weaponItem, camera.transform.position, camera.transform.forward);
        }
    }
}
