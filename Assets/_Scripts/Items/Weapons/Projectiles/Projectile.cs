using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float velocity;

    private static ProjectileManager projectileManager;

    private Rigidbody rb;
    private DamageInfo damageInfo;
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

    public void Init(DamageInfo damageInfo, ProjectileManager manager)
    {
        if (projectileManager == null)
        {
            projectileManager = manager;
        }
        this.damageInfo = damageInfo;
        this.damageInfo.direction.Normalize();
        rb.linearVelocity = this.damageInfo.direction * velocity;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasHit) return;
        hasHit = true;
        var health = collision.collider.GetComponent<MobHealth>();

        if (health != null)
        {
            Vector3 direction = rb.linearVelocity;
            damageInfo.direction = direction;
            health.TakeDamage(damageInfo);
        }

        projectileManager.RemoveProjectile(this);
    }
}
