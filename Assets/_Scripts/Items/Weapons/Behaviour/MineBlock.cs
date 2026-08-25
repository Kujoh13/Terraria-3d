using UnityEngine;

[CreateAssetMenu(menuName = "Tool Behaviours/Mine Block")]
public class MineBlock : ToolBehaviour
{
    public AudioClip[] mineAudio;
    public override void Use(float range, int power, Camera camera, LayerMask groundMask, World world)
    {
        Ray playerRay = new Ray(camera.transform.position, camera.transform.forward);
        RaycastHit hit;
        if (Physics.Raycast(playerRay, out hit, range, groundMask))
        {
            BlockType type = world.GetBlockType(hit);
            if (BlockDataManager.blockTextureDataDictionary[(int)type] != null) 
            {
                if (BlockDataManager.blockTextureDataDictionary[(int)type].item == null)
                    return;
                int itemId = BlockDataManager.blockTextureDataDictionary[(int)type].item.id;
                if (itemId == -1)
                    return;
                Item itemData = ItemDataManager.GetItemData(itemId);
                if (itemData is BlockItem blockData)
                {
                    if (power >= blockData.powerNeeded && blockData.toolType == BlockToolType.Pickaxe)
                    {
                        bool isStorage = (itemData is StorageItem);
                        world.RemoveBlock(hit, isStorage);
                        ItemDropManager.Instance.CreateItemDrop(itemId, 1, hit.point);
                        Debug.Log("Mined block type of " + type);
                        SoundManager.Instance.PlayRandomAtPosition(mineAudio, hit.point);
                    }
                }
            }
            
        }
    }
}
