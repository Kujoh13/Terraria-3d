using UnityEngine;

[CreateAssetMenu(menuName = "Weapon Behaviours/Swing")]
public class SwingWeapon : WeaponBehaviour
{
    public AudioClip swingAudio;
    public override void Use(WeaponItem weaponItem, PlayerStats playerStats, Camera camera, LayerMask groundMask, ProjectileManager projectileManager, int ammunitionId = -1)
    {
        float range = weaponItem.range;
        Ray ray = new Ray(camera.transform.position, camera.transform.forward);

        RaycastHit[] hits = Physics.SphereCastAll(ray, 0.5f, range);
        Debug.Log("hit " + hits.Length + " objects");

        DamageInfo damageInfo = PlayerDamageCalculator.GetFinalDamageInfo(weaponItem.weaponStat, playerStats);
        SoundManager.Instance.PlayAtPosition(swingAudio, playerStats.transform.position);

        foreach (var hit in hits)
        {
            var health = hit.transform.GetComponent<MobHealth>();
            var character = hit.transform.GetComponent<Character>();
            if (health != null && character == null)
            {
                Debug.Log("Hit mob");
                Vector3 direction = (camera.transform.position - hit.transform.position).normalized;
                damageInfo.direction = direction;
                health.TakeDamage(damageInfo);
            }
        }

        if (weaponItem.projectilePrefab != null)
        {
            damageInfo.direction = camera.transform.forward;
            projectileManager.AddProjectile(weaponItem.projectilePrefab, damageInfo, camera.transform.position);
        }
    }
}
