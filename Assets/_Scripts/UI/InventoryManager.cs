using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance;

    public InventorySlot[] inventorySlots;
    [SerializeField] private int rowCount;
    [SerializeField] private int columnCount;
    [SerializeField] private float slotGap;
    [SerializeField] private float slotSize;

    [SerializeField] private GameObject inventorySlotPrefab;
    [SerializeField] private Transform uiInventory;

    [SerializeField] private Image itemInHand;
    [SerializeField] private TextMeshProUGUI quantityInHand;
    [SerializeField] private Transform currentItem;
    [SerializeField] private TextMeshProUGUI currentItemName;

    public SlotData dataInHand;

    private bool fullInventory = true;
    private int currentItemPosition = 0;

    private void Awake()
    {
        itemInHand.gameObject.SetActive(false);
        Instance = this;
    }

    private void Start()
    {
        dataInHand = new SlotData();
        inventorySlots = new InventorySlot[rowCount * columnCount];
        for (int i = 0; i < rowCount; i++)
            for (int j = 0; j < columnCount; j++)
            {
                inventorySlots[i * columnCount + j] = Instantiate(inventorySlotPrefab, uiInventory).GetComponent<InventorySlot>();
                inventorySlots[i * columnCount + j].transform.localPosition = new Vector2(j * (slotGap + slotSize), -i * (slotGap + slotSize));
            }

        ToggleInventory();

        TestInventory();

        currentItem.position = inventorySlots[0].transform.position;
        currentItemName.text = ItemDataManager.GetItemName(inventorySlots[0].GetDataItemId());
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            ToggleInventory();
        }

        if (itemInHand.gameObject.activeSelf)
        {
            itemInHand.transform.position = Input.mousePosition;
        }
        CheckChangeCurrentItem();
    }

    public void OnSlotClicked(InventorySlot clickedSlot)
    {
        //Debug.Log("clicked a slot " + dataInHand.itemId + " " + dataInHand.itemQuantity);
        if (dataInHand == null || dataInHand.itemId == -1)
        {
            if (clickedSlot.GetData().itemId == -1) return;
            
            /// select a slot to hand
            dataInHand = clickedSlot.GetData();

            //Debug.Log("in hand empty now is " + dataInHand.itemId + " " + dataInHand.itemQuantity);

            UpdateItemInHand();
            clickedSlot.RemoveItem();

            //Debug.Log("in hand empty now is " + dataInHand.itemId + " " + dataInHand.itemQuantity);
        }
        else
        {
            //Debug.Log("in hand not empty");
            dataInHand = clickedSlot.SetSlot(dataInHand);

            if (dataInHand.itemId == -1)
            {
                itemInHand.sprite = null;
                itemInHand.gameObject.SetActive(false);
                quantityInHand.text = "";
            }
            else
            {
                UpdateItemInHand();
            }
        }
    }

    private void TestInventory()
    {
        inventorySlots[0].HardSetSlot(new SlotData(0, 999));
        inventorySlots[1].HardSetSlot(new SlotData(0, 999));
        inventorySlots[2].HardSetSlot(new SlotData(1, 999));
        inventorySlots[3].HardSetSlot(new SlotData(17, 1));
        inventorySlots[4].HardSetSlot(new SlotData(19, 1));
        inventorySlots[5].HardSetSlot(new SlotData(6, 67));
    }

    private void ToggleInventory()
    {
        fullInventory = !fullInventory;
        for (int i = columnCount; i < rowCount * columnCount; i++)
        {
            inventorySlots[i].gameObject.SetActive(fullInventory);

        }
        if (fullInventory)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
        else
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    private void CheckChangeCurrentItem()
    {
        for (int i = 0; i < 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                currentItem.transform.position = inventorySlots[i].transform.position;
                currentItemName.text = ItemDataManager.GetItemName(inventorySlots[i].GetDataItemId());
                currentItemPosition = i;
            }
        }
        if (Input.GetKeyDown(KeyCode.Alpha0))
        {
            currentItem.transform.position = inventorySlots[9].transform.position;
            currentItemName.text = ItemDataManager.GetItemName(inventorySlots[9].GetDataItemId());
            currentItemPosition = 9;
        }
    }

    private void UpdateItemInHand()
    {
        itemInHand.sprite = ItemDataManager.GetSprite(dataInHand.itemId);
        quantityInHand.text = dataInHand.itemQuantity > 1 ? dataInHand.itemQuantity.ToString() : "";
        if (dataInHand.itemId == -1 || dataInHand.itemQuantity == 0)
            itemInHand.gameObject.SetActive(false);
        else
            itemInHand.gameObject.SetActive(true);
    }

    public bool AddItemToInventory(SlotData slotData)
    {
        Debug.Log("Add item " + slotData.itemId + " to inventory");
        for (int i = 0; i < rowCount * columnCount; i++)
        {
            if (inventorySlots[i].GetDataItemId() == -1 || inventorySlots[i].GetDataItemId() == slotData.itemId)
            {
                slotData = inventorySlots[i].SetSlot(slotData);
                if (slotData == null || slotData.itemId == -1)
                    return true;
            }
        }
        return false;
    }

    public void PlaceBlock()
    {
        inventorySlots[currentItemPosition].PlaceBlock();
    }

    public int GetCurrentItemId()
    {
        return inventorySlots[currentItemPosition].GetDataItemId();
    }

    public void LoadData()
    {
        SlotData[] slotDatas = PlayerDataSaveSystem.Load();
        for (int i = 0; i < rowCount; i++)
            for (int j = 0; j < columnCount; j++)
            {
                inventorySlots[i * columnCount + j].HardSetSlot(slotDatas[i * columnCount + j]);
            }
    }

    public void HandleLeftClick(Camera camera, World world, LayerMask groundMask, LayerMask entityMask)
    {
        Ray playerRay = new Ray(camera.transform.position, camera.transform.forward);
        RaycastHit hit;
        float range = Character.interactionRayLength;
        int itemid = inventorySlots[currentItemPosition].GetDataItemId();

        ItemData itemData = ItemDataManager.itemDataDictionary[itemid]; 
        if (itemData is WeaponData)
        {

        }
        else if (itemData is ToolData toolData)
        {
            range = toolData.range;
            int power = toolData.power;
            toolData.toolBehaviour.Use(range, power, camera, groundMask, world);
        }  
    }

    public SlotData[] GetDataFromSlot()
    {
        SlotData[] result = inventorySlots.Select(slot => slot.GetData()).ToArray();
        return result;
    }

    public void SaveData()
    {
        PlayerDataSaveSystem.Save(GetDataFromSlot());
    }
}
