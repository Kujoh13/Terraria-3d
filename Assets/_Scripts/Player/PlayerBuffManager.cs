using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerBuffManager : MonoBehaviour
{
    [Header("Reference")]
    public PlayerStats playerStats;
    public PlayerVitals playerVitals;

    private readonly List<ActiveBuff> activeBuffs = new();
    public IReadOnlyList<ActiveBuff> ActiveBuffs => activeBuffs;

    public event Action OnBuffsChanged;

    private void Awake()
    {
        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>();

        if (playerVitals == null)
            playerVitals = GetComponent<PlayerVitals>();
    }

    private void Update()
    {
        float now = Time.time;
        float delta = Time.deltaTime;
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            ActiveBuff activeBuff = activeBuffs[i];

            activeBuff.buff.OnTick(this, activeBuff, delta);

            if (!activeBuff.IsPermanent &&
                now >= activeBuff.expireTime)
            {
                RemoveBuff(activeBuff);
            }
        }
    }

    public bool HasBuff(BuffEffectSO buff)
    {
        return GetActiveBuff(buff) != null;
    }

    public ActiveBuff GetActiveBuff(BuffEffectSO buff)
    {
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            if (activeBuffs[i].buff == buff)
                return activeBuffs[i];
        }

        return null;
    }

    public void ApplyBuff(BuffEffectSO buff)
    {
        ActiveBuff existing = GetActiveBuff(buff);

        if (existing != null)
        {
            if (!existing.IsPermanent)
            {
                existing.expireTime = Time.time + buff.duration;
            }

            return;
        }

        ActiveBuff active = new(buff);

        activeBuffs.Add(active);

        playerStats.AddModifier(buff.statModifier);

        buff.OnApply(this, active);

        OnBuffsChanged?.Invoke();
    }

    public void RemoveBuff(BuffEffectSO buff)
    {
        ActiveBuff active = GetActiveBuff(buff);

        if (active != null)
            RemoveBuff(active);
    }

    private void RemoveBuff(ActiveBuff active)
    {
        active.buff.OnRemove(this, active);

        playerStats.RemoveModifier(active.buff.statModifier);

        activeBuffs.Remove(active);

        OnBuffsChanged?.Invoke();
    }

    public void ClearAllBuffs()
    {
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            RemoveBuff(activeBuffs[i]);
        }
    }
}

public class ActiveBuff
{
    public BuffEffectSO buff;
    public float expireTime;
    public bool IsPermanent => buff.durationType == BuffDurationType.Permanent;

    public float RemainingTime
    {
        get
        {
            if (IsPermanent)
                return float.PositiveInfinity;

            return Mathf.Max(0f, expireTime - Time.time);
        }
    }

    public ActiveBuff(BuffEffectSO buff)
    {
        this.buff = buff;
        if (!IsPermanent)
            expireTime = Time.time + buff.duration;
    }
}