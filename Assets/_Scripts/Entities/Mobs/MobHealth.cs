using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class MobHealth : MonoBehaviour, IDamageable
{
    [Header("Health Data")]
    [SerializeField] private int maxHealth;
    public int currentHealth;
    public float invincibilityTime = 0.1f;

    public event Action<int, int> OnHealthChange;
    public event Action<int, bool> OnDamaged;
    public event Action OnDeath;

    private float lastHitTime;
    private MobAudio mobAudio;

    private void Awake()
    {
        mobAudio = GetComponent<MobAudio>();
    }

    private void Start()
    {
        currentHealth = maxHealth;
        OnHealthChange?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(DamageInfo damageInfo)
    {
        if (Time.time - lastHitTime < invincibilityTime) return;
        lastHitTime = Time.time;

        bool crit = Random.Range(0, 100) < damageInfo.critChance;

        int finalDamage = CalculateDamage(damageInfo);  

        currentHealth -= finalDamage;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        ApplyKnockback(damageInfo);

        OnHealthChange?.Invoke(currentHealth, maxHealth);

        OnDamaged?.Invoke(finalDamage, crit);

        if (mobAudio != null)
        {
            mobAudio.PlayHurt();
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public bool CanTakeDamage()
    {
        return Time.time - lastHitTime > invincibilityTime;
    }

    private void ApplyKnockback(DamageInfo damageInfo)
    {
        IKnockbackable knockbackable = GetComponent<IKnockbackable>();

        if (knockbackable == null)
            return;

        Vector3 direction = damageInfo.direction;
        direction.y = 0f;
        direction.Normalize();

        knockbackable.ApplyKnockback(direction, damageInfo.knockback);
    }

    private int CalculateDamage(DamageInfo damageInfo)
    {
        bool isCrit = UnityEngine.Random.Range(0, 100) < damageInfo.critChance;

        if (isCrit)
            return damageInfo.damage * 2;

        return damageInfo.damage;
    }

    public void Die()
    {
        OnDeath?.Invoke();
        if (mobAudio != null)
        {
            mobAudio.PlayDeath();
        }
        Destroy(gameObject);
    }
}
