using UnityEngine;

using UnityEngine.Serialization;
using System;
using System.Collections;
public class BowAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera aimCamera;
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerStatus playerStatus;
    [SerializeField] private Transform muzzlePoint;
    [SerializeField] private SimpleObjectPool projectilePool;

    [Header("Aim")]
    [SerializeField] private LayerMask aimMask = ~0;
    [SerializeField] private float fallbackAimDistance = 50f;

    [Header("MuzzlePoint Block Check")]
    [SerializeField] private bool checkMuzzleBlocked = true;
    [SerializeField] private LayerMask muzzleBlockMask = ~0;
    [SerializeField] private float muzzleBlockRadius = 0.1f;

    [Header("Charge")]
    [SerializeField] private float maxChargeTime = 2f;
    [SerializeField] private float minForceMultiplier = 0.35f;
    [SerializeField] private float maxForceMultiplier = 1f;
    [SerializeField] private float chargeStaminaCostPerSecond = 5f;

    [Header("Animation")]
    [SerializeField] private string bowChargingBoolName = "IsBowCharging";
    [SerializeField] private string bowReleaseTriggerName = "BowRelease";
    [SerializeField] private string locomotionStateName = "Locomotion";
    [SerializeField] private float cancelCrossFadeDuration = 0.1f;
    [SerializeField] private float releaseAnimationLockDuration = 0.25f;

    [Header("Charge Crosshair")]
    [SerializeField] private RectTransform chargeCrosshair;
    [SerializeField] private CanvasGroup chargeCrosshairCanvasGroup;
    [SerializeField] private Vector2 maxCrosshairSize = new Vector2(120f, 120f);
    [SerializeField] private Vector2 minCrosshairSize = new Vector2(35f, 35f);

    [Header("Fallback")]
    [SerializeField] private float fallbackProjectileSpeed = 20f;
    [FormerlySerializedAs("fallbackProjectileLifeTime")]
    [SerializeField] private float projectileLifeTime = 10f;

    [Header("Projectile Trail")]
    [SerializeField] private bool useProjectileTrail = true;
    [SerializeField] private float projectileTrailTime = 0.5f;
    [SerializeField] private float projectileTrailStartWidth = 0.08f;
    [SerializeField] private float projectileTrailEndWidth = 0.01f;

    private WeaponRuntime weaponRuntime;
    private SO_WeaponData weaponData;
    private GameObject weaponObject;
    private float chargeTimer;
    private bool isCharging;
    private bool hasPendingShot;
    private float pendingChargeRatio;
    private int bowChargingBoolHash;
    private int bowReleaseTriggerHash;
    private Coroutine releaseEndCoroutine;
    private static Material projectileTrailMaterial;

    public bool IsCharging => isCharging;
    public event Action OnAttackStarted;
    public event Action OnAttackEnded;

    private float ChargeRatio
    {
        get
        {
            if (maxChargeTime <= 0f)
            {
                return 1f;
            }

            return Mathf.Clamp01(chargeTimer / maxChargeTime);
        }
    }

    private Transform ActiveMuzzlePoint
    {
        get
        {
            return muzzlePoint != null
                ? muzzlePoint
                : null;
        }
    }

    private SimpleObjectPool ActiveProjectilePool
    {
        get
        {
            return projectilePool != null
                ? projectilePool
                : SimpleObjectPool.Instance;
        }
    }

    private void Awake()
    {
        if (aimCamera == null)
        {
            aimCamera = Camera.main;
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (playerStatus == null)
        {
            playerStatus = GetComponent<PlayerStatus>();
        }

        bowChargingBoolHash =
            Animator.StringToHash(bowChargingBoolName);

        bowReleaseTriggerHash =
            Animator.StringToHash(bowReleaseTriggerName);

        if (chargeCrosshairCanvasGroup == null &&
            chargeCrosshair != null)
        {
            chargeCrosshairCanvasGroup =
                chargeCrosshair.GetComponent<CanvasGroup>();
        }

        HideChargeCrosshair();
    }

    private void OnDisable()
    {
        bool wasWaitingForReleaseEnd = releaseEndCoroutine != null;

        CancelCharge();

        if (wasWaitingForReleaseEnd)
        {
            StopReleaseEndCoroutine();
            OnAttackEnded?.Invoke();
        }
    }

    public void SetWeapon(
        WeaponRuntime newWeaponRuntime,
        GameObject newWeaponObject = null)
    {
        weaponRuntime = newWeaponRuntime;
        weaponData = newWeaponRuntime != null
            ? newWeaponRuntime.data
            : null;

        weaponObject = newWeaponObject;
        muzzlePoint = FindMuzzlePoint(weaponObject);
    }

    public void ClearWeapon()
    {
        weaponRuntime = null;
        weaponData = null;
        weaponObject = null;
        muzzlePoint = null;
        ClearPendingShot();
        CancelCharge();
    }

    public bool TryAttack()
    {
        BeginCharge();
        return ReleaseChargedShot();
    }

    public bool BeginCharge()
    {
        if (!CanStartAttack())
        {
            return false;
        }

        StopReleaseEndCoroutine();
        chargeTimer = 0f;
        isCharging = true;
        SetBowChargingAnimation(true);
        UpdateChargeCrosshair(0f);
        ShowChargeCrosshair();
        OnAttackStarted?.Invoke();
        return true;
    }

    public void UpdateCharge()
    {
        if (!isCharging)
        {
            return;
        }

        chargeTimer += Time.deltaTime;

        if (!UseChargeStamina())
        {
            CancelCharge();
            return;
        }

        UpdateChargeCrosshair(ChargeRatio);
    }

    public bool ReleaseChargedShot()
    {
        if (!isCharging)
        {
            return false;
        }

        float chargeRatio = ChargeRatio;
        isCharging = false;
        hasPendingShot = true;
        pendingChargeRatio = chargeRatio;
        SetBowChargingAnimation(false);
        TriggerBowReleaseAnimation();
        HideChargeCrosshair();

        return true;
    }

    public void FirePendingProjectileFromAnimationEvent()
    {
        if (!hasPendingShot)
        {
            return;
        }

        float chargeRatio = pendingChargeRatio;
        ClearPendingShot();

        bool fired = Fire(chargeRatio);

        if (fired)
        {
            StartReleaseEndCoroutine();
        }
        else
        {
            OnAttackEnded?.Invoke();
        }
    }

    public void CancelCharge()
    {
        bool wasCharging = isCharging;

        isCharging = false;
        chargeTimer = 0f;
        ClearPendingShot();
        SetBowChargingAnimation(false);
        HideChargeCrosshair();

        if (wasCharging)
        {
            StopReleaseEndCoroutine();
            CrossFadeToLocomotion();
            OnAttackEnded?.Invoke();
        }
    }

    private bool CanStartAttack()
    {
        if (weaponRuntime == null || weaponData == null)
        {
            Debug.LogWarning("[BowAttack] WeaponData is missing.");
            return false;
        }

        if (weaponData.weaponType != WeaponType.Bow)
        {
            return false;
        }

        if (weaponRuntime.IsBroken)
        {
            return false;
        }

        if (weaponData.requiresAmmo && weaponRuntime.currentAmmo <= 0)
        {
            Debug.Log($"Arrow is missing. Required ammo ID: {weaponData.ammoItemId}");
            return false;
        }

        if (aimCamera == null)
        {
            Debug.LogWarning("[BowAttack] AimCamera is missing.");
            return false;
        }

        Transform spawnPoint = ActiveMuzzlePoint;

        if (spawnPoint == null)
        {
            Debug.LogWarning("[BowAttack] MuzzlePoint is missing.");
            return false;
        }

        if (IsMuzzleBlocked(spawnPoint))
        {
            Debug.Log("[BowAttack] Can't fire: muzzle is blocked.");
            return false;
        }

        if (ActiveProjectilePool == null)
        {
            Debug.LogWarning("[BowAttack] ProjectilePool is missing.");
            return false;
        }

        return true;
    }

    private bool Fire(float chargeRatio)
    {
        if (!CanStartAttack())
        {
            return false;
        }

        Transform spawnPoint = ActiveMuzzlePoint;
        Vector3 aimPoint = ResolveAimPoint();
        Vector3 fireDirection = aimPoint - spawnPoint.position;

        if (fireDirection.sqrMagnitude < 0.0001f)
        {
            fireDirection = aimCamera.transform.forward;
        }

        fireDirection.Normalize();

        SimpleObjectPool pool = ActiveProjectilePool;
        GameObject projectile = pool.GetObject();

        if (projectile == null)
        {
            return false;
        }

        projectile.transform.SetPositionAndRotation(
            spawnPoint.position,
            Quaternion.LookRotation(fireDirection));

        IgnoreOwnerCollisions(projectile);

        Rigidbody projectileRigidbody =
            projectile.GetComponent<Rigidbody>();

        if (projectileRigidbody != null)
        {
            projectileRigidbody.linearVelocity = Vector3.zero;
            projectileRigidbody.angularVelocity = Vector3.zero;

            float baseProjectileSpeed = weaponData.projectileSpeed > 0f
                ? weaponData.projectileSpeed
                : fallbackProjectileSpeed;

            float forceMultiplier = Mathf.Lerp(
                minForceMultiplier,
                maxForceMultiplier,
                chargeRatio);

            projectileRigidbody.linearVelocity =
                fireDirection * baseProjectileSpeed * forceMultiplier;
        }

        AttachProjectileTrail(projectile);

        InitProjectileDamage(projectile, fireDirection, pool);

        if (weaponData.requiresAmmo)
        {
            weaponRuntime.ConsumeAmmo();
        }

        weaponRuntime.ReduceDurability(1);

        return true;
    }

    private void AttachProjectileTrail(GameObject projectile)
    {
        if (!useProjectileTrail || projectile == null)
        {
            return;
        }

        TrailRenderer trail =
            projectile.GetComponent<TrailRenderer>();

        if (trail == null)
        {
            trail = projectile.AddComponent<TrailRenderer>();
        }

        trail.enabled = true;
        trail.Clear();
        trail.time = projectileTrailTime;
        trail.startWidth = projectileTrailStartWidth;
        trail.endWidth = projectileTrailEndWidth;
        trail.startColor = Color.yellow;
        trail.endColor = new Color(1f, 1f, 0f, 0f);
        trail.material = GetProjectileTrailMaterial();
    }

    private static Material GetProjectileTrailMaterial()
    {
        if (projectileTrailMaterial != null)
        {
            return projectileTrailMaterial;
        }

        Shader shader = Shader.Find("Sprites/Default");

        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        }

        if (shader == null)
        {
            return null;
        }

        projectileTrailMaterial = new Material(shader);
        projectileTrailMaterial.color = Color.yellow;
        return projectileTrailMaterial;
    }

    private bool UseChargeStamina()
    {
        if (chargeStaminaCostPerSecond <= 0f)
        {
            return true;
        }

        if (playerStatus == null)
        {
            return false;
        }

        float staminaAmount =
            chargeStaminaCostPerSecond * Time.deltaTime;

        return playerStatus.UseStamina(staminaAmount);
    }

    private void SetBowChargingAnimation(bool isBowCharging)
    {
        if (animator == null)
        {
            return;
        }

        animator.SetBool(bowChargingBoolHash, isBowCharging);
    }

    private void TriggerBowReleaseAnimation()
    {
        if (animator == null)
        {
            return;
        }

        animator.ResetTrigger(bowReleaseTriggerHash);
        animator.SetTrigger(bowReleaseTriggerHash);
    }

    private void CrossFadeToLocomotion()
    {
        if (animator == null ||
            !animator.gameObject.activeInHierarchy ||
            string.IsNullOrWhiteSpace(locomotionStateName))
        {
            return;
        }

        animator.CrossFade(locomotionStateName, cancelCrossFadeDuration);
    }

    private void StartReleaseEndCoroutine()
    {
        StopReleaseEndCoroutine();

        if (releaseAnimationLockDuration <= 0f)
        {
            OnAttackEnded?.Invoke();
            return;
        }

        releaseEndCoroutine = StartCoroutine(EndAttackAfterDelay());
    }

    private void StopReleaseEndCoroutine()
    {
        if (releaseEndCoroutine == null)
        {
            return;
        }

        StopCoroutine(releaseEndCoroutine);
        releaseEndCoroutine = null;
    }

    private void ClearPendingShot()
    {
        hasPendingShot = false;
        pendingChargeRatio = 0f;
    }

    private IEnumerator EndAttackAfterDelay()
    {
        yield return new WaitForSeconds(releaseAnimationLockDuration);

        releaseEndCoroutine = null;
        OnAttackEnded?.Invoke();
    }

    private Vector3 ResolveAimPoint()
    {
        float aimDistance = weaponData != null && weaponData.attackRange > 0f
            ? weaponData.attackRange
            : fallbackAimDistance;

        Ray aimRay = aimCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f));

        RaycastHit[] hits = Physics.RaycastAll(
            aimRay,
            aimDistance,
            aimMask,
            QueryTriggerInteraction.Ignore);

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        Transform attackerRoot = transform.root;

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit hit = hits[i];

            if (attackerRoot != null &&
                hit.collider != null &&
                hit.collider.transform.root == attackerRoot)
            {
                continue;
            }

            return hit.point;
        }

        return aimRay.GetPoint(aimDistance);
    }

    private void IgnoreOwnerCollisions(GameObject projectile)
    {
        if (projectile == null)
        {
            return;
        }

        Transform attackerRoot = transform.root;

        if (attackerRoot == null)
        {
            return;
        }

        Collider[] projectileColliders =
            projectile.GetComponentsInChildren<Collider>(true);

        Collider[] ownerColliders =
            attackerRoot.GetComponentsInChildren<Collider>(true);

        for (int i = 0; i < projectileColliders.Length; i++)
        {
            Collider projectileCollider = projectileColliders[i];

            if (projectileCollider == null)
            {
                continue;
            }

            for (int j = 0; j < ownerColliders.Length; j++)
            {
                Collider ownerCollider = ownerColliders[j];

                if (ownerCollider == null ||
                    ownerCollider == projectileCollider)
                {
                    continue;
                }

                Physics.IgnoreCollision(
                    projectileCollider,
                    ownerCollider,
                    true);
            }
        }
    }

    private bool IsMuzzleBlocked(Transform spawnPoint)
    {
        if (!checkMuzzleBlocked)
        {
            return false;
        }

        Collider[] blockedColliders = Physics.OverlapSphere(
            spawnPoint.position,
            muzzleBlockRadius,
            muzzleBlockMask,
            QueryTriggerInteraction.Ignore);

        Transform attackerRoot = transform.root;

        for (int i = 0; i < blockedColliders.Length; i++)
        {
            Collider blockedCollider = blockedColliders[i];

            if (blockedCollider == null)
            {
                continue;
            }

            if (attackerRoot != null &&
                blockedCollider.transform.root == attackerRoot)
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private void InitProjectileDamage(
        GameObject projectile,
        Vector3 fireDirection,
        SimpleObjectPool pool)
    {
        GameObject attacker = transform.root != null
            ? transform.root.gameObject
            : gameObject;

        DamageInfo damageInfo = new DamageInfo
        {
            RawDamage = weaponData.damage,
            Type = DamageType.Ranged,
            Attacker = attacker,
            HitPoint = Vector3.zero,
            HitNormal = -fireDirection,
            KnockbackForce = 0f
        };

        float lifeTime = Mathf.Max(0.1f, projectileLifeTime);

        BowProjectileHit projectileHit =
            projectile.GetComponent<BowProjectileHit>();

        if (projectileHit == null)
        {
            projectileHit = projectile.AddComponent<BowProjectileHit>();
        }

        projectileHit.Init(damageInfo, lifeTime, pool);
    }

    private Transform FindMuzzlePoint(GameObject targetWeaponObject)
    {
        if (targetWeaponObject == null)
        {
            return muzzlePoint;
        }

        Transform foundMuzzlePoint = FindChildByName(
            targetWeaponObject.transform,
            "MuzzlePoint");

        if (foundMuzzlePoint != null)
        {
            return foundMuzzlePoint;
        }

        return null;
    }

    private Transform FindChildByName(Transform root, string childName)
    {
        if (root == null)
        {
            return null;
        }

        if (root.name == childName)
        {
            return root;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            Transform foundChild = FindChildByName(
                root.GetChild(i),
                childName);

            if (foundChild != null)
            {
                return foundChild;
            }
        }

        return null;
    }

    private void ShowChargeCrosshair()
    {
        if (chargeCrosshair != null)
        {
            chargeCrosshair.gameObject.SetActive(true);
        }

        if (chargeCrosshairCanvasGroup != null)
        {
            chargeCrosshairCanvasGroup.alpha = 1f;
        }
    }

    private void HideChargeCrosshair()
    {
        if (chargeCrosshairCanvasGroup != null)
        {
            chargeCrosshairCanvasGroup.alpha = 0f;
        }

        if (chargeCrosshair != null)
        {
            chargeCrosshair.gameObject.SetActive(false);
        }
    }

    private void UpdateChargeCrosshair(float chargeRatio)
    {
        if (chargeCrosshair == null)
        {
            return;
        }

        chargeCrosshair.sizeDelta = Vector2.Lerp(
            maxCrosshairSize,
            minCrosshairSize,
            chargeRatio);
    }

    private void OnDrawGizmosSelected()
    {
        Transform spawnPoint = ActiveMuzzlePoint;

        if (spawnPoint == null)
        {
            return;
        }

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(spawnPoint.position, muzzleBlockRadius);
    }
}

