using UnityEngine;
[CreateAssetMenu(menuName = "Consumable Item/Restore Mana")]
public class RestoreMana : ConsumableItem
{
    public int amount;
    public BuffEffectSO manaSicknessDebuff;
    public override void Effect(PlayerBuffManager playerBuffManager)
    {
        if (playerBuffManager.GetActiveBuff(manaSicknessDebuff) != null)
        {
            playerBuffManager.RemoveBuff(manaSicknessDebuff);
        }
        playerBuffManager.playerVitals.RestoreMana(amount);
        playerBuffManager.ApplyBuff(manaSicknessDebuff);
    }
}
