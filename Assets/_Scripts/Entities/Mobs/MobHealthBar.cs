using UnityEngine;
using UnityEngine.UI;

public class MobHealthBar : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MobHealth mobHealth;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image healthFillImage;
    [SerializeField] private Image backgroundFillImage;

    [Header("Colors")]
    [SerializeField] private Color fullHealthColor = Color.green;
    [SerializeField] private Color lowHealthColor = Color.red;

    [Range(0f, 1f)]
    [SerializeField] private float backgroundBrightness = 0.35f;

    private Camera mainCamera;

    private void Awake()
    {
        if (mobHealth == null)
            mobHealth = GetComponentInParent<MobHealth>();

        if (healthSlider == null)
            healthSlider = GetComponentInChildren<Slider>();

        if (healthFillImage == null && healthSlider != null)
            healthFillImage = healthSlider.fillRect.GetComponent<Image>();

        mainCamera = Camera.main;
    }

    private void Start()
    {
        mobHealth.OnHealthChange += UpdateHealthBar;
    }

    private void UpdateHealthBar(int currentHealth, int maxHealth)
    {
        if (healthSlider == null)
            return;

        healthSlider.maxValue = maxHealth;
        healthSlider.value = currentHealth;

        float healthPercent = maxHealth > 0 ? Mathf.Clamp01((float)currentHealth / maxHealth) : 0f;

        Color healthColor = Color.Lerp(lowHealthColor, fullHealthColor, healthPercent);

        if (healthFillImage != null)
            healthFillImage.color = healthColor;

        if (backgroundFillImage != null)
            backgroundFillImage.color = GetDarkerColor(healthColor);
    }

    private Color GetDarkerColor(Color color)
    {
        Color.RGBToHSV(color, out float hue, out float saturation, out float brightness);

        brightness *= backgroundBrightness;

        Color darkerColor = Color.HSVToRGB( hue, saturation, brightness);

        darkerColor.a = color.a;

        return darkerColor;
    }

    private void LateUpdate()
    {
        if (mainCamera == null)
            return;

        transform.LookAt(transform.position + mainCamera.transform.rotation * Vector3.forward, mainCamera.transform.rotation * Vector3.up);
    }
}
