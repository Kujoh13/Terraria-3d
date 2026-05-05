using UnityEngine;

public class StorageUI : MonoBehaviour
{
    public static StorageUI Instance;
    public int storageRow = 4;
    public int storageCol = 10;
    public InventorySlot[] inventorySlots;

    private void Awake()
    {
        Instance = this;
    }
    private void Start()
    {
        float slotGap = InventoryManager.Instance.slotGap;
        float slotSize = InventoryManager.Instance.slotSize;
        inventorySlots = new InventorySlot[storageRow * storageCol];
        gameObject.SetActive(false);
        for (int i = 0; i < storageRow; i++)
            for (int j = 0; j < storageCol; j++)
            {
                inventorySlots[i * storageCol + j] = Instantiate(InventoryManager.Instance.inventorySlotPrefab, StorageUI.Instance.transform).GetComponent<InventorySlot>();
                inventorySlots[i * storageCol + j].transform.localPosition = new Vector2(j * (slotGap + slotSize), -i * (slotGap + slotSize));
            }
    }

    public void RemoveItem(SlotData slotData)
    {
        for (int i = 0; i < storageRow * storageCol; i++)
        {
            if (inventorySlots[i].GetDataItemId() == slotData.itemId)
            {
                int left = inventorySlots[i].RemoveAmount(slotData.itemQuantity);
                if (left == 0) return;
                else
                {
                    slotData.itemQuantity = left;
                }
            }
        }
    }
}
