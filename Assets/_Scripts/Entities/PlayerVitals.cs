using System;
using UnityEngine;

public class PlayerVitals : MonoBehaviour, IDamageable
{
    [Header("References")]
    public PlayerStats playerStats;

    [Header("Health")]
    public int currentHealth;
    public float invincibilityTime = 0.5f;

    [Header("Mana")]
    public int currentMana;

    [Header("Crit")]
    public float defaultCritMultiplier = 2f;

    public int MaxHealth => playerStats != null ? playerStats.GetMaxHealth() : 100;
    public int MaxMana => playerStats != null ? playerStats.GetMaxMana() : 100;

    public event Action<int, int> OnHealthChanged;
    public event Action<int, int> OnManaChanged;
    public event Action OnPlayerDeath;

    private bool isDead;
    private float lastHitTime;

    private void Awake()
    {
        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>();

        currentHealth = MaxHealth;
        currentMana = MaxMana;
    }

    private void OnEnable()
    {
        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>();

        if (playerStats != null)
            playerStats.OnStatsChanged += HandleStatsChanged;
    }

    private void OnDisable()
    {
        if (playerStats != null)
            playerStats.OnStatsChanged -= HandleStatsChanged;
    }

    private void Start()
    {
        UpdateHealthUI();
        UpdateManaUI();
    }

    private void HandleStatsChanged()
    {
        currentHealth = Mathf.Clamp(currentHealth, 0, MaxHealth);
        currentMana = Mathf.Clamp(currentMana, 0, MaxMana);

        UpdateHealthUI();
        UpdateManaUI();
    }

    public void TakeDamage(DamageInfo damageInfo)
    {
        if (isDead)
            return;

        if (Time.time - lastHitTime < invincibilityTime)
            return;

        lastHitTime = Time.time;

        int finalDamage = CalculateDamage(damageInfo);

        currentHealth -= finalDamage;
        currentHealth = Mathf.Clamp(currentHealth, 0, MaxHealth);

        ApplyKnockback(damageInfo);

        UpdateHealthUI();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private int CalculateDamage(DamageInfo damageInfo)
    {
        int finalDamage = damageInfo.damage;

        int defense = 0;

        if (playerStats != null)
            defense = playerStats.GetDefense();

        finalDamage -= defense;

        finalDamage = Mathf.Max(1, finalDamage);

        return finalDamage;
    }

    private void ApplyKnockback(DamageInfo damageInfo)
    {
        IKnockbackable knockbackable = GetComponent<IKnockbackable>();

        if (knockbackable == null)
            return;

        Vector3 direction = damageInfo.direction;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.001f)
            return;

        direction.Normalize();

        knockbackable.ApplyKnockback(direction, damageInfo.knockback);
    }

    public bool UseMana(int amount)
    {
        if (currentMana < amount)
            return false;

        currentMana -= amount;
        currentMana = Mathf.Clamp(currentMana, 0, MaxMana);

        UpdateManaUI();

        return true;
    }

    public void RestoreMana(int amount)
    {
        currentMana += amount;
        currentMana = Mathf.Clamp(currentMana, 0, MaxMana);

        UpdateManaUI();
    }

    public void Heal(int amount)
    {
        if (isDead)
            return;

        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, MaxHealth);

        UpdateHealthUI();
    }

    public void IncreaseHealthToNewMax()
    {
        currentHealth = MaxHealth;
        UpdateHealthUI();
    }

    public void IncreaseManaToNewMax()
    {
        currentMana = MaxMana;
        UpdateManaUI();
    }

    private void UpdateHealthUI()
    {
        OnHealthChanged?.Invoke(currentHealth, MaxHealth);
    }

    private void UpdateManaUI()
    {
        OnManaChanged?.Invoke(currentMana, MaxMana);
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log("Player died");

        OnPlayerDeath?.Invoke();

        // Respawn, open death screen, reload world, etc.
    }
}