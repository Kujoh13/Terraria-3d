using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public abstract class Mob : MonoBehaviour
{
    [Header("Mob stats")]
    public string mobName;
    public MobHealth health;
    public int damage;
    public int contactDamage;
    public float speed;
    public Rigidbody rb;
    public static Transform player;
    [SerializeField] private Transform model;
    public List<DropItem> itemsDrops = new List<DropItem>();

    private void Awake()
    {
        health = GetComponent<MobHealth>();
    }

    protected virtual void Start()
    {
        if (player == null)
            player = Character.Instance.transform;
        health.OnDeath += DropItems;
    }

    public virtual void LookAtPlayer()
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
            var health = other.GetComponent<IDamageable>();
            if (health != null && contactDamage > 0)
            {
                health.TakeDamage(GetContactDamage());
            }
        }
    }
    public void DropItems()
    {
        foreach (var item in itemsDrops)
        {
            bool canDrop = Random.Range(0, 100) < item.percentage;
            if (canDrop)
            {
                ItemDropManager.Instance.CreateItemDrop(item.item.id, Random.Range(item.minDropAmount, item.maxDropAmount + 1), transform.position);
            }
        }
    }

    private DamageInfo GetContactDamage()
    {
        DamageInfo damageInfo = new DamageInfo();
        damageInfo.damage = contactDamage;
        damageInfo.direction = transform.position - player.position;

        return damageInfo;
    }
}

[System.Serializable]
public class DropItem
{
    public Item item;
    public int minDropAmount = 1;
    public int maxDropAmount = 1;
    public int percentage = 100;
}
