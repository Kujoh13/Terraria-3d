using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    [Header("Base Stats")]
    public int baseMaxHealth = 100;
    public int baseMaxMana = 100;
    public int baseHealthRegen = 1;
    public int baseManaRegen = 5;

    public float baseWalkSpeed = 5f;
    public float baseRunSpeed = 8f;

    public int baseDefense = 0;
    public int baseCritChance = 0;

    [Header("Damage Bonuses")]
    public float baseMeleeDamagePercent = 0f;
    public float baseRangedDamagePercent = 0f;
    public float baseMagicDamagePercent = 0f;
    public float baseSummonDamagePercent = 0f;
    public float baseOverallDamagePercent = 0f;

    [Header("Other")]
    public float baseAttackSpeedPercent = 0f;
    public float baseKnockbackPercent = 0f;

    private readonly List<StatModifier> modifiers = new List<StatModifier>();

    public event Action OnStatsChanged;

    private void Awake()
    {
        Instance = this;
    }

    public void AddModifier(StatModifier modifier)
    {
        if (modifier.statType == StatType.None)
            return;

        modifiers.Add(modifier);
        OnStatsChanged?.Invoke();
    }

    public void RemoveModifier(StatModifier modifier)
    {
        modifiers.Remove(modifier);
        OnStatsChanged?.Invoke();
    }

    public void AddModifiers(List<StatModifier> newModifiers)
    {
        foreach (StatModifier modifier in newModifiers)
        {
            modifiers.Add(modifier);
        }

        OnStatsChanged?.Invoke();
    }

    public void RemoveModifiers(List<StatModifier> oldModifiers)
    {
        foreach (StatModifier modifier in oldModifiers)
        {
            modifiers.Remove(modifier);
        }

        OnStatsChanged?.Invoke();
    }

    public int GetMaxHealth()
    {
        return Mathf.RoundToInt(baseMaxHealth + GetFlatStat(StatType.MaxHealth));
    }

    public int GetMaxMana()
    {
        return Mathf.RoundToInt(baseMaxMana + GetFlatStat(StatType.MaxMana));
    }

    public int GetHealthRegen()
    {
        return Mathf.RoundToInt(baseHealthRegen + GetFlatStat(StatType.HealthRegen));
    }

    public int GetManaRegen()
    {
        return Mathf.RoundToInt(baseManaRegen + GetFlatStat(StatType.ManaRegen));
    }

    public int GetDefense()
    {
        return Mathf.RoundToInt(baseDefense + GetFlatStat(StatType.Defense));
    }

    public float GetWalkSpeed()
    {
        return baseWalkSpeed * (1f + GetFlatStat(StatType.MovementSpeedPercent) / 100f);
    }

    public float GetRunSpeed()
    {
        return baseRunSpeed * (1f + GetFlatStat(StatType.MovementSpeedPercent) / 100f);
    }

    public int GetCritChance()
    {
        return Mathf.RoundToInt(baseCritChance + GetFlatStat(StatType.CritChance));
    }

    public float GetOverallDamageMultiplier()
    {
        float percent = baseOverallDamagePercent + GetFlatStat(StatType.OverallDamagePercent);
        return 1f + percent / 100f;
    }

    public float GetMeleeDamageMultiplier()
    {
        float percent = baseMeleeDamagePercent + GetFlatStat(StatType.MeleeDamagePercent);
        return 1f + percent / 100f;
    }

    public float GetRangedDamageMultiplier()
    {
        float percent = baseRangedDamagePercent + GetFlatStat(StatType.RangedDamagePercent);
        return 1f + percent / 100f;
    }

    public float GetMagicDamageMultiplier()
    {
        float percent = baseMagicDamagePercent + GetFlatStat(StatType.MagicDamagePercent);
        return 1f + percent / 100f;
    }

    public float GetSummonDamageMultiplier()
    {
        float percent = baseSummonDamagePercent + GetFlatStat(StatType.SummonDamagePercent);
        return 1f + percent / 100f;
    }

    public float GetAttackSpeedMultiplier()
    {
        float percent = baseAttackSpeedPercent + GetFlatStat(StatType.AttackSpeedPercent);
        return 1f + percent / 100f;
    }

    public float GetKnockbackMultiplier()
    {
        float percent = baseKnockbackPercent + GetFlatStat(StatType.KnockbackPercent);
        return 1f + percent / 100f;
    }

    private float GetFlatStat(StatType statType)
    {
        float total = 0f;

        foreach (StatModifier modifier in modifiers)
        {
            if (modifier.statType == statType)
            {
                total += modifier.value;
            }
        }

        return total;
    }
}

[System.Serializable]
public class StatModifier
{
    public StatType statType;
    public float value;
}

public enum StatType
{
    None,

    MaxHealth,
    MaxMana,
    HealthRegen,
    ManaRegen,

    MeleeDamagePercent,
    RangedDamagePercent,
    MagicDamagePercent,
    SummonDamagePercent,
    OverallDamagePercent,

    AttackSpeedPercent,
    CritChance,
    KnockbackPercent,
    MovementSpeedPercent,

    MaxSummonCount,
    MaxSentryCount,

    Defense
}