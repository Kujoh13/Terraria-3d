using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerVitalsUI : MonoBehaviour
{
    private PlayerVitals playerVitals;

    [Header("Health UI")]
    public Slider healthSlider;
    public TextMeshProUGUI healthText;

    [Header("Mana UI")]
    public Slider manaSlider;
    public TextMeshProUGUI manaText;

    private void Start()
    {
        gameObject.SetActive(false);
    }


    public void UpdatePlayer(PlayerVitals playerVitals)
    {
        this.playerVitals = playerVitals;
        playerVitals.OnHealthChanged += UpdateHealthUI;
        playerVitals.OnManaChanged += UpdateManaUI;

        UpdateHealthUI(playerVitals.currentHealth, playerVitals.MaxHealth);
        UpdateManaUI(playerVitals.currentMana, playerVitals.MaxMana);

        gameObject.SetActive(true);
    }

    private void UpdateHealthUI(int currentHealth, int maxHealth)
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }

        if (healthText != null)
        {
            healthText.text = $"{currentHealth} / {maxHealth}";
        }
    }

    private void UpdateManaUI(int currentMana, int maxMana)
    {
        if (manaSlider != null)
        {
            manaSlider.maxValue = maxMana;
            manaSlider.value = currentMana;
        }

        if (manaText != null)
        {
            manaText.text = $"{currentMana} / {maxMana}";
        }
    }
}