using System;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class HeldItemManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform handSocket;
    [SerializeField] private PlayerStats playerStats;

    [Header("Non Weapon Item")]
    [SerializeField] private GameObject nonWeaponHeldPrefab;

    [Header("Switch Animation")]
    [SerializeField] private float switchDuration = 0.15f;
    [SerializeField] private Vector3 hiddenOffset = new Vector3(0f, -0.3f, 0f);

    private GameObject currentHeldObject;
    private HeldWeaponView currentWeaponView;
    private HeldSpriteItemView currentSpriteView;

    private Item currentItem;
    private Item requestedItem;

    private Item queuedItemAfterAttack;
    private bool hasQueuedItemAfterAttack;

    private Coroutine switchRoutine;
    private bool isSwitching;
    private int switchVersion;

    private float attackCooldownTimer;

    public bool IsSwitching => isSwitching;

    public bool IsAttacking
    {
        get
        {
            return currentWeaponView != null && currentWeaponView.IsAttacking;
        }
    }

    public Item CurrentItem => currentItem;

    public GameObject CurrentHeldObject => currentHeldObject;

    public float AttackCooldownTimer => attackCooldownTimer;

    private void Update()
    {
        if (attackCooldownTimer > 0f)
            attackCooldownTimer -= Time.deltaTime;

        if (attackCooldownTimer < 0f)
            attackCooldownTimer = 0f;

        // If player scrolled during attack, equip the latest selected item after attack ends.
        if (hasQueuedItemAfterAttack && !IsAttacking)
        {
            Item itemToEquip = queuedItemAfterAttack;

            hasQueuedItemAfterAttack = false;
            queuedItemAfterAttack = null;

            SetItemInHand(itemToEquip);
        }
    }

    public void SetItemInHand(Item item)
    {
        // Do not switch in the middle of an attack.
        // But remember the latest selected item.
        if (IsAttacking)
        {
            queuedItemAfterAttack = item;
            hasQueuedItemAfterAttack = true;
            return;
        }

        // Already holding this item and not switching.
        if (!isSwitching && item == currentItem && currentHeldObject != null)
        {
            RefreshCurrentHeldItem();
            return;
        }

        // Already switching to this requested item.
        if (isSwitching && item == requestedItem)
            return;

        requestedItem = item;
        StartSwitchToItem(item);
    }

    private void StartSwitchToItem(Item item)
    {
        switchVersion++;

        if (switchRoutine != null)
            StopCoroutine(switchRoutine);

        switchRoutine = StartCoroutine(SwitchItemRoutine(item, switchVersion));
    }

    private IEnumerator SwitchItemRoutine(Item newItem, int version)
    {
        isSwitching = true;

        Vector3 shownLocalPosition = Vector3.zero;
        Vector3 hiddenLocalPosition = hiddenOffset;

        GameObject oldObject = currentHeldObject;

        if (oldObject != null)
        {
            yield return MoveObject(
                oldObject,
                oldObject.transform.localPosition,
                hiddenLocalPosition,
                switchDuration * 0.5f,
                version
            );

            if (version != switchVersion)
                yield break;

            Destroy(oldObject);
        }

        currentHeldObject = null;
        currentWeaponView = null;
        currentSpriteView = null;
        currentItem = newItem;

        if (newItem != null)
        {
            SpawnHeldItem(newItem);

            if (currentHeldObject != null)
            {
                currentHeldObject.transform.localPosition = hiddenLocalPosition;
                currentHeldObject.transform.localRotation = Quaternion.identity;
                currentHeldObject.transform.localScale = Vector3.one;

                yield return MoveObject(
                    currentHeldObject,
                    hiddenLocalPosition,
                    shownLocalPosition,
                    switchDuration * 0.5f,
                    version
                );

                if (version != switchVersion)
                    yield break;
            }
        }

        isSwitching = false;
        switchRoutine = null;
    }

    private IEnumerator MoveObject(GameObject obj, Vector3 from, Vector3 to, float duration, int version)
    {
        if (obj == null)
            yield break;

        if (duration <= 0f)
        {
            obj.transform.localPosition = to;
            yield break;
        }

        float timer = 0f;

        while (timer < duration)
        {
            if (obj == null)
                yield break;

            if (version != switchVersion)
                yield break;

            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / duration);
            obj.transform.localPosition = Vector3.Lerp(from, to, t);

            yield return null;
        }

        if (obj != null && version == switchVersion)
            obj.transform.localPosition = to;
    }

    private void SpawnHeldItem(Item item)
    {
        if (handSocket == null)
        {
            Debug.LogWarning("HeldItemManager has no handSocket assigned.");
            return;
        }

        if (item is WeaponItem weaponItem)
        {
            SpawnWeapon(weaponItem);
        }
        else
        {
            SpawnNonWeapon(item);
        }
    }

    private void SpawnWeapon(WeaponItem weaponItem)
    {
        if (weaponItem.weaponPrefab == null)
        {
            Debug.LogWarning($"{weaponItem.name} has no weaponPrefab assigned.");
            return;
        }

        currentHeldObject = Instantiate(weaponItem.weaponPrefab, handSocket, false);

        currentHeldObject.transform.localPosition = Vector3.zero;
        currentHeldObject.transform.localRotation = Quaternion.identity;
        currentHeldObject.transform.localScale = Vector3.one;

        currentWeaponView = currentHeldObject.GetComponent<HeldWeaponView>();

        if (currentWeaponView != null)
        {
            currentWeaponView.Init(weaponItem, playerStats);
        }
        else
        {
            Debug.LogWarning($"{weaponItem.weaponPrefab.name} has no HeldWeaponView component.");
        }
    }

    private void SpawnNonWeapon(Item item)
    {
        if (nonWeaponHeldPrefab == null)
        {
            Debug.LogWarning("HeldItemManager has no nonWeaponHeldPrefab assigned.");
            return;
        }

        currentHeldObject = Instantiate(nonWeaponHeldPrefab, handSocket, false);

        currentHeldObject.transform.localPosition = Vector3.zero;
        currentHeldObject.transform.localRotation = Quaternion.identity;
        currentHeldObject.transform.localScale = Vector3.one;

        currentSpriteView = currentHeldObject.GetComponent<HeldSpriteItemView>();

        if (currentSpriteView == null)
        {
            Debug.LogWarning($"{nonWeaponHeldPrefab.name} has no HeldSpriteItemView component.");
            return;
        }

        currentSpriteView.SetSprite(GetItemSprite(item));
    }

    public bool CanAttack()
    {
        return !isSwitching
            && attackCooldownTimer <= 0f
            && currentWeaponView != null;
    }

    public bool TryAttack(WeaponItem weaponItem, Action onAttackHit)
    {
        if (weaponItem == null)
            return false;

        if (!CanAttack())
            return false;

        float finalCooldown = GetFinalAttackCooldown(weaponItem);

        attackCooldownTimer = finalCooldown;

        // This requires your HeldWeaponView to have:
        // public void Attack(float attackDuration, Action onAttackHit)
        currentWeaponView.Attack(finalCooldown, onAttackHit);

        return true;
    }

    private float GetFinalAttackCooldown(WeaponItem weaponItem)
    {
        float baseCooldown = weaponItem.weaponStat.attackCoolDown;

        float attackSpeedMultiplier = 1f;

        if (playerStats != null)
            attackSpeedMultiplier = Mathf.Max(0.05f, playerStats.GetAttackSpeedMultiplier());

        return Mathf.Max(0.01f, baseCooldown / attackSpeedMultiplier);
    }

    private void RefreshCurrentHeldItem()
    {
        if (currentItem == null)
            return;

        if (currentItem is WeaponItem weaponItem)
        {
            if (currentWeaponView != null)
                currentWeaponView.Init(weaponItem, playerStats);
        }
        else
        {
            if (currentSpriteView != null)
                currentSpriteView.SetSprite(GetItemSprite(currentItem));
        }
    }

    private Sprite GetItemSprite(Item item)
    {
        if (item == null)
            return null;

        return ItemDataManager.GetSprite(item.id);
    }
}