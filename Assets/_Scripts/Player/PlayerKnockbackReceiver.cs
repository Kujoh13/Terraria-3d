using UnityEngine;

public class PlayerKnockbackReceiver : MonoBehaviour, IKnockbackable
{
    private PlayerMovement playerMovement;

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
    }

    public void ApplyKnockback(Vector3 direction, float strength)
    {
        playerMovement.Knockback(direction);
    }
}