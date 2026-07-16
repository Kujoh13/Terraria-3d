using TMPro;
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(TextMeshProUGUI))]
public class DamagePopup : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TextMeshProUGUI damageText;

    [Header("Colors")]
    [SerializeField]
    private Color normalDamageColor = new Color(1f, 0.45f, 0.45f);

    [SerializeField]
    private Color criticalDamageColor = new Color(0.55f, 0.02f, 0.02f);

    [Header("Size")]
    [SerializeField] private float normalFontSize = 14f;
    [SerializeField] private float criticalFontSize = 18f;

    [Header("Movement")]
    [SerializeField] private float lifetime = 0.8f;
    [SerializeField] private float upwardSpeed = 35f;
    [SerializeField] private float horizontalSpeed = 12f;
    [SerializeField] private float verticalDeceleration = 25f;

    [Header("Fade")]
    [Range(0f, 1f)]
    [SerializeField] private float fadeStart = 0.55f;

    private RectTransform rectTransform;
    private Vector2 velocity;
    private Color startingColor;
    private float elapsedTime;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();

        if (damageText == null)
            damageText = GetComponent<TextMeshProUGUI>();
    }

    public void Initialize(int damage, bool isCritical)
    {
        damageText.text = damage.ToString();

        startingColor = isCritical ? criticalDamageColor : normalDamageColor;

        damageText.color = startingColor;

        damageText.fontSize = isCritical ? criticalFontSize : normalFontSize;

        elapsedTime = 0f;

        velocity = new Vector2(Random.Range(-horizontalSpeed, horizontalSpeed), upwardSpeed);
    }

    private void Update()
    {
        elapsedTime += Time.deltaTime;

        velocity.y -= verticalDeceleration * Time.deltaTime;

        rectTransform.anchoredPosition += velocity * Time.deltaTime;

        float normalizedTime = elapsedTime / lifetime;

        if (normalizedTime >= fadeStart)
        {
            float fadeProgress = Mathf.InverseLerp(fadeStart, 1f, normalizedTime);

            Color color = startingColor;
            color.a = 1f - fadeProgress;
            damageText.color = color;
        }

        if (elapsedTime >= lifetime)
            Destroy(gameObject);
    }
}