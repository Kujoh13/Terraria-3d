using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CraftingInterface : MonoBehaviour 
{
    [Header("References")] 
    [SerializeField] private PlayerUIManager playerUIManager;
    [SerializeField] private GameObject craftableItemPrefab;
    [SerializeField] private GameObject craftingUI;
    [SerializeField] private Transform content;

    [Header("Crafting Settings")]
    public float craftingStationRange = 15f;

    private Dictionary<int, int> materialDictionary = new Dictionary<int, int>();
    private List<CraftableItem> craftableItems = new List<CraftableItem>();
    private Transform player;
    private int count;

    private void Start()
    {
        craftingUI.SetActive(false);
        foreach (var item in ItemDataManager.itemDataDictionary)
        {
            materialDictionary.Add(item.Key, 0);
        }
    }

    public void UpdatePlayer(Transform player)
    {
        this.player = player;
    }
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.C) && playerUIManager.IsPlayerUIOn())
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

    public void CraftItem(int itemId)
    {
        Item item = ItemDataManager.itemDataDictionary[itemId];
        foreach (var material in item.recipe)
        {
            materialDictionary[material.item.id] -= material.amount;
            playerUIManager.RemoveItemFromInventory(new SlotData(material.item.id, material.amount));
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
        result.AddRange(playerUIManager.GetAllInventoryData().ToList());
        if (playerUIManager.IsStorageOn() == true)
        {
            result.AddRange(playerUIManager.GetAllStorageData().ToList());
        }
        return result;
    }

    public List<int> GetAllCraftingStationNearPlayer()
    {
        List<int> result = new List<int>();
        Collider[] hits = Physics.OverlapSphere(player.position, craftingStationRange);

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
