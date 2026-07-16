using UnityEngine;

public abstract class ConsumableItem : Item
{
    public abstract void Effect(PlayerBuffManager playerBuffManager);
}
