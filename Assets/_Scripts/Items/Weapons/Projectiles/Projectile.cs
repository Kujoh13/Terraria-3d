using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private int damage;
    [SerializeField] private float velocity;

    private static ProjectileManager projectileManager;

    private Rigidbody rb;
    private int dmg;
    private int crit;
    private bool hasHit = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (rb.linearVelocity != Vector3.zero)
        {
            transform.forward = rb.linearVelocity.normalized;
        }
    }

    public void Init(Vector3 direction, int damage, int critChance, ProjectileManager manager)
    {
        if (projectileManager == null)
        {
            projectileManager = manager;
        }
        direction = Vector3.Normalize(direction);
        rb.linearVelocity = direction * velocity;
        dmg = this.damage + damage;
        crit = critChance;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasHit) return;
        hasHit = true;
        var health = collision.collider.GetComponent<Health>();

        if (health != null)
        {
            Vector3 direction = rb.linearVelocity;
            health.TakeDamage(dmg, crit, direction);
        }

        projectileManager.RemoveProjectile(this);
    }
}
