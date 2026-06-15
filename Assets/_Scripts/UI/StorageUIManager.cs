using System.Linq;
using UnityEngine;

public class StorageUIManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerUIManager playerUIManager;
    [SerializeField] private GameObject storageSlotPrefab;

    [Header("Storage Settings")]
    [SerializeField] private int rowCount = 4;
    [SerializeField] private int colCount = 10;
    
    private ItemSlot[] storageSlots;

    private void Start()
    {
        float slotGap = playerUIManager.slotGap;
        float slotSize = playerUIManager.slotSize;
        storageSlots = new ItemSlot[rowCount * colCount];
        gameObject.SetActive(false);
        for (int i = 0; i < rowCount; i++)
            for (int j = 0; j < colCount; j++)
            {
                storageSlots[i * colCount + j] = Instantiate(storageSlotPrefab, transform).GetComponent<ItemSlot>();
                storageSlots[i * colCount + j].transform.localPosition = new Vector2(j * (slotGap + slotSize), -i * (slotGap + slotSize));
            }
    }

    public void RemoveItem(SlotData slotData)
    {
        for (int i = 0; i < rowCount * colCount; i++)
        {
            if (storageSlots[i].GetDataItemId() == slotData.itemId)
            {
                int left = storageSlots[i].RemoveAmount(slotData.itemQuantity);
                if (left == 0) return;
                else
                {
                    slotData.itemQuantity = left;
                }
            }
        }
    }

    public void SetStorageSlots(SlotData[] slotDatas)
    {
        for (int i = 0; i < slotDatas.Length; i++)
        {
            storageSlots[i].HardSetSlot(slotDatas[i]);
        }
    }

    public SlotData[] GetAllData()
    {
        SlotData[] result = storageSlots.Select(slot => slot.GetData()).ToArray();
        return result;
    }

    public int GetStorageSize()
    {
        return rowCount * colCount;
    }
}
