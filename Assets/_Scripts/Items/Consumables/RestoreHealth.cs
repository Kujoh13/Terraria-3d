using UnityEngine;

[CreateAssetMenu(menuName = "Consumable Item/Restore Health")]
public class RestoreHealth : ConsumableItem
{
    public int amount;
    public BuffEffectSO potionCooldownDebuff;
    public override void Effect(PlayerBuffManager playerBuffManager)
    {
        if (playerBuffManager.GetActiveBuff(potionCooldownDebuff) == null)
        {
            playerBuffManager.playerVitals.RestoreHealth(amount);
            playerBuffManager.ApplyBuff(potionCooldownDebuff);
        }
    }
}
