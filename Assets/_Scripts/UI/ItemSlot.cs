using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public abstract class ItemSlot : MonoBehaviour, IPointerClickHandler
{
    protected SlotData slotData;
    public Image itemSprite;
    public TextMeshProUGUI quantityText;
    [SerializeField] private Button button;
    public PlayerUIManager playerUIManager;

    private void Awake()
    {
        slotData = new SlotData();
        itemSprite.gameObject.SetActive(false);
    }

    private void Start()
    {
        playerUIManager = FindAnyObjectByType<PlayerUIManager>();
        transform.GetComponent<RectTransform>().sizeDelta = new Vector2(playerUIManager.slotSize, playerUIManager.slotSize);
        itemSprite.rectTransform.sizeDelta = new Vector2(playerUIManager.slotSpriteSize, playerUIManager.slotSpriteSize);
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
    protected virtual void OnLeftClick()
    {
        playerUIManager.OnSlotClicked(this);
    }
    
    protected virtual void OnRightClick()
    {
        if (playerUIManager.ExtractFromSlot(this))
        {
            RemoveAmount(1);
        }
    }

    public virtual SlotData SetSlot(SlotData other)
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

    protected void UpdateItem()
    {
        itemSprite.gameObject.SetActive(slotData.itemQuantity > 0);
        itemSprite.sprite = ItemDataManager.GetSprite(slotData.itemId);
        if (slotData.itemId == -1)
        {
            itemSprite.gameObject.SetActive(false);
        }
        else
        {
            itemSprite.gameObject.SetActive(true);
        }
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
}
