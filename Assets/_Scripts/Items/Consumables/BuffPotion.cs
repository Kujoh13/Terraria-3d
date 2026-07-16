using UnityEngine;
[CreateAssetMenu(menuName = "Consumable Item/Buff Potion")]
public class BuffPotion : ConsumableItem
{
    public BuffEffectSO buff;
    public override void Effect(PlayerBuffManager playerBuffManager)
    {
        playerBuffManager.ApplyBuff(buff);
    }
}
