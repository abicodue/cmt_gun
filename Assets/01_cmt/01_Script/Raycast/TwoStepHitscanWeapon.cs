using UnityEngine;
using UnityEngine.InputSystem;

public class TwoStepHitscanWeapon : MonoBehaviour
{
    [SerializeField]
    private Camera aimCamera;
    [SerializeField]
    private LayerMask aimMask;
    [SerializeField]
    private LayerMask shotMask;
    [SerializeField]
    private LayerMask muzzleBlockMask;
    [SerializeField]
    private float muzzleBlockRadius = 0.5f;
    [SerializeField]
    private Transform muzzle;
    [SerializeField]
    private float shotRadius;
    [SerializeField]
    private TPS_TwoStepHit tpsHitPrefab;
    [SerializeField]
    private SimpleObjectPool bulletPool;
    [SerializeField]
    private SO_WeaponData weaponData; // [변경]

    private WeaponRuntime weaponRunTime;

    private bool checkMuzzleBlocked = true;

    private PlayerInput pi;
    private InputAction fire;

    private float CurrentRange
    {
        get
        {
            return weaponData != null
                ? Mathf.Max(0f, weaponData.attackRange)
                : 0f;
        }
    }

    private float CurrentBulletSpeed
    {
        get
        {
            return weaponData != null
                ? Mathf.Max(0.01f, weaponData.projectileSpeed)
                : 0.01f;
        }
    }

    private float CurrentBulletLifeTime
    {
        get
        {
            return CurrentRange / CurrentBulletSpeed;
        }
    }

    private void Awake()
    {
        if (aimCamera == null)
        {
            aimCamera = Camera.main;
        }

        pi = GetComponentInParent<PlayerInput>();
        fire = pi.actions.FindAction("Fire", true);

    }

    private void OnEnable()
    {
        fire.performed += Fire;
    }

    private void OnDisable()
    {
        fire.performed -= Fire;
    }


    private void DrawDebugRays(AimResult aim, ShotResult shot)
    {
        float aimDistance = aim.didHit ? aim.hit.distance : CurrentRange; // [변경]

        Debug.DrawRay(aim.ray.origin, aim.ray.direction * aimDistance, Color.cyan, 0.5f);

        float shotDistance = shot.didHit ? shot.hit.distance : shot.distance;

        Debug.DrawRay(shot.origin, shot.direction * shotDistance, shot.didHit ? Color.red : Color.yellow, 0.5f);
    }

    private void OnDrawGizmosSelected()
    {
        if (muzzle != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(muzzle.position, muzzleBlockRadius);
        }
    }

    private AimResult ResolveAimPoint()
    {
        Ray aimRay = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        AimResult result = new AimResult
        {
            ray = aimRay,
            didHit = false,
            point = aimRay.GetPoint(CurrentRange) // [변경]
        };

        if (Physics.Raycast(aimRay, out RaycastHit hit, CurrentRange, aimMask, QueryTriggerInteraction.Ignore)) // [변경]
        {
            result.didHit = true;
            result.hit = hit;
            result.point = hit.point;
        }

        return result;
    }

    private ShotResult FireFromMuzzle(AimResult aimResult)
    {
        Vector3 toAimPoint = aimResult.point - muzzle.position;

        if (toAimPoint.sqrMagnitude < 0.0001f)
        {
            toAimPoint = aimCamera.transform.forward;
        }

        Vector3 shotDirection = toAimPoint.normalized;
        float distanceToAimPoint = toAimPoint.magnitude;

        float castDistance = aimResult.didHit ? Mathf.Min(CurrentRange, distanceToAimPoint + 0.05f) : CurrentRange; // [변경]

        ShotResult result = new ShotResult
        {
            origin = muzzle.position,
            direction = shotDirection,
            distance = castDistance,
            didHit = false
        };

        if (CastShot(muzzle.position, shotDirection, castDistance, out RaycastHit shotHit))
        {
            result.didHit = true;
            result.hit = shotHit;
        }

        return result;

    }

