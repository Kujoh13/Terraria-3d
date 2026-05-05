using System.Collections.Generic;
using UnityEngine;

public class ItemDropManager : MonoBehaviour
{
    public static ItemDropManager Instance;
    [SerializeField] private GameObject itemDropPrefab;
    private Queue<ItemDrop> itemDropPool = new Queue<ItemDrop>();

    private void Awake()
    {
        Instance = this;
    }

    public ItemDrop CreateItemDrop(int itemId, int amount, Vector3 position)
    {
        ItemDrop itemDrop = null;
        if (itemDropPool.Count > 0)
        {
            itemDrop = itemDropPool.Dequeue();
            itemDrop.gameObject.SetActive(true);
        }
        else
        {
            GameObject itemObject = Instantiate(itemDropPrefab, transform);
            itemDrop = itemObject.GetComponent<ItemDrop>();
        }

        itemDrop.Init(itemId, amount, position);
        return itemDrop;
    }

    public void RemoveItemDrop(ItemDrop itemDrop)
    {
        itemDrop.GetComponent<Rigidbody>().useGravity = false;
        itemDrop.gameObject.SetActive(false);
        itemDropPool.Enqueue(itemDrop);
    }
}
