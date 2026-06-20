using UnityEngine;

public class PlayerKnockbackReceiver : MonoBehaviour, IKnockbackable
{
    private Character character;

    private void Awake()
    {
        character = GetComponent<Character>();
    }

    public void ApplyKnockback(Vector3 direction, float strength)
    {
        character.Knockback(direction);
    }
}