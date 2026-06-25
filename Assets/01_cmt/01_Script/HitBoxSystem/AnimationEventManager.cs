using UnityEngine;

public class AnimationEventManager : MonoBehaviour
{
    [SerializeField] private MeleeSweepAttack meleeSweepAttack;
    [SerializeField] private UnarmedComboAttack unarmedComboAttack; // [add]
    [SerializeField] private BowAttack bowAttack;
    [SerializeField] private PlayerController3D playerController; // [add]

    [SerializeField] private bool showDebug = false;
    [SerializeField] private float footstepDuplicateBlockTime = 0.12f;

    private float lastFootstepTime = -999f;

    private void PlayRandomSFXAtSelf(
        string[] resourcePaths,
        float volumeMultiplier = 1f,
        float minPitch = 1f,
        float maxPitch = 1f) // [add]
    {
        if (SoundManager.Instance == null ||
            resourcePaths == null ||
            resourcePaths.Length == 0)
        {
            return;
        }

        string resourcePath =
            resourcePaths[Random.Range(0, resourcePaths.Length)];

        SoundManager.Instance.PlaySFXAtPoint(
            resourcePath,
            transform.position,
            volumeMultiplier,
            Random.Range(minPitch, maxPitch));
    }

    private void PlaySFXAtSelf(
        string resourcePath,
        float volumeMultiplier = 1f,
        float minPitch = 1f,
        float maxPitch = 1f) // [add]
    {
        if (SoundManager.Instance == null)
        {
            return;
        }

        SoundManager.Instance.PlaySFXAtPoint(
            resourcePath,
            transform.position,
            volumeMultiplier,
            Random.Range(minPitch, maxPitch));
    }

    private string GetMeleeSwingSoundPath() // [add]
    {
        if (meleeSweepAttack == null ||
            !meleeSweepAttack.TryGetCurrentWeaponType(out WeaponType weaponType))
        {
            return ResourcePaths.Sounds.OneHandSwordSwing;
        }

        if (weaponType == WeaponType.TwoHandedSword)
        {
            return ResourcePaths.Sounds.TwoHandSwordSwing;
        }

        return ResourcePaths.Sounds.OneHandSwordSwing;
    }

    private string GetFootstepSoundPath() // [add]
    {
        if (playerController != null &&
            playerController.CurrentFootstepSurfaceType == FootstepSurfaceType.Earth)
        {
            return ResourcePaths.Sounds.FootstepEarth;
        }

        return ResourcePaths.Sounds.FootstepGrass;
    }

    private void Awake()
    {
        if (meleeSweepAttack == null)
        {
            meleeSweepAttack = GetComponentInParent<MeleeSweepAttack>();
        }

        if (bowAttack == null)
        {
            bowAttack = GetComponentInParent<BowAttack>();
        }

        if (unarmedComboAttack == null) // [add]
        {
            unarmedComboAttack = GetComponentInParent<UnarmedComboAttack>(); // [add]
        }

        if (playerController == null) // [add]
        {
            playerController = GetComponentInParent<PlayerController3D>(); // [add]
        }
    }

    public void EnableSweep()
    {
        if (showDebug)
        {
            Debug.Log("[AnimationEventManager] EnableSweep");
        }

        bool isTwoHandedSword =
            meleeSweepAttack != null &&
            meleeSweepAttack.TryGetCurrentWeaponType(out WeaponType weaponType) &&
            weaponType == WeaponType.TwoHandedSword;

        PlaySFXAtSelf(
            GetMeleeSwingSoundPath(),
            1f,
            isTwoHandedSword ? 1.75f : 0.95f,
            isTwoHandedSword ? 3.00f : 3.00f);

        if (meleeSweepAttack != null)
        {
            meleeSweepAttack.BeginSweep();
        }
    }

    public void EndSweep()
    {
        if (showDebug)
        {
            Debug.Log("[AnimationEventManager] EndSweep");
        }

        if (meleeSweepAttack != null)
        {
            meleeSweepAttack.EndSweep();
        }
    }

    public void EndAttack()
    {
        if (showDebug)
        {
            Debug.Log("[AnimationEventManager] EndAttack");
        }

        if (meleeSweepAttack != null)
        {
            meleeSweepAttack.EndAttack();
        }
    }

    public void EndBowAttack()
    {
        if (showDebug)
        {
            Debug.Log("[AnimationEventManager] EndBowAttack"); // [change]
        }

        if (bowAttack != null)
        {
            bowAttack.EndReleaseAnimation(); // [change]
        }
    }

    public void EnableUnarmedSweep() // [add]
    {
        if (showDebug)
        {
            Debug.Log("[AnimationEventManager] EnableUnarmedSweep");
        }

        PlaySFXAtSelf(
            ResourcePaths.Sounds.UnarmedSwing,
            0.85f,
            1.05f,
            1.15f); // [change]

        if (unarmedComboAttack != null)
        {
            unarmedComboAttack.BeginSweep();
        }
    }

    public void EndUnarmedSweep() // [add]
    {
        if (showDebug)
        {
            Debug.Log("[AnimationEventManager] EndUnarmedSweep");
        }

        if (unarmedComboAttack != null)
        {
            unarmedComboAttack.EndSweep();
        }
    }

    public void EndUnarmedAttack() // [add]
    {
        if (showDebug)
        {
            Debug.Log("[AnimationEventManager] EndUnarmedAttack");
        }

        if (unarmedComboAttack != null)
        {
            unarmedComboAttack.EndAttack();
        }
    }

    public void EndHitReact() // [add]
    {
        if (showDebug)
        {
            Debug.Log("[AnimationEventManager] EndHitReact"); // [add]
        }

        if (playerController != null) // [add]
        {
            playerController.EndHitReact(); // [add]
        }
    }

    public void PlayFootstep() // [add]
    {
        if (playerController != null &&
            !playerController.CanPlayFootstepSound) // [add]
        {
            return; // [add]
        }

        if (Time.time < lastFootstepTime + footstepDuplicateBlockTime)
        {
            return;
        }

        lastFootstepTime = Time.time;

        PlaySFXAtSelf(
            GetFootstepSoundPath(),
            0.75f,
            0.95f,
            1.05f);
    }
}
