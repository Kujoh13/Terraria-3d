using UnityEngine;

[CreateAssetMenu(menuName = "Tool Behaviours/Mine Block")]
public class MineBlock : ToolBehaviour
{
    public override void Use(float range, int power, Camera camera, LayerMask groundMask, World world)
    {
        Ray playerRay = new Ray(camera.transform.position, camera.transform.forward);
        RaycastHit hit;
        if (Physics.Raycast(playerRay, out hit, range, groundMask))
        {
            if (hit.collider.GetComponent<Storage>() != null)
            {
                world.RemoveStorage(hit);
                Destroy(hit.collider.gameObject);
            }
            else if (hit.collider.GetComponent<CraftingStation>() != null)
            {
                world.RemoveCraftingStation(hit);
                Destroy(hit.collider.gameObject);
            }
            else
            {
                BlockType type = world.GetBlockType(hit);
                if (BlockDataManager.blockToItemDictionary.ContainsKey(type))
                {
                    int itemId = BlockDataManager.blockToItemDictionary[type];
                    Item itemData = ItemDataManager.GetItemData(itemId);
                    if (itemData is BlockItem blockData)
                    {
                        if (power >= blockData.powerNeeded && blockData.toolType == BlockToolType.Pickaxe)
                        {
                            InventoryManager.Instance.AddItemToInventory(new SlotData(itemId, 1));
                            world.SetBlock(hit, BlockType.Air);
                            Debug.Log("Mined block type of " + type);
                        }
                    }
                }
            }
            
        }
    }
}
