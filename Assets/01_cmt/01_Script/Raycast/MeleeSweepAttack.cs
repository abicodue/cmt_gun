using System;
using System.Collections.Generic;
using UnityEngine;

public class MeleeSweepAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerController3D playerController;
    [SerializeField] private MeleeSweepSource sweepSource;

    [Header("Weapon")]
    [SerializeField] private SO_WeaponData weaponData;

    [Header("Fallback Attack Settings")]
    [SerializeField] private int fallbackDamage = 10;
    [SerializeField] private float attackFailSafeDuration = 2f;
    [SerializeField] private LayerMask targetLayer;
    [SerializeField] private string attackTriggerName = "MeleeAttack";
    [SerializeField] private string[] oneHandSwordComboTriggerNames = // [add]
    {
        "OneHandSwordAttack1",
        "OneHandSwordAttack2",
        "OneHandSwordAttack3"
    };
    [SerializeField] private string[] twoHandSwordComboTriggerNames = // [add]
    {
        "TwoHandSwordAttack1",
        "TwoHandSwordAttack2",
        "TwoHandSwordAttack3"
    };

    [Header("Debug")]
    [SerializeField] private bool drawDebugLine = true;
    [SerializeField] private bool showDebug = false;

    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();

    private WeaponRuntime weaponRunTime;

    private GameObject owner;
    private float attackStartedTime = -999f;
    private bool isAttacking;
    private bool isSweeping;
    private bool hasPreviousSweepPoint;
    private bool hasQueuedNextAttack; // [add]
    private int currentComboIndex; // [add]
    private int attackTriggerHash;

    private Vector3 previousStart;
    private Vector3 previousEnd;

    public event Action OnAttackStarted;
    public event Action OnAttackEnded;

    public bool IsAttacking => isAttacking; // [add]

    public bool TryGetCurrentWeaponType(out WeaponType weaponType) // [add]
    {
        if (weaponData == null)
        {
            weaponType = default;
            return false;
        }

        weaponType = weaponData.weaponType;
        return true;
    }

    private int CurrentDamage
    {
        get
        {
            if (weaponData != null)
            {
                return Mathf.Max(0, weaponData.damage);
            }

            return Mathf.Max(0, fallbackDamage);
        }
    }

    private void Awake()
    {
        owner = transform.root.gameObject;
        if (owner.name == "PersistentRoot")
        {
            var pc = GetComponentInParent<PlayerController3D>();
            if (pc != null) owner = pc.gameObject;
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (playerController == null)
        {
            playerController = GetComponent<PlayerController3D>();
        }

        if (sweepSource == null)
        {
            sweepSource = GetComponentInChildren<MeleeSweepSource>();
        }

        attackTriggerHash = Animator.StringToHash(attackTriggerName);
    }

    private void Update()
    {
        if (isSweeping)
        {
            Sweep();
        }

        if (isAttacking && Time.time >= attackStartedTime + attackFailSafeDuration)
        {
            Debug.LogWarning(
                "[MeleeSweepAttack] EndAttack event was not received. Force ending attack.");

            EndAttack();
        }
    }

    public void SetWeapon(
        WeaponRuntime newWeaponRunTime,
        MeleeSweepSource newSweepSource)
    {
        CancelAttack(); // [change]

        weaponRunTime = newWeaponRunTime;
        weaponData = newWeaponRunTime != null
            ? newWeaponRunTime.data
            : null;

        if (newSweepSource != null)
        {
            sweepSource = newSweepSource;
        }

        hitTargets.Clear();
        ResetComboState(); // [add]
    }

    public void SetWeapon(
        SO_WeaponData newWeaponData,
        MeleeSweepSource newSweepSource)
    {
        CancelAttack(); // [change]

        weaponRunTime = null;
        weaponData = newWeaponData;

        if (newSweepSource != null)
        {
            sweepSource = newSweepSource;
        }

        hitTargets.Clear();
        ResetComboState(); // [add]
    }

    public void ClearWeapon()
    {
        CancelAttack(); // [change]

        weaponRunTime = null;
        weaponData = null;
        hitTargets.Clear();
        ResetComboState(); // [add]
    }

    public bool TryAttack()
    {
        if (playerController != null && playerController.IsRolling)
        {
            return false;
        }

        if (animator == null)
        {
            Debug.LogWarning("[MeleeSweepAttack] Animator is missing.");
            return false;
        }

        if (weaponData == null)
        {
            Debug.LogWarning("[MeleeSweepAttack] WeaponData is missing.");
            return false;
        }

        if (!weaponData.isMelee)
        {
            return false;
        }

        if (weaponData.isShield)
        {
            return false;
        }

        if (weaponRunTime != null && weaponRunTime.IsBroken)
        {
            return false;
        }

        if (sweepSource == null || !sweepSource.IsValid)
        {
            Debug.LogWarning("[MeleeSweepAttack] MeleeSweepSource is missing or invalid.");
            return false;
        }

        if (isAttacking)
        {
            if (hasQueuedNextAttack) // [add]
            {
                return false; // [add]
            }

            hasQueuedNextAttack = true; // [add]
            return true; // [add]
        }

        OnAttackStarted?.Invoke();

        currentComboIndex = 0; // [add]
        StartComboStep(currentComboIndex); // [add]

        return true; // [add]
    }

    private void StartComboStep(int comboIndex) // [add]
    {
        if (animator == null)
        {
            return;
        }

        int triggerHash = GetComboTriggerHash(comboIndex); // [add]

        animator.SetTrigger(triggerHash); // [change]

        isAttacking = true;
        isSweeping = false;
        hasPreviousSweepPoint = false;

        hitTargets.Clear();

        attackStartedTime = Time.time;

        if (weaponRunTime != null)
        {
            weaponRunTime.ReduceDurability(1);
        }
    }

    public void BeginSweep()
    {
        if (!isAttacking)
        {
            return;
        }

        if (sweepSource == null || !sweepSource.IsValid)
        {
            return;
        }

        isSweeping = true;
        hasPreviousSweepPoint = true;

        hitTargets.Clear();

        previousStart = sweepSource.SweepStart.position;
        previousEnd = sweepSource.SweepEnd.position;

        CheckOverlap(previousStart);
        CheckOverlap(previousEnd);
    }

    public void EndSweep()
    {
        isSweeping = false;
        hasPreviousSweepPoint = false;
    }

    public void EndAttack()
    {
        if (!isAttacking)
        {
            return;
        }

        EndSweep();

        if (hasQueuedNextAttack) // [add]
        {
            hasQueuedNextAttack = false; // [add]
            currentComboIndex = GetNextComboIndex(); // [add]
            StartComboStep(currentComboIndex); // [add]
            return; // [add]
        }

        isAttacking = false;
        hitTargets.Clear();
        ResetComboState(); // [add]

        OnAttackEnded?.Invoke();
    }

    public void CancelAttack() // [add]
    {
        if (!isAttacking)
        {
            ResetComboState(); // [add]
            return;
        }

        EndSweep();

        isAttacking = false;
        hitTargets.Clear();
        ResetComboState(); // [add]

        OnAttackEnded?.Invoke();
    }

    private int GetNextComboIndex() // [add]
    {
        string[] comboTriggerNames = CurrentComboTriggerNames; // [add]

        if (comboTriggerNames == null || comboTriggerNames.Length == 0)
        {
            return 0;
        }

        return (currentComboIndex + 1) % comboTriggerNames.Length; // [add]
    }

    private int GetComboTriggerHash(int comboIndex) // [add]
    {
        string triggerName = GetComboTriggerName(comboIndex); // [add]

        if (string.IsNullOrWhiteSpace(triggerName))
        {
            return attackTriggerHash;
        }

        return Animator.StringToHash(triggerName); // [add]
    }

    private string GetComboTriggerName(int comboIndex) // [add]
    {
        string[] comboTriggerNames = CurrentComboTriggerNames; // [add]

        if (comboTriggerNames == null ||
            comboTriggerNames.Length == 0)
        {
            return attackTriggerName; // [add]
        }

        int safeIndex = Mathf.Clamp(
            comboIndex,
            0,
            comboTriggerNames.Length - 1); // [add]

        return comboTriggerNames[safeIndex]; // [add]
    }

    private string[] CurrentComboTriggerNames // [add]
    {
        get
        {
            if (weaponData != null &&
                weaponData.meleeComboTriggerNames != null &&
                weaponData.meleeComboTriggerNames.Length > 0)
            {
                return weaponData.meleeComboTriggerNames; // [add]
            }

            if (weaponData == null)
            {
                return null;
            }

            if (weaponData.weaponType == WeaponType.OneHandSword)
            {
                return oneHandSwordComboTriggerNames; // [add]
            }

            if (weaponData.weaponType == WeaponType.TwoHandedSword)
            {
                return twoHandSwordComboTriggerNames; // [add]
            }

            return null;
        }
    }

    private void ResetComboState() // [add]
    {
        hasQueuedNextAttack = false; // [add]
        currentComboIndex = 0; // [add]
    }

    private void Sweep()
    {
        if (sweepSource == null || !sweepSource.IsValid)
        {
            return;
        }

        Vector3 currentStart = sweepSource.SweepStart.position;
        Vector3 currentEnd = sweepSource.SweepEnd.position;

        if (!hasPreviousSweepPoint)
        {
            previousStart = currentStart;
            previousEnd = currentEnd;
            hasPreviousSweepPoint = true;
            return;
        }

        int sampleCount = sweepSource.SampleCount;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (sampleCount - 1f);

            Vector3 previousPoint = Vector3.Lerp(
                previousStart,
                previousEnd,
                t);

            Vector3 currentPoint = Vector3.Lerp(
                currentStart,
                currentEnd,
                t);

            CastBetweenPoints(previousPoint, currentPoint);
        }

        previousStart = currentStart;
        previousEnd = currentEnd;
    }

    private void CastBetweenPoints(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        float distance = direction.magnitude;

        if (drawDebugLine)
        {
            Debug.DrawLine(from, to, Color.red, 0.1f);
        }

        if (distance <= 0.001f)
        {
            CheckOverlap(to);
            return;
        }

        RaycastHit[] hits = Physics.SphereCastAll(
            from,
            sweepSource.SweepRadius,
            direction.normalized,
            distance,
            targetLayer,
            QueryTriggerInteraction.Collide);

        if (showDebug)
        {
            Debug.Log(
                $"[SweepCast] hits: {hits.Length}, " +
                $"radius: {sweepSource.SweepRadius}, " +
                $"distance: {distance}, " +
                $"targetLayer: {targetLayer.value}");
        }

        for (int i = 0; i < hits.Length; i++)
        {
            ApplyHit(hits[i].collider);
        }
    }

    private void CheckOverlap(Vector3 point)
    {
        Collider[] colliders = Physics.OverlapSphere(
            point,
            sweepSource.SweepRadius,
            targetLayer,
            QueryTriggerInteraction.Collide);

        if (showDebug)
        {
            Debug.Log(
                $"[SweepOverlap] colliders: {colliders.Length}, " +
                $"radius: {sweepSource.SweepRadius}, " +
                $"targetLayer: {targetLayer.value}");
        }

        for (int i = 0; i < colliders.Length; i++)
        {
            ApplyHit(colliders[i]);
        }
    }

    private void ApplyHit(Collider other)
    {
        if (other == null)
        {
            return;
        }

        if (showDebug)
        {
            Debug.Log(
                $"[Sweep] detected collider: {other.name}, " +
                $"layer: {LayerMask.LayerToName(other.gameObject.layer)}");
        }

        if (owner != null && other.transform.root == owner.transform.root)
        {
            return;
        }

        IDamageable damageable =
            other.GetComponentInParent<IDamageable>();

        if (damageable == null)
        {
            return;
        }

        if (hitTargets.Contains(damageable))
        {
            return;
        }

        hitTargets.Add(damageable);

        Vector3 hitPoint = other.ClosestPoint(transform.position);
        Vector3 hitNormal = owner != null
            ? (hitPoint - owner.transform.position).normalized
            : Vector3.zero;

        DamageInfo damageInfo = new DamageInfo
        {
            RawDamage = CurrentDamage,
            Type = DamageType.Melee,
            Attacker = owner,
            HitPoint = hitPoint,
            HitNormal = hitNormal,
            KnockbackForce = 0f
        };

        Debug.Log(
            $"<color=magenta>{owner.name}</color> sweep hit " +
            $"<color=cyan>{other.name}</color> " +
            $"<color=white>{CurrentDamage}</color>");

        float damageAmount = damageable.TakeDamage(damageInfo);

        if (DamageNumberSpawner.Instance != null)
        {
            DamageNumberSpawner.Instance.ShowEnemyDamage(
                damageable,
                other,
                damageAmount);
        }
    }
}
