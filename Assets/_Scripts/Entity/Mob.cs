using UnityEngine;

public abstract class Mob : MonoBehaviour
{
    public Health health;
    [SerializeField] private int damage;
    [SerializeField] private int contactDamage;
    public float speed;
    public Rigidbody rb;
    private static float despawnDistance = 50f;
    private static int critChance = 0;
    public static Transform player;
    [SerializeField] private Transform model;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody>();
        health = GetComponent<Health>();
    }

    private void Start()
    {
        if (player == null)
            player = Character.Instance.transform;
    }

    private void Update()
    {
        if (Vector3.Distance(transform.position, player.position) > despawnDistance)
        {
            World.RemoveMob(transform);
        }
    }

    public void LookAtPlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            model.rotation = targetRotation;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            var health = other.GetComponent<Health>();
            if (health != null && contactDamage > 0)
            {
                Vector3 direction = (other.transform.position - transform.position);
                health.TakeDamage(contactDamage, critChance, direction);
            }
        }
    }
}
