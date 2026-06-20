using UnityEngine;

public static class PlayerDamageCalculator
{
    public static DamageInfo GetFinalDamageInfo(WeaponStat weaponStat, PlayerStats playerStats)
    {
        float damage = weaponStat.damage;

        damage *= playerStats.GetOverallDamageMultiplier();

        switch (weaponStat.damageType)
        {
            case DamageType.Melee:
                damage *= playerStats.GetMeleeDamageMultiplier();
                break;

            case DamageType.Ranged:
                damage *= playerStats.GetRangedDamageMultiplier();
                break;

            case DamageType.Magic:
                damage *= playerStats.GetMagicDamageMultiplier();
                break;

            case DamageType.Summon:
                damage *= playerStats.GetSummonDamageMultiplier();
                break;

        }

        return new DamageInfo
        {
            damage = Mathf.RoundToInt(damage),
            critChance = weaponStat.critChance + playerStats.GetCritChance(),
            knockback = weaponStat.knockback * playerStats.GetKnockbackMultiplier(),
        };
    }

    public static float GetAttackCoolDown(WeaponStat weaponStat, PlayerStats playerStats)
    {
        return weaponStat.attackCoolDown / playerStats.GetAttackSpeedMultiplier();
    }
}
