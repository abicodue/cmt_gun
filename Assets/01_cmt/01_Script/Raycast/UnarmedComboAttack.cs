using System;
using System.Collections.Generic;
using UnityEngine;

public class UnarmedComboAttack : MonoBehaviour
{
    private enum ComboStep
    {
        RightPunch,
        LeftPunch
    }

    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerController3D playerController;
    [SerializeField] private PlayerStatus playerStatus; // [add]
    [SerializeField] private Transform rightPunchPoint; // [change]
    [SerializeField] private Transform leftPunchPoint; // [change]

    [Header("Attack Settings")]
    [SerializeField] private float attackFailSafeDuration = 1.2f;
    [SerializeField] private LayerMask targetLayer;
    [SerializeField] private string rightPunchTriggerName = "PunchRight";
    [SerializeField] private string leftPunchTriggerName = "PunchLeft";

    [Header("Debug")]
    [SerializeField] private bool drawDebugLine = true;
    [SerializeField] private Color gizmoColor = Color.cyan; // [add]
    [SerializeField] private bool showDebug = false;

    private readonly HashSet<IDamageable> hitTargets =
        new HashSet<IDamageable>();

    private GameObject owner;
    private Transform currentPunchPoint; // [change]
    private ComboStep currentComboStep;
    private float attackStartedTime = -999f;
    private bool isAttacking;
    private bool isSweeping;
    private bool hasPreviousPunchPoint; // [change]
    private bool hasQueuedNextAttack;
    private int rightPunchTriggerHash;
    private int leftPunchTriggerHash;

    private Vector3 previousPoint; // [change]

    public event Action OnAttackStarted;
    public event Action OnAttackEnded;

    public bool IsAttacking => isAttacking; // [add]

