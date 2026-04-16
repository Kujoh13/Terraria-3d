using UnityEngine;

[CreateAssetMenu(menuName = "Weapon Behaviours/Swing")]
public class SwingWeapon : WeaponBehaviour
{
    public override void Use(float range, WeaponType type, Camera camera, LayerMask groundMask, World world)
    {
        Ray playerRay = new Ray(camera.transform.position, camera.transform.forward);
        RaycastHit hit;
        if (Physics.Raycast(playerRay, out hit, range, groundMask))
        {
            
        }
    }
}
