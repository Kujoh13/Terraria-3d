using UnityEngine;

[CreateAssetMenu(menuName = "Tool Behaviours/Cut Tree")]
public class CutTree : ToolBehaviour
{
    public AudioClip[] cutAudio;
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
                    if (power >= blockData.powerNeeded && blockData.toolType == BlockToolType.Axe)
                    {
                        world.RemoveBlock(hit, false);
                        ItemDropManager.Instance.CreateItemDrop(itemId, 1, hit.point);
                        Debug.Log("Chopped tree type of " + type);
                        SoundManager.Instance.PlayRandomAtPosition(cutAudio, hit.point);
                    }
                }
            }

        }
    }
}
