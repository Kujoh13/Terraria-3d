using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private int damage;
    [SerializeField] private float velocity;
    [SerializeField] private bool gravity = false;

    private static float maxRange = 50f;
    private static Transform player;

    private Rigidbody rb;
    private int dmg;
    private int crit;
    private bool hasHit = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        if (player == null)
        {
            player = Character.Instance.transform;
        }
    }

    private void Update()
    {
        if (rb.linearVelocity != Vector3.zero)
        {
            transform.forward = rb.linearVelocity.normalized;
        }
        if (Vector3.Distance(player.position, transform.position) > maxRange)
        {
            World.RemoveProjectile(transform);
        }
    }

    public void Init(Vector3 direction, int damage = 0, int critChance = 0)
    {
        direction = Vector3.Normalize(direction);
        rb.linearVelocity = direction * velocity;
        if (gravity)
        {
            dmg = this.damage + damage;
            crit = critChance;
        }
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

        World.RemoveProjectile(transform);
    }
}
