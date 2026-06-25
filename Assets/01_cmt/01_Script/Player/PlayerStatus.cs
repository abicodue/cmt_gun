using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class PlayerStatus : MonoBehaviour, IDamageable
{
    private const float BlockStaminaCostMultiplier = 0.5f; // [add]

    [Header("=== 원본 기본 스탯 데이터 연결 ===")]
    [SerializeField] private SO_PlayerStatData baseStatData;

    [Header("=== 기본 스탯 폴백 값 ===")]
    [FormerlySerializedAs("maxHp")]
    [SerializeField] private float fallbackMaxHp = 100f;
    [SerializeField] private float fallbackMaxStamina = 10f;
    [SerializeField] private float fallbackStaminaRegenRate = 1f;

    [Header("=== 피해 처리 참조 ===")]
    [SerializeField] private PlayerController3D playerController;
    [SerializeField] private PlayerWeaponController playerWeaponController;

    [Header("=== 실시간 현재 값 (가변) ===")]
    [SerializeField] private float currentHp;
    [SerializeField] private float currentStamina;
    [SerializeField] private bool hasDied = false;

    [Header("=== 실시간 버프/음식 추가 수치 (가변) ===")]
    [SerializeField] private float foodHpBonus = 0f;
    [SerializeField] private float foodStaminaBonus = 0f;

    [Header("비전투 체력 회복")] // [add]
    [SerializeField] private float outOfCombatHpRegenDelay = 8f; // [add]
    [SerializeField] private float outOfCombatHpRegenInterval = 3f; // [add]
    [SerializeField] private float outOfCombatHpRegenAmount = 1f; // [add]

    [Header("방어력 관련")]
    [SerializeField] private float fallbackBaseDefense = 0f;
    [SerializeField] private float fallbackBaseBlockDefense = 0f;

    [SerializeField] private float armorDefenseBonus = 0f;
    [SerializeField] private float weaponBlockDefenseBonus = 0f;
    [SerializeField] private float blockDefenseFrontDotThreshold = 0.5f; // [add]
    [SerializeField] private bool isBlocking;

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

    public float BaseDefense =>
        baseStatData != null
            ? baseStatData.baseDefense
            : fallbackBaseDefense;

    public float BaseBlockDefense =>
        baseStatData != null
            ? baseStatData.baseBlockDefense
            : fallbackBaseBlockDefense;

    public int UnarmedDamage => // [add]
        baseStatData != null ? Mathf.Max(0, baseStatData.unarmedDamage) : 0;

    public float UnarmedStaminaCost => // [add]
        baseStatData != null
            ? Mathf.Max(0f, baseStatData.unarmedStaminaCost)
            : 0f;

    public float UnarmedAttackRadius => // [add]
        baseStatData != null
            ? Mathf.Max(0f, baseStatData.unarmedAttackRadius)
            : 0f;

    public float CurrentDefense =>
        BaseDefense +
        armorDefenseBonus +
        (isBlocking ? BaseBlockDefense : 0f) +
        (isBlocking ? GetCurrentBlockDefenseBonus() : 0f); // [change]



    public event Action OnDied;
    public event Action OnHpChanged;
    public event Action OnStaminaChanged;

    private Coroutine hpBuffRoutine;
    private Coroutine staminaBuffRoutine;
    private float staminaRecoveryBlockTimer;
    private float lastCombatTime; // [add]
    private float outOfCombatHpRegenTimer; // [add]

    // [add] 음식 버프가 현재 적용 중인지 외부에서 확인할 수 있게 제공
    public bool HasFoodHpBuff => hpBuffRoutine != null;
    public bool HasFoodStaminaBuff => staminaBuffRoutine != null;

    private void Awake()
    {
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController3D>();
        }

        if (playerWeaponController == null)
        {
            playerWeaponController = GetComponent<PlayerWeaponController>();
        }
    }

    private void Start()
    {
        currentHp = MaxHp;
        currentStamina = MaxStamina;
        hasDied = false;
        NotifyCombatActivity(); // [add]

        RaiseHpChanged();
        RaiseStaminaChanged();
    }

    private void Update()
    {
        if (IsDead)
        {
            return;
        }

        UpdateStaminaRecovery(); // [add]
        UpdateOutOfCombatHpRecovery(); // [add]
    }

    private void UpdateStaminaRecovery() // [add]
    {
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

    private void UpdateOutOfCombatHpRecovery() // [add]
    {
        if (currentHp >= MaxHp)
        {
            outOfCombatHpRegenTimer = 0f; // [add]
            return; // [add]
        }

        if (Time.time < lastCombatTime + outOfCombatHpRegenDelay)
        {
            outOfCombatHpRegenTimer = 0f; // [add]
            return; // [add]
        }

        outOfCombatHpRegenTimer += Time.deltaTime; // [add]

        if (outOfCombatHpRegenTimer < outOfCombatHpRegenInterval)
        {
            return; // [add]
        }

        outOfCombatHpRegenTimer = 0f; // [add]
        RecoverHp(outOfCombatHpRegenAmount); // [add]
    }

    public void NotifyCombatActivity() // [add]
    {
        lastCombatTime = Time.time; // [add]
        outOfCombatHpRegenTimer = 0f; // [add]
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

        NotifyCombatActivity(); // [add]

        bool blockDefenseApplied = CanApplyBlockDefense(info); // [add]

        if (blockDefenseApplied &&
            !TryUseBlockStaminaCost()) // [add]
        {
            blockDefenseApplied = false; // [add]
        }

        float defense = GetEffectiveDefense(blockDefenseApplied); // [change]
        float damageAmount = Mathf.Max(0f, info.RawDamage - defense); // [change]

        currentHp -= damageAmount;
        currentHp = Mathf.Max(currentHp, 0f);
        RaiseHpChanged();

        if (DamageNumberSpawner.Instance != null)
        {
            DamageNumberSpawner.Instance.ShowPlayerDamage(
                transform,
                damageAmount);
        }

        if (currentHp <= 0f)
        {
            Die();
        }
        else if (blockDefenseApplied)
        {
            PlayBlockImpactSound();
        }
        else if (damageAmount > 0f) // [change]
        {
            if (SoundManager.Instance != null) // [add]
            {
                SoundManager.Instance.PlaySFXAtPoint(
                    ResourcePaths.Sounds.PlayerHurt,
                    transform.position,
                    1f,
                    UnityEngine.Random.Range(0.95f, 1.05f));
            }

            if (playerController != null) // [add]
            {
                playerController.PlayHitReact(); // [add]
            }
        }

        return damageAmount;
    }

    private void PlayBlockImpactSound()
    {
        if (SoundManager.Instance == null)
        {
            return;
        }

        string soundPath =
            GetBlockImpactSoundPath();

        SoundManager.Instance.PlaySFXAtPoint(
            soundPath,
            transform.position,
            1f,
            UnityEngine.Random.Range(1.05f, 1.15f));
    }

    private string GetBlockImpactSoundPath()
    {
        if (playerWeaponController == null ||
            !playerWeaponController.TryGetCurrentBlockWeaponType(
                out WeaponType weaponType))
        {
            return ResourcePaths.Sounds.PunchHit;
        }

        if (weaponType == WeaponType.Shield)
        {
            return ResourcePaths.Sounds.ShieldImpact;
        }

        if (weaponType == WeaponType.OneHandSword ||
            weaponType == WeaponType.TwoHandedSword)
        {
            return ResourcePaths.Sounds.SwordBlock;
        }

        return ResourcePaths.Sounds.PunchHit;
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

    public void SetArmorDefenseBonus(float value)
    {
        armorDefenseBonus = Mathf.Max(0f, value);
    }

    public void SetBlockDefenseState(bool isBlocking, float blockDefenseBonus) // [change]
    {
        this.isBlocking = isBlocking;
        weaponBlockDefenseBonus = isBlocking
            ? Mathf.Max(0f, blockDefenseBonus)
            : 0f;
    }

    private float GetEffectiveDefense(bool blockDefenseApplied) // [change]
    {
        float defense = BaseDefense + armorDefenseBonus;

        if (blockDefenseApplied) // [change]
        {
            defense += BaseBlockDefense + GetCurrentBlockDefenseBonus(); // [change]
        }

        return defense;
    }

    private float GetCurrentBlockDefenseBonus() // [add]
    {
        if (playerWeaponController == null)
        {
            return weaponBlockDefenseBonus; // [add]
        }

        return playerWeaponController.GetCurrentBlockDefenseBonus(); // [add]
    }

    private bool CanApplyBlockDefense(DamageInfo info) // [add]
    {
        if (!isBlocking)
        {
            return false;
        }

        Vector3 attackDirection = GetAttackDirection(info);

        if (attackDirection.sqrMagnitude < 0.0001f)
        {
            return true;
        }

        Vector3 blockForward = playerController != null
            ? playerController.GetBlockDefenseForward()
            : transform.forward;

        blockForward.y = 0f;

        if (blockForward.sqrMagnitude < 0.0001f)
        {
            return true;
        }

        attackDirection.y = 0f;

        if (attackDirection.sqrMagnitude < 0.0001f)
        {
            return true;
        }

        blockForward.Normalize();
        attackDirection.Normalize();

        float dot = Vector3.Dot(blockForward, attackDirection);
        return dot >= blockDefenseFrontDotThreshold;
    }

    private bool TryUseBlockStaminaCost() // [add]
    {
        if (playerWeaponController == null)
        {
            return true; // [add]
        }

        return playerWeaponController.TryUseCurrentBlockStamina(
            BlockStaminaCostMultiplier); // [add]
    }

    private Vector3 GetAttackDirection(DamageInfo info) // [add]
    {
        return info.Attacker != null
            ? info.Attacker.transform.position - transform.position // [change]
            : Vector3.zero; // [change]
    }

    public void ResetToFullStatus()
    {
        hasDied = false; // [add]
        currentHp = MaxHp; // [add]
        currentStamina = MaxStamina; // [add]
        staminaRecoveryBlockTimer = 0f; // [add]
        NotifyCombatActivity(); // [add]

        RaiseHpChanged(); // [add]
        RaiseStaminaChanged(); // [add]
    }

    public void RestoreSavedStatus( // [add]
        float savedHp,
        float savedStamina)
    {
        hasDied = false; // [add]
        currentHp = Mathf.Clamp(savedHp, 1f, MaxHp); // [add]
        currentStamina = Mathf.Clamp(savedStamina, 0f, MaxStamina); // [add]
        staminaRecoveryBlockTimer = 0f; // [add]
        NotifyCombatActivity(); // [add]

        RaiseHpChanged(); // [add]
        RaiseStaminaChanged(); // [add]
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

        if (SoundManager.Instance != null) // [add]
        {
            SoundManager.Instance.PlaySFXAtPoint(
                ResourcePaths.Sounds.PlayerDeath,
                transform.position); // [add]
        }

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
