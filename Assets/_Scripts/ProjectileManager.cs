using System.Collections.Generic;
using UnityEngine;

public class ProjectileManager : MonoBehaviour
{
    [Header("Projectiles Settings")]
    public int maxProjectiles = 100;
    public float maxDistanceFromplayer = 50f;

    private List<Projectile> projectiles = new();
    private Transform player;
    public void AddProjectile(GameObject projectilePrefab, WeaponItem weaponItem, Vector3 position, Vector3 direction)
    {
        ClearNullProjectiles();
        if (projectiles.Count == maxProjectiles)
            return;

        GameObject projectileObject = Instantiate(projectilePrefab, position, Quaternion.identity, transform);
        Projectile projectile = projectileObject.GetComponent<Projectile>();
        if (projectile == null)
        {
            Destroy(projectileObject);
            return;
        }
        int damage = weaponItem.damage;
        int critChance = weaponItem.critChance;
        projectile.Init(direction, damage, critChance, this);
        projectiles.Add(projectile);

    }

    public void RemoveProjectile(Projectile projectile)
    {
        projectiles.Remove(projectile);
        Destroy(projectile.gameObject);
    }

    private void ClearNullProjectiles()
    {
        for (int i = projectiles.Count - 1; i >= 0; i--)
        {
            if (projectiles[i] != null)
            {
                if (Vector3.Distance(projectiles[i].transform.position, player.position) > maxDistanceFromplayer)
                {
                    Destroy(projectiles[i].gameObject);
                    projectiles.RemoveAt(i);
                }
            }
            else
            {
                projectiles.RemoveAt(i);
            }
        }
    }

    public void UpdatePlayer(Transform player)
    {
        this.player = player;
    }
}
