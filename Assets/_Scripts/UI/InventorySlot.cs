using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventorySlot : MonoBehaviour, IPointerClickHandler
{
    private SlotData slotData;
    public Image itemSprite;
    public TextMeshProUGUI quantityText;
    [SerializeField] private Button button;

    private void Awake()
    {
        slotData = new SlotData();
        itemSprite.gameObject.SetActive(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            OnLeftClick();
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            OnRightClick();
        }
    }
    private void OnLeftClick()
    {
        InventoryManager.Instance.OnSlotClicked(this);
    }
    
    private void OnRightClick()
    {
        if (InventoryManager.Instance.ExtractFromSlot(this))
        {
            RemoveAmount(1);
        }
    }

    public SlotData SetSlot(SlotData other)
    {
        /// no item in slot
        if (slotData.itemId == -1)
        {
            Debug.Log("set slot empty slot");
            slotData = other;
            UpdateItem();
            return new SlotData(-1, 0);
        }

        
        if (other.itemId != slotData.itemId)
        {
            /// different item = swap
            Debug.Log("set slot swap item");
            SlotData temp = slotData;
            slotData = other;
            UpdateItem();
            return temp;
        }
        else
        {
            /// same item = stack
            Debug.Log("set slot stack item");
            int used = Mathf.Min(other.itemQuantity, ItemDataManager.GetMaxStack(slotData.itemId) - slotData.itemQuantity);
            slotData.itemQuantity += used;
            UpdateItem();
            return new SlotData(slotData.itemId, other.itemQuantity - used);
        }
    }

    public int RemoveAmount(int amount)
    {
        int left = Mathf.Max(0, amount - slotData.itemQuantity);
        slotData.itemQuantity = Mathf.Max(0, slotData.itemQuantity - amount);
        if (slotData.itemQuantity == 0) slotData.itemId = -1;
        UpdateItem();
        return left;
    }

    public void HardSetSlot(SlotData data)
    {
        slotData = new SlotData(data);
        UpdateItem();
    }

    public void RemoveItem()
    {
        itemSprite.sprite = null;
        quantityText.text = "";
        itemSprite.gameObject.SetActive(false);
        slotData.SetData(-1, 0);
    }

    private void UpdateItem()
    {
        itemSprite.gameObject.SetActive(slotData.itemQuantity > 0);
        itemSprite.sprite = ItemDataManager.GetSprite(slotData.itemId);
        quantityText.text = slotData.itemQuantity > 1 ? slotData.itemQuantity.ToString() : "";
    }

    public SlotData GetData()
    {
        return new SlotData(slotData.itemId, slotData.itemQuantity);
    }

    public int GetDataItemId()
    {
        return slotData.itemId;
    }

    public void PlaceBlock()
    {
        slotData.itemQuantity--;
        if (slotData.itemQuantity == 0)
        {
            RemoveItem();
        }
        else
        {
            UpdateItem();
        }
    }
}