    private void Awake()
    {
        owner = transform.root.gameObject;
        if (owner.name == "PersistentRoot")
        {
            PlayerController3D controller =
                GetComponentInParent<PlayerController3D>();

            if (controller != null)
            {
                owner = controller.gameObject;
            }
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (playerController == null)
        {
            playerController = GetComponent<PlayerController3D>();
        }

        if (playerStatus == null) // [add]
        {
            playerStatus = GetComponent<PlayerStatus>(); // [add]
        }

        rightPunchTriggerHash =
            Animator.StringToHash(rightPunchTriggerName);

        leftPunchTriggerHash =
            Animator.StringToHash(leftPunchTriggerName);
    }

    private void Update()
    {
        if (isSweeping)
        {
            Sweep();
        }

        if (isAttacking &&
            Time.time >= attackStartedTime + attackFailSafeDuration)
        {
            Debug.LogWarning(
                "[UnarmedComboAttack] EndAttack event was not received. " +
                "Force ending attack.");

            EndAttack();
        }
    }

    public bool TryAttack()
    {
        if (playerController != null && playerController.IsRolling)
        {
            return false;
        }

        if (animator == null)
        {
            Debug.LogWarning("[UnarmedComboAttack] Animator is missing.");
            return false;
        }

        if (isAttacking)
        {
            if (hasQueuedNextAttack)
            {
                return false;
            }

            hasQueuedNextAttack = true;
            return true;
        }

        currentComboStep = ComboStep.RightPunch;
        OnAttackStarted?.Invoke();
        StartComboStep(currentComboStep);
        return true;
    }

    public void BeginSweep()
    {
        if (!isAttacking)
        {
            return;
        }

        if (currentPunchPoint == null)
        {
            return;
        }

        isSweeping = true;
        hasPreviousPunchPoint = true;

        hitTargets.Clear();

        previousPoint = currentPunchPoint.position;

        CheckOverlap(previousPoint);
    }

    public void EndSweep()
    {
        isSweeping = false;
        hasPreviousPunchPoint = false;
    }

    public void EndAttack()
    {
        if (!isAttacking)
        {
            return;
        }

        EndSweep();

        if (hasQueuedNextAttack)
        {
            hasQueuedNextAttack = false;
            currentComboStep = GetNextComboStep(currentComboStep);
            StartComboStep(currentComboStep);
            return;
        }

        isAttacking = false;
        currentComboStep = ComboStep.RightPunch;
        currentPunchPoint = null;
        hitTargets.Clear();

        OnAttackEnded?.Invoke();
    }

    public void CancelAttack()
    {
        if (!isAttacking)
        {
            return;
        }

        EndSweep();

        isAttacking = false;
        hasQueuedNextAttack = false;
        currentComboStep = ComboStep.RightPunch;
        currentPunchPoint = null;
        hitTargets.Clear();

        OnAttackEnded?.Invoke();
    }

    private void StartComboStep(ComboStep comboStep)
    {
        currentPunchPoint = GetPunchPoint(comboStep);

        if (currentPunchPoint == null)
        {
            Debug.LogWarning(
                "[UnarmedComboAttack] Punch point is missing.");

            isAttacking = false;
            hasQueuedNextAttack = false;
            OnAttackEnded?.Invoke();
            return;
        }

        isAttacking = true;
        isSweeping = false;
        hasPreviousPunchPoint = false;

        hitTargets.Clear();

        attackStartedTime = Time.time;

        animator.SetTrigger(GetTriggerHash(comboStep));
    }

    private ComboStep GetNextComboStep(ComboStep comboStep)
    {
        return comboStep == ComboStep.RightPunch
            ? ComboStep.LeftPunch
            : ComboStep.RightPunch;
    }

    private Transform GetPunchPoint(ComboStep comboStep) // [change]
    {
        return comboStep == ComboStep.RightPunch
            ? rightPunchPoint
            : leftPunchPoint;
    }

    private int GetTriggerHash(ComboStep comboStep)
    {
        return comboStep == ComboStep.RightPunch
            ? rightPunchTriggerHash
            : leftPunchTriggerHash;
    }

    private void Sweep()
    {
        if (currentPunchPoint == null)
        {
            return;
        }

        Vector3 currentPoint = currentPunchPoint.position;

        if (!hasPreviousPunchPoint)
        {
            previousPoint = currentPoint;
            hasPreviousPunchPoint = true;
            return;
        }

        CastBetweenPoints(previousPoint, currentPoint);

        previousPoint = currentPoint;
    }

    private void CastBetweenPoints(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        float distance = direction.magnitude;

        if (drawDebugLine)
        {
            Debug.DrawLine(from, to, Color.cyan, 0.1f);
        }

        if (distance <= 0.001f)
        {
            CheckOverlap(to);
            return;
        }

        RaycastHit[] hits = Physics.SphereCastAll(
            from,
            CurrentAttackRadius,
            direction.normalized,
            distance,
            targetLayer,
            QueryTriggerInteraction.Collide);

        if (showDebug)
        {
            Debug.Log(
                $"[UnarmedSweepCast] hits: {hits.Length}, " +
                $"radius: {CurrentAttackRadius}, " +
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
            CurrentAttackRadius,
            targetLayer,
            QueryTriggerInteraction.Collide);

        if (showDebug)
        {
            Debug.Log(
                $"[UnarmedSweepOverlap] colliders: {colliders.Length}, " +
                $"radius: {CurrentAttackRadius}, " +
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
                $"[UnarmedSweep] detected collider: {other.name}, " +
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
            RawDamage = CurrentDamage, // [change]
            Type = DamageType.Melee,
            Attacker = owner,
            HitPoint = hitPoint,
            HitNormal = hitNormal,
            KnockbackForce = 0f
        };

        Debug.Log(
            $"<color=magenta>{owner.name}</color> unarmed hit " +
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

    private void OnDrawGizmos() // [add]
    {
        float radius = GetGizmoAttackRadius(); // [add]

        if (radius <= 0f)
        {
            return;
        }

        Gizmos.color = gizmoColor; // [add]

        DrawPunchPointGizmo(rightPunchPoint, radius); // [add]
        DrawPunchPointGizmo(leftPunchPoint, radius); // [add]
    }

    private void DrawPunchPointGizmo(
        Transform punchPoint,
        float radius) // [add]
    {
        if (punchPoint == null)
        {
            return;
        }

        Gizmos.DrawWireSphere(punchPoint.position, radius); // [add]
    }

    private float GetGizmoAttackRadius() // [add]
    {
        PlayerStatus targetPlayerStatus = playerStatus; // [add]

        if (targetPlayerStatus == null)
        {
            targetPlayerStatus = GetComponent<PlayerStatus>(); // [add]
        }

        return targetPlayerStatus != null
            ? targetPlayerStatus.UnarmedAttackRadius
            : 0f;
    }

    private int CurrentDamage => // [add]
        playerStatus != null ? playerStatus.UnarmedDamage : 0;

    private float CurrentAttackRadius => // [add]
        playerStatus != null ? playerStatus.UnarmedAttackRadius : 0f;
}
