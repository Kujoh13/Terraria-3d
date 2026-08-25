using System;
using UnityEngine;

public class PlayerVitals : MonoBehaviour, IDamageable
{
    [Header("References")]
    public PlayerStats playerStats;
    public PlayerAudio playerAudio;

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

    private float healthRegenTimer;
    private float manaRegenTimer;

    private void Awake()
    {
        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>();

        if (playerAudio == null)
            playerAudio = GetComponent<PlayerAudio>();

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

    private void Update()
    {
        RegenerateHealth();
        RegenerateMana();
    }

    private void RegenerateHealth()
    {
        if (isDead)
            return;

        int regen = playerStats.GetHealthRegen();

        if (regen == 0)
        {
            healthRegenTimer = 0f;
            return;
        }

        // Do not run positive regen when already full.
        if (regen > 0 && currentHealth >= MaxHealth)
        {
            healthRegenTimer = 0f;
            return;
        }

        // Do not run negative regen when already at zero.
        if (regen < 0 && currentHealth <= 0)
        {
            healthRegenTimer = 0f;
            return;
        }

        float interval = 1f / Mathf.Abs(regen);

        healthRegenTimer += Time.deltaTime;

        while (healthRegenTimer >= interval)
        {
            healthRegenTimer -= interval;

            RestoreHealth(regen > 0 ? 1 : -1);

            if (isDead || currentHealth <= 0 || currentHealth >= MaxHealth)
            {
                healthRegenTimer = 0f;
                break;
            }
        }
    }

    private void RegenerateMana()
    {
        if (isDead)
            return;

        int regen = playerStats.GetManaRegen();

        if (regen == 0)
        {
            manaRegenTimer = 0f;
            return;
        }

        if (regen > 0 && currentMana >= MaxMana)
        {
            manaRegenTimer = 0f;
            return;
        }

        if (regen < 0 && currentMana <= 0)
        {
            manaRegenTimer = 0f;
            return;
        }

        float interval = 1f / Mathf.Abs(regen);

        manaRegenTimer += Time.deltaTime;

        while (manaRegenTimer >= interval)
        {
            manaRegenTimer -= interval;

            RestoreMana(regen > 0 ? 1 : -1);

            if (currentMana <= 0 || currentMana >= MaxMana)
            {
                manaRegenTimer = 0f;
                break;
            }
        }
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
        //if (isDead)
        //    return;

        if (Time.time - lastHitTime < invincibilityTime)
            return;

        lastHitTime = Time.time;

        int finalDamage = CalculateDamage(damageInfo);

        currentHealth -= finalDamage;
        currentHealth = Mathf.Clamp(currentHealth, 0, MaxHealth);
        playerAudio.PlayHurt();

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

        Debug.Log("Player got hit");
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
        if (isDead || amount == 0)
            return;
        currentMana += amount;
        currentMana = Mathf.Clamp(currentMana, 0, MaxMana);

        UpdateManaUI();
    }

    public void RestoreHealth(int amount)
    {
        if (isDead || amount == 0)
            return;

        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, MaxHealth);

        UpdateHealthUI();

        if (currentHealth <= 0)
            Die();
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

        playerAudio.PlayDeath();

        OnPlayerDeath?.Invoke();

        // Respawn, open death screen, reload world, etc.
    }
}