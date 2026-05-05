using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CraftingInterface : MonoBehaviour 
{
    public static CraftingInterface Instance;
    private Dictionary<int, int> materialDictionary = new Dictionary<int, int>();
    [SerializeField] private GameObject craftableItemPrefab;
    private List<CraftableItem> craftableItems = new List<CraftableItem>();
    [SerializeField] private GameObject craftingUI;
    [SerializeField] private Transform content;
    private Character character;
    private int count;
    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        craftingUI.SetActive(false);
        foreach (var item in ItemDataManager.itemDataDictionary)
        {
            materialDictionary.Add(item.Key, 0);
        }
    }

    public void UpdatePlayer(Character character)
    {
        this.character = character;
    }
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.C) && InventoryManager.Instance.IsInventoryOn())
        {
            if (craftingUI.activeSelf == false)
                OpenCraftingInterface(GetAllMaterials(), GetAllCraftingStationNearPlayer());
            else
                CloseCraftingInterface();
        }
    }

    public void OpenCraftingInterface(List<SlotData> materials, List<int> craftingStationIds)
    {
        Debug.Log("open crafting interface");
        craftingUI.SetActive(true);
        foreach (var item in ItemDataManager.itemDataDictionary)
        {
            materialDictionary[item.Key] = 0;
        }
        
        foreach (SlotData slotData in materials)
        {
            if (slotData.itemId >= 0)
            {
                materialDictionary[slotData.itemId] += slotData.itemQuantity;
            }
        }
        count = 0;
        foreach (var item in ItemDataManager.itemDataDictionary)
        {
            bool craftable = true;
            if (item.Value.craftingStation != null && craftingStationIds.Contains(item.Value.craftingStation.id) == false)
            {
                craftable = false;
            }
            else if (item.Value.recipe.Count == 0)
            {
                craftable = false;
            }
            else
            {
                foreach (var material in item.Value.recipe)
                {
                    if (materialDictionary[material.item.id] < material.amount)
                    {
                        craftable = false;
                    }
                }
            }
            if (craftable)
            {
                //Debug.Log("list size: " + craftableItems.Count + " count " + count);
                if (count >= craftableItems.Count)
                {
                    GameObject itemObject = Instantiate(craftableItemPrefab, content);
                    CraftableItem newItem = itemObject.GetComponent<CraftableItem>();
                    craftableItems.Add(newItem);
                }
                //Debug.Log("list size again: " + craftableItems.Count);
                craftableItems[count].SetItem(item.Key, ItemDataManager.GetSprite(item.Key));
                craftableItems[count].gameObject.SetActive(true);
                count++;
            }
        }
        if (count < craftableItems.Count)
        {
            for (int i = count; i < craftableItems.Count; i++)
            {
                craftableItems[i].gameObject.SetActive(false);
            }
        }
    }

    public void CraftItem(CraftableItem craftableItem)
    {
        if (InventoryManager.Instance.OnItemCraft(craftableItem.itemId) == false)
            return;

        Item item = ItemDataManager.itemDataDictionary[craftableItem.itemId];
        foreach (var material in item.recipe)
        {
            materialDictionary[material.item.id] -= material.amount;
            InventoryManager.Instance.RemoveItemFromInventory(new SlotData(material.item.id, material.amount));
        }

        for(int i = 0; i < Mathf.Min(count, craftableItems.Count); i++)
        {
            Item it = ItemDataManager.itemDataDictionary[craftableItems[i].itemId];
            foreach (var material in it.recipe)
            {
                if (materialDictionary[material.item.id] < material.amount)
                {
                    craftableItems[i].DarkenImage();
                    break;
                }
            }
        }
    }

    public void CloseCraftingInterface()
    {
        craftingUI.SetActive(false);
    }

    public List<SlotData> GetAllMaterials()
    {
        List<SlotData> result = new List<SlotData>();
        result.AddRange(InventoryManager.Instance.inventorySlots.Select(slot => slot.GetData()).ToList());
        if (StorageUI.Instance.gameObject.activeSelf == true)
        {
            result.AddRange(StorageUI.Instance.inventorySlots.Select(slot => slot.GetData()).ToList());
        }
        return result;
    }

    public List<int> GetAllCraftingStationNearPlayer()
    {
        List<int> result = new List<int>();
        Collider[] hits = Physics.OverlapSphere(character.transform.position, character.craftingStationRange, character.groundMask);

        foreach (var  hit in hits)
        {
            CraftingStation station = hit.GetComponent<CraftingStation>();
            if (station != null)
            {
                if (result.Contains(station.itemId) == false)
                {
                    result.Add(station.itemId);
                }
            }
        }
        Debug.Log("nearby station are: ");    
        foreach (var res in result)
        {
            Debug.Log(res);
        }
        return result;
    }
}