    private bool CastShot(Vector3 origin, Vector3 direction, float distance, out RaycastHit hit)
    {
        if (shotRadius > 0f)
        {
            return Physics.SphereCast(origin, shotRadius, direction, out hit, distance, shotMask, QueryTriggerInteraction.Ignore);
        }

        return Physics.Raycast(origin, direction, out hit, distance, shotMask, QueryTriggerInteraction.Ignore);
    }

    private bool IsMuzzleBlocked()
    {
        if (checkMuzzleBlocked == false)
        {
            return false;
        }

        return Physics.CheckSphere(muzzle.position, muzzleBlockRadius, muzzleBlockMask, QueryTriggerInteraction.Ignore);
    }

    private void LogAimAndShot(AimResult aimResult, ShotResult shotResult)
    {
        string aimName = aimResult.didHit && aimResult.hit.collider != null
            ? aimResult.hit.collider.name
            : "Null";

        string shotName = shotResult.didHit && shotResult.hit.collider != null
            ? shotResult.hit.collider.name
            : "Null";

        Debug.Log($"Camera Aim : {aimName} / Shot Aim : {shotName}");
    }

    public void Fire(InputAction.CallbackContext _)
    {
        if (weaponData == null) // [추가]
        {
            Debug.LogWarning("[TwoStepHitscanWeapon] WeaponData is missing.");
            return;
        }

        if (weaponData.isMelee || weaponData.isShield) // [추가]
        {
            return;
        }

        if (weaponRunTime != null && weaponRunTime.IsBroken) // [추가]
        {
            return;
        }

        if (aimCamera == null || muzzle == null)
        {
            Debug.LogWarning("Aim Camera or Muzzle is missing");
            return;
        }

        if (IsMuzzleBlocked())
        {
            Debug.Log("Can't Fire: Gun is too close to Obstacles");
            return;
        }

        AimResult aimResult = ResolveAimPoint();
        ShotResult shotResult = FireFromMuzzle(aimResult);

        DrawDebugRays(aimResult, shotResult);

        // 즉시타격 방식 != 오브젝트풀링 X
        /*
        if (shotResult.didHit && tpsHitPrefab != null)
        {
            tpsHitPrefab.HandleHit(shotResult.hit, aimResult);
        }
        */

        LogAimAndShot(aimResult, shotResult);

        if (bulletPool == null)
        {
            Debug.LogWarning("Bullet Pool is missing");
            return;
        }

        GameObject newBullet = bulletPool.GetObject();

        if (newBullet == null)
        {
            return;
        }

        newBullet.transform.SetPositionAndRotation(muzzle.position, Quaternion.LookRotation(shotResult.direction));

        TPS_TwoStepHit bullet = newBullet.GetComponent<TPS_TwoStepHit>();

        if (bullet != null)
        {
            GameObject attacker = pi != null
                ? pi.gameObject
                : transform.root.gameObject; // [수정]

            if (attacker != null && attacker.name == "PersistentRoot")
            {
                var pc = GetComponentInParent<PlayerController3D>();
                if (pc != null) attacker = pc.gameObject;
            }

            DamageInfo damageInfo = new DamageInfo // [추가]
            {
                RawDamage = weaponData.damage,
                Type = DamageType.Ranged,
                Attacker = attacker,
                HitPoint = Vector3.zero,
                HitNormal = Vector3.zero,
                KnockbackForce = 0f
            };

            bullet.Init(
                bulletPool,
                shotResult.direction,
                CurrentBulletSpeed,
                CurrentBulletLifeTime,
                damageInfo); // [변경]
        }

    }

    public void SetWeapon(WeaponRuntime newWeaponRunTime)
    {
        weaponRunTime = newWeaponRunTime;
        weaponData = newWeaponRunTime != null
            ? newWeaponRunTime.data
            : null;
    }

    public void ClearWeapon()
    {
        weaponRunTime = null;
        weaponData = null;
    }

}
