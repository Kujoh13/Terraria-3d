using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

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
    public List<DropItem> itemsDrops = new List<DropItem>();

    protected virtual void Start()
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
            var health = other.GetComponent<Health>();
            if (health != null && contactDamage > 0)
            {
                Vector3 direction = (other.transform.position - transform.position);
                health.TakeDamage(contactDamage, critChance, direction);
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
}

[System.Serializable]
public class DropItem
{
    public Item item;
    public int minDropAmount = 1;
    public int maxDropAmount = 1;
    public int percentage = 100;
}
