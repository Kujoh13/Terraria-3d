using UnityEngine;
using UnityEngine.UI;

public class CraftableItem : MonoBehaviour
{
    [SerializeField] private Image itemImage;
    private static Color darkColor = new Color(0.4f, 0.4f, 0.4f, 1f);
    private static Color baseColor = Color.white;
    public int itemId;
    [SerializeField] private Button button;

    private void Start()
    {
        button.onClick.AddListener(() =>
        {
            CraftingInterface.Instance.CraftItem(this);
        });
    }

    public void SetItem(int itemId, Sprite sprite)
    {
        itemImage.sprite = sprite;
        itemImage.color = baseColor;
        this.itemId = itemId;
        button.interactable = true;
    }

    public void DarkenImage()
    {
        itemImage.color = darkColor;
        button.interactable = false;
    }
}
