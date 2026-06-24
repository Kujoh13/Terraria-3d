using System;
using System.Collections;
using UnityEngine;

public class HeldWeaponView : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string attackTriggerName = "Attack";
    [SerializeField] private string attackSpeedParameterName = "AttackSpeedMultiplier";

    [Header("Animation Length")]
    [Tooltip("The length of the attack animation when Animator speed multiplier is 1.")]
    [SerializeField] private float baseAnimationDuration = 0.35f;

    [Header("Fallback Timing")]
    [SerializeField, Range(0f, 1f)] private float fallbackHitPercent = 0.45f;

    [Header("No Animation")]
    [SerializeField] private bool noAnimationHitImmediately = true;

    private int attackHash;
    private int attackSpeedHash;

    private Coroutine attackRoutine;
    private Action pendingHitAction;

    private bool hasHitThisAttack;
    private bool hasAttackTriggerParameter;
    private bool hasAttackSpeedParameter;

    public bool IsAttacking { get; private set; }

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        attackHash = Animator.StringToHash(attackTriggerName);
        attackSpeedHash = Animator.StringToHash(attackSpeedParameterName);

        CacheAnimatorParameters();
    }

    public void Init(WeaponItem weaponItem, PlayerStats playerStats)
    {
        CacheAnimatorParameters();
    }

    public void Attack(float attackDuration, Action onAttackHit)
    {
        pendingHitAction = onAttackHit;

        if (attackRoutine != null)
            StopCoroutine(attackRoutine);

        attackRoutine = StartCoroutine(AttackRoutine(attackDuration));
    }

    private IEnumerator AttackRoutine(float attackDuration)
    {
        IsAttacking = true;
        hasHitThisAttack = false;

        attackDuration = Mathf.Max(0.01f, attackDuration);

        bool canPlayAnimation = CanPlayAttackAnimation();

        if (canPlayAnimation)
        {
            float animationSpeedMultiplier = GetAnimationSpeedMultiplier(attackDuration);

            if (hasAttackSpeedParameter)
                animator.SetFloat(attackSpeedHash, animationSpeedMultiplier);

            animator.ResetTrigger(attackHash);
            animator.SetTrigger(attackHash);

            float hitDelay = attackDuration * fallbackHitPercent;

            if (hitDelay > 0f)
                yield return new WaitForSeconds(hitDelay);

            if (!hasHitThisAttack)
                OnAttackHit();

            float remaining = attackDuration - hitDelay;

            if (remaining > 0f)
                yield return new WaitForSeconds(remaining);
        }
        else
        {
            if (noAnimationHitImmediately)
            {
                OnAttackHit();
            }
            else
            {
                float hitDelay = attackDuration * fallbackHitPercent;

                if (hitDelay > 0f)
                    yield return new WaitForSeconds(hitDelay);

                OnAttackHit();
            }

            yield return new WaitForSeconds(attackDuration);
        }

        FinishAttack(false);
    }

    private float GetAnimationSpeedMultiplier(float desiredDuration)
    {
        if (baseAnimationDuration <= 0f)
            return 1f;

        return Mathf.Max(0.05f, baseAnimationDuration / desiredDuration);
    }

    private bool CanPlayAttackAnimation()
    {
        return animator != null
            && animator.runtimeAnimatorController != null
            && hasAttackTriggerParameter;
    }

    private void CacheAnimatorParameters()
    {
        hasAttackTriggerParameter = false;
        hasAttackSpeedParameter = false;

        if (animator == null)
            return;

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == attackTriggerName &&
                parameter.type == AnimatorControllerParameterType.Trigger)
            {
                hasAttackTriggerParameter = true;
            }

            if (parameter.name == attackSpeedParameterName &&
                parameter.type == AnimatorControllerParameterType.Float)
            {
                hasAttackSpeedParameter = true;
            }
        }
    }

    public void OnAttackHit()
    {
        if (hasHitThisAttack)
            return;

        hasHitThisAttack = true;
        pendingHitAction?.Invoke();
    }

    public void OnAttackFinished()
    {
        FinishAttack(true);
    }

    public void OnSwingHit()
    {
        OnAttackHit();
    }

    public void OnSwingFinished()
    {
        OnAttackFinished();
    }

    private void FinishAttack(bool stopRoutine)
    {
        IsAttacking = false;
        hasHitThisAttack = false;
        pendingHitAction = null;

        if (stopRoutine && attackRoutine != null)
            StopCoroutine(attackRoutine);

        attackRoutine = null;
    }

    private void OnDisable()
    {
        FinishAttack(true);
    }
}