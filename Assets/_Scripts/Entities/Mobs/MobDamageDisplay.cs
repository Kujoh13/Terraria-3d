using UnityEngine;

public class MobDamageDisplay : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MobHealth mobHealth;
    [SerializeField] private DamagePopup damagePopupPrefab;
    [SerializeField] private RectTransform popupContainer;

    [Header("Spawn Position")]
    [SerializeField]
    private Vector2 basePosition = new Vector2(0f, 15f);

    [SerializeField]
    private Vector2 randomPositionRange = new Vector2(12f, 5f);

    private Camera mainCamera;

    private void Awake()
    {
        if (mobHealth == null)
            mobHealth = GetComponentInParent<MobHealth>();

        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    private void OnEnable()
    {
        if (mobHealth != null)
            mobHealth.OnDamaged += ShowDamage;
    }

    private void OnDisable()
    {
        if (mobHealth != null)
            mobHealth.OnDamaged -= ShowDamage;
    }

    private void ShowDamage(int damage, bool isCritical)
    {
        if (damagePopupPrefab == null || popupContainer == null)
            return;

        DamagePopup popup = Instantiate(
            damagePopupPrefab,
            popupContainer
        );

        RectTransform popupRect =
            popup.GetComponent<RectTransform>();

        popupRect.localScale = Vector3.one;
        popupRect.localRotation = Quaternion.identity;

        popupRect.anchoredPosition = basePosition + new Vector2(
            Random.Range(
                -randomPositionRange.x,
                randomPositionRange.x
            ),
            Random.Range(
                -randomPositionRange.y,
                randomPositionRange.y
            )
        );

        popup.Initialize(damage, isCritical);
    }
    private void LateUpdate()
    {
        if (mainCamera == null)
            return;

        transform.LookAt(transform.position + mainCamera.transform.rotation * Vector3.forward, mainCamera.transform.rotation * Vector3.up);
    }
}