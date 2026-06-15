using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField] private int maxHealth;
    public static float knockbackForce = 5f;
    public static float upwardForce = 3f;
    public static float hitCooldown = 0.2f;
    private int currentHealth;
    private Rigidbody rb;
    private float lastHitTime;
    private Character character;
    
    void Awake()
    {
        currentHealth = maxHealth;
        rb = GetComponent<Rigidbody>();
        character = GetComponent<Character>();
    }

    public void TakeDamage(int damage, int critChance, Vector3 direction)
    {
        if (Time.time - lastHitTime < hitCooldown) return;
        lastHitTime = Time.time;

        bool crit = Random.Range(0, 100) < critChance;
        if (crit) damage *= 2;

        currentHealth -= damage;

        ApplyKnockback(direction);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public bool CanTakeDamage()
    {
        return Time.time - lastHitTime > hitCooldown;
    }

    private void ApplyKnockback(Vector3 direction)
    {
        direction = direction.normalized;
        if (rb != null)
        {
            Vector3 horizontalDir = direction;
            horizontalDir.y = 0;
            horizontalDir = horizontalDir.normalized;

            Vector3 force = horizontalDir * knockbackForce + Vector3.up * upwardForce;
            rb.linearVelocity = Vector3.zero;
            rb.AddForce(force, ForceMode.Impulse);
            Debug.Log("knock back mob " + transform.name);
        }

        if (character != null)
        {
            character.Knockback(direction);
            Debug.Log("knock back player");
        }
    }

    public void Die()
    {
        if (character == null)
        {
            transform.GetComponent<Mob>().DropItems();
            Destroy(transform.gameObject);
        }
    }
}
