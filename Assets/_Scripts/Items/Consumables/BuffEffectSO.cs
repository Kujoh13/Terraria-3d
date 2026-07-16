using UnityEngine;

[CreateAssetMenu(menuName = "Scriptable Objects/BuffEffectSO")]
public class BuffEffectSO : ScriptableObject
{
    public string buffName;

    public Sprite icon;

    public BuffDurationType durationType;

    public float duration;

    public bool isDebuff;

    public StatModifier statModifier = new();

    public virtual void OnApply(PlayerBuffManager manager, ActiveBuff activeBuff) { }

    public virtual void OnRemove(PlayerBuffManager manager, ActiveBuff activeBuff) { }

    public virtual void OnTick(PlayerBuffManager manager, ActiveBuff activeBuff, float deltaTime) { }
}

public enum BuffDurationType
{
    Timed,      // Counts down
    Permanent   // Until removed manually
}
