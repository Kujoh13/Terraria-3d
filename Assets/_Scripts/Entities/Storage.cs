using UnityEngine;

public class Storage : MonoBehaviour
{
    public static int storageRow = 4;
    public static int storageCol = 10;
    private ChunkData chunkData;
    private Vector3Int pos;
    private static InventorySlot[] inventorySlots;
    [SerializeField] private Transform storageUI;

    private void Init(ChunkData chunkData, Vector3Int blockPosition)
    {
        this.chunkData = chunkData;
        pos = blockPosition;
        chunkData.chunkEntityData.AddNewStorageDataByPosition(pos);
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
        var temp = chunkData.chunkEntityData.GetDataByPosition(pos);
        if (temp != null)
        {
            storageUI.gameObject.SetActive(true);
            for (int i = 0; i < temp.slotDatas.Length; i++)
            {
                inventorySlots[i].HardSetSlot(temp.slotDatas[i]);
            }
        }
    }

    public void CloseStorage()
    {
        storageUI.gameObject.SetActive(false);
    }
}
