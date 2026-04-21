using UnityEngine;

public class Storage : MonoBehaviour
{
    public static int storageRow = 4;
    public static int storageCol = 10;
    private SlotData[] slots;
    private static InventorySlot[] inventorySlots;
    [SerializeField] private Transform storageUI;

    private void Awake()
    {
        slots = new SlotData[storageRow * storageCol];
    }

    private void Start()
    {
        if (inventorySlots == null)
        {
            float slotGap = InventoryManager.Instance.slotGap;
            float slotSize = InventoryManager.Instance.slotSize;
            inventorySlots = new InventorySlot[storageRow * storageCol];
            for (int i = 0; i < storageRow; i++)
                for (int j = 0; j < storageCol; j++)
                {
                    inventorySlots[i * storageCol + j] = Instantiate(InventoryManager.Instance.inventorySlotPrefab, storageUI).GetComponent<InventorySlot>();
                    inventorySlots[i * storageCol + j].transform.localPosition = new Vector2(j * (slotGap + slotSize), -i * (slotGap + slotSize));
                }
        }
    }

    public void OpenStorage()
    {
        storageUI.gameObject.SetActive(true);
        for (int i = 0; i < slots.Length; i++)
        {
            inventorySlots[i].HardSetSlot(slots[i]);
        }
    }

    public void CloseStorage()
    {
        storageUI.gameObject.SetActive(false);
    }
}
