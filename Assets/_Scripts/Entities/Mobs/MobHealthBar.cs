using UnityEngine;
using UnityEngine.UI;

public class MobHealthBar : MonoBehaviour
{
    public MobHealth mobHealth;
    public Slider healthSlider;

    private void Awake()
    {
        if ( mobHealth == null )
        {
            mobHealth = GetComponentInParent<MobHealth>();
        }
    }

    private void Start()
    {
        mobHealth.OnHealthChange += UpdateHealthBar;
    }

    private void UpdateHealthBar(int currentHealth, int maxHealth)
    {
        healthSlider.maxValue = maxHealth;
        healthSlider.value = currentHealth;

        gameObject.SetActive(currentHealth < maxHealth);
    }
}
