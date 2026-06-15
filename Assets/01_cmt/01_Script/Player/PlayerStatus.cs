using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class PlayerStatus : MonoBehaviour, IDamageable
{
    [Header("=== 원본 기본 스탯 데이터 연결 ===")]
    [SerializeField] private SO_PlayerStatData baseStatData;

    [Header("=== 기본 스탯 폴백 값 ===")]
    [FormerlySerializedAs("maxHp")]
    [SerializeField] private float fallbackMaxHp = 100f;
    [SerializeField] private float fallbackMaxStamina = 10f;
    [SerializeField] private float fallbackStaminaRegenRate = 1f;

    [Header("=== 피해 처리 참조 ===")]
    [SerializeField] private PlayerController3D playerController;

    [Header("=== 실시간 현재 값 (가변) ===")]
    [SerializeField] private float currentHp;
    [SerializeField] private float currentStamina;
    [SerializeField] private bool hasDied = false;

    [Header("=== 실시간 버프/음식 추가 수치 (가변) ===")]
    [SerializeField] private float foodHpBonus = 0f;
    [SerializeField] private float foodStaminaBonus = 0f;

    public float CurrentHp => currentHp;
    public float CurrentStamina => currentStamina;
    public bool IsDead => hasDied || currentHp <= 0f;

    public float MaxHp =>
        (baseStatData != null ? baseStatData.baseMaxHp : fallbackMaxHp) +
        foodHpBonus;

    public float MaxStamina =>
        (baseStatData != null ? baseStatData.baseMaxStamina : fallbackMaxStamina) +
        foodStaminaBonus;

    public float StaminaRegenRate =>
        baseStatData != null
            ? baseStatData.baseStaminaRegenRate
            : fallbackStaminaRegenRate;

    public event Action OnDied;
    public event Action OnHpChanged;
    public event Action OnStaminaChanged;

    private Coroutine hpBuffRoutine;
    private Coroutine staminaBuffRoutine;
    private float staminaRecoveryBlockTimer;

    private void Awake()
    {
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController3D>();
        }
    }

    private void Start()
    {
        currentHp = MaxHp;
        currentStamina = MaxStamina;
        hasDied = false;

        RaiseHpChanged();
        RaiseStaminaChanged();
    }

    private void Update()
    {
        if (IsDead)
        {
            return;
        }

        if (staminaRecoveryBlockTimer > 0f)
        {
            staminaRecoveryBlockTimer -= Time.deltaTime;
            return;
        }

        if (currentStamina >= MaxStamina)
        {
            return;
        }

        currentStamina += StaminaRegenRate * Time.deltaTime;
        currentStamina = Mathf.Min(currentStamina, MaxStamina);
        RaiseStaminaChanged();
    }

    public bool UseStamina(float amount)
    {
        if (IsDead)
        {
            return false;
        }

        if (amount <= 0f)
        {
            return false;
        }

        if (amount > currentStamina)
        {
            return false;
        }

        currentStamina -= amount;
        currentStamina = Mathf.Clamp(currentStamina, 0f, MaxStamina);
        RaiseStaminaChanged();
        return true;
    }

    public void BlockStaminaRecovery(float duration)
    {
        if (duration <= 0f)
        {
            return;
        }

        staminaRecoveryBlockTimer = Mathf.Max(
            staminaRecoveryBlockTimer,
            duration);
    }

    public void RecoverStamina(float amount)
    {
        if (IsDead)
        {
            return;
        }

        if (amount <= 0f)
        {
            return;
        }

        currentStamina += amount;
        currentStamina = Mathf.Min(currentStamina, MaxStamina);
        RaiseStaminaChanged();
    }

    public void RecoverHp(float amount)
    {
        if (IsDead)
        {
            return;
        }

        if (amount <= 0f)
        {
            return;
        }

        currentHp += amount;
        currentHp = Mathf.Min(currentHp, MaxHp);
        RaiseHpChanged();
    }

    public float TakeDamage(DamageInfo info)
    {
        if (IsDead)
        {
            return 0f;
        }

        if (playerController != null && playerController.IsRolling)
        {
            return 0f;
        }

        if (info.RawDamage <= 0f)
        {
            return 0f;
        }

        float damageAmount = info.RawDamage;

        currentHp -= damageAmount;
        currentHp = Mathf.Max(currentHp, 0f);
        RaiseHpChanged();

        if (currentHp <= 0f)
        {
            Die();
        }

        return damageAmount;
    }

    public void ApplyFoodHpBuff(float bonusAmount, float duration)
    {
        if (hpBuffRoutine != null)
        {
            StopCoroutine(hpBuffRoutine);
        }

        hpBuffRoutine = StartCoroutine(HpBuffTimer(bonusAmount, duration));
    }

    private IEnumerator HpBuffTimer(float bonusAmount, float duration)
    {
        foodHpBonus = bonusAmount;
        currentHp = Mathf.Min(currentHp, MaxHp);
        RaiseHpChanged();

        yield return new WaitForSeconds(duration);

        foodHpBonus = 0f;
        currentHp = Mathf.Min(currentHp, MaxHp);
        RaiseHpChanged();
        hpBuffRoutine = null;
    }

    public void ApplyFoodStaminaBuff(float bonusAmount, float duration)
    {
        if (staminaBuffRoutine != null)
        {
            StopCoroutine(staminaBuffRoutine);
        }

        staminaBuffRoutine = StartCoroutine(
            StaminaBuffTimer(bonusAmount, duration));
    }

    private IEnumerator StaminaBuffTimer(float bonusAmount, float duration)
    {
        foodStaminaBonus = bonusAmount;
        currentStamina = Mathf.Min(currentStamina, MaxStamina);
        RaiseStaminaChanged();

        yield return new WaitForSeconds(duration);

        foodStaminaBonus = 0f;
        currentStamina = Mathf.Min(currentStamina, MaxStamina);
        RaiseStaminaChanged();
        staminaBuffRoutine = null;
    }

    private void Die()
    {
        if (hasDied)
        {
            return;
        }

        hasDied = true;
        currentHp = 0f;
        RaiseHpChanged();
        OnDied?.Invoke();
    }

    private void RaiseHpChanged()
    {
        OnHpChanged?.Invoke();
    }

    private void RaiseStaminaChanged()
    {
        OnStaminaChanged?.Invoke();
    }
}
