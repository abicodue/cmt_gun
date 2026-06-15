using UnityEngine;

public class PlayerWeaponController : MonoBehaviour
{
    [System.Serializable]
    private class WeaponObjectEntry
    {
        public SO_WeaponData weaponData;
        public GameObject weaponObject;
    }

    [Header("Input Reference")]
    [SerializeField] private PlayerInputReader inputReader;

    [Header("Player Status Reference")]
    [SerializeField] private PlayerStatus playerStatus;

    [Header("Attack References")]
    [SerializeField] private MeleeSweepAttack meleeSweepAttack;
    [SerializeField] private BowAttack bowAttack;

    [Header("Equipped Weapon Objects")]
    [SerializeField] private Transform weaponSocket;
    [SerializeField] private WeaponObjectEntry[] weaponObjects;
    [SerializeField] private bool equipActiveWeaponOnStart = true;

    private WeaponRuntime currentWeapon;
    private GameObject currentWeaponObject;
    private float nextAttackTime;
    private bool wasBlockHeld;

    private static string GetWeaponLabel(SO_WeaponData weaponData)
    {
        if (weaponData == null) return "(null)";
        return string.IsNullOrWhiteSpace(weaponData.itemName)
            ? weaponData.name
            : weaponData.itemName;
    }

    private void Awake()
    {
        if (inputReader == null)
        {
            inputReader = GetComponent<PlayerInputReader>();
        }

        if (playerStatus == null)
        {
            playerStatus = GetComponent<PlayerStatus>();
        }

        if (meleeSweepAttack == null)
        {
            meleeSweepAttack = GetComponent<MeleeSweepAttack>();
        }

        if (bowAttack == null)
        {
            bowAttack = GetComponent<BowAttack>();
        }

        if (weaponSocket == null)
        {
            weaponSocket = FindChildByName(transform, "WeaponSocket");
        }
    }

    private void Start()
    {
        if (playerStatus == null)
        {
            Debug.LogWarning("PlayerWeaponController: PlayerStatus is missing.");
        }

        if (equipActiveWeaponOnStart && currentWeapon == null)
        {
            EquipActiveWeaponObject();
        }
    }

    private void Update()
    {
        if (inputReader == null)
        {
            return;
        }

        if (IsCurrentWeaponBow())
        {
            UpdateBowAttackInput();
        }
        else if (inputReader.AttackPressedThisFrame)
        {
            TryAttack();
        }

        bool blockHeld = inputReader.BlockHeld;

        if (blockHeld != wasBlockHeld)
        {
            SetBlockState(blockHeld);
            wasBlockHeld = blockHeld;
        }
    }

    /// <summary>
    /// Equip a weapon selected from inventory.
    /// </summary>
    public void EquipWeapon(SO_WeaponData weaponData)
    {
        if (weaponData == null)
        {
            ClearWeapon();
            return;
        }

        EquipWeapon(new WeaponRuntime(weaponData));
    }

    /// <summary>
    /// Equip a weapon runtime when inventory keeps mutable weapon state.
    /// </summary>
    public void EquipWeapon(WeaponRuntime weaponRuntime)
    {
        if (weaponRuntime == null || weaponRuntime.data == null)
        {
            ClearWeapon();
            return;
        }

        currentWeapon = weaponRuntime;
        nextAttackTime = 0f;
        currentWeapon.isBlocking = false;

        GameObject weaponObject = ActivateWeaponObject(currentWeapon.data);
        ApplyWeaponToAttackHandlers(weaponObject);

        Debug.Log(
            $"[Weapon Equip] {GetWeaponLabel(currentWeapon.data)} " +
            $"(Type: {currentWeapon.data.weaponType})");
    }

    public void ClearWeapon()
    {
        currentWeapon = null;
        currentWeaponObject = null;
        nextAttackTime = 0f;
        wasBlockHeld = false;

        SetAllWeaponObjectsActive(false);

        if (meleeSweepAttack != null)
        {
            meleeSweepAttack.ClearWeapon();
        }

        if (bowAttack != null)
        {
            bowAttack.ClearWeapon();
        }
    }

    private void ApplyWeaponToAttackHandlers(GameObject weaponObject)
    {
        MeleeSweepSource sweepSource = weaponObject != null
            ? weaponObject.GetComponentInChildren<MeleeSweepSource>(true)
            : null;

        if (meleeSweepAttack != null)
        {
            if (currentWeapon.data.isMelee && !currentWeapon.data.isShield)
            {
                meleeSweepAttack.SetWeapon(currentWeapon, sweepSource);
            }
            else
            {
                meleeSweepAttack.ClearWeapon();
            }
        }

        if (bowAttack != null)
        {
            if (currentWeapon.data.weaponType == WeaponType.Bow)
            {
                bowAttack.SetWeapon(currentWeapon, weaponObject);
            }
            else
            {
                bowAttack.ClearWeapon();
            }
        }
    }

    private void EquipActiveWeaponObject()
    {
        WeaponObjectEntry activeEntry = FindActiveWeaponEntry();

        if (activeEntry == null || activeEntry.weaponData == null)
        {
            return;
        }

        EquipWeapon(activeEntry.weaponData);
    }

    private GameObject ActivateWeaponObject(SO_WeaponData weaponData)
    {
        WeaponObjectEntry targetEntry = FindWeaponEntry(weaponData);

        if (targetEntry == null || targetEntry.weaponObject == null)
        {
            Debug.LogWarning(
                $"[Weapon Equip] Weapon object is missing: " +
                $"{GetWeaponLabel(weaponData)}");
            return null;
        }

        SetAllWeaponObjectsActive(false);

        targetEntry.weaponObject.SetActive(true);
        currentWeaponObject = targetEntry.weaponObject;

        return currentWeaponObject;
    }

    private WeaponObjectEntry FindActiveWeaponEntry()
    {
        if (weaponObjects == null)
        {
            return null;
        }

        for (int i = 0; i < weaponObjects.Length; i++)
        {
            WeaponObjectEntry entry = weaponObjects[i];

            if (entry == null || entry.weaponObject == null)
            {
                continue;
            }

            if (entry.weaponObject.activeSelf)
            {
                return entry;
            }
        }

        return null;
    }

    private WeaponObjectEntry FindWeaponEntry(SO_WeaponData weaponData)
    {
        if (weaponData == null || weaponObjects == null)
        {
            return null;
        }

        for (int i = 0; i < weaponObjects.Length; i++)
        {
            WeaponObjectEntry entry = weaponObjects[i];

            if (entry == null)
            {
                continue;
            }

            if (entry.weaponData == weaponData)
            {
                return entry;
            }
        }

        return null;
    }

    private void SetAllWeaponObjectsActive(bool isActive)
    {
        if (weaponObjects == null)
        {
            return;
        }

        for (int i = 0; i < weaponObjects.Length; i++)
        {
            WeaponObjectEntry entry = weaponObjects[i];

            if (entry == null || entry.weaponObject == null)
            {
                continue;
            }

            entry.weaponObject.SetActive(isActive);
        }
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

    /// <summary>
    /// Route left-click attack to the current weapon handler.
    /// </summary>
    private void TryAttack()
    {
        if (currentWeapon == null) return;
        if (currentWeapon.data == null) return;

        if (currentWeapon.data.isShield)
        {
            Debug.Log("Shield cannot attack. Use right-click to block.");
            return;
        }

        if (Time.time < nextAttackTime)
        {
            Debug.Log("Attack is on cooldown.");
            return;
        }

        if (currentWeapon.IsBroken)
        {
            Debug.Log(
                $"{GetWeaponLabel(currentWeapon.data)} is broken " +
                "and cannot attack.");
            return;
        }

        if (playerStatus == null ||
            !playerStatus.UseStamina(currentWeapon.data.staminaCost))
        {
            Debug.Log("Not enough stamina to use weapon.");
            return;
        }

        bool attacked = false;

        if (currentWeapon.data.weaponType == WeaponType.Bow)
        {
            attacked = bowAttack != null && bowAttack.TryAttack();
        }
        else if (currentWeapon.data.isMelee)
        {
            attacked = meleeSweepAttack != null &&
                meleeSweepAttack.TryAttack();
        }

        if (!attacked)
        {
            playerStatus.RecoverStamina(currentWeapon.data.staminaCost);
            return;
        }

        nextAttackTime = Time.time + currentWeapon.data.attackCooldown;

        Debug.Log(
            $"{GetWeaponLabel(currentWeapon.data)} attack! / " +
            $"Damage: {currentWeapon.data.damage} / " +
            $"Stamina: {currentWeapon.data.staminaCost} / " +
            $"Durability: {currentWeapon.currentDurability}");
    }

    private bool IsCurrentWeaponBow()
    {
        return currentWeapon != null &&
            currentWeapon.data != null &&
            currentWeapon.data.weaponType == WeaponType.Bow;
    }

    private void UpdateBowAttackInput()
    {
        if (bowAttack == null)
        {
            return;
        }

        if (inputReader.AttackPressedThisFrame)
        {
            TryBeginBowCharge();
        }

        if (inputReader.AttackHeld)
        {
            bowAttack.UpdateCharge();
        }

        if (inputReader.AttackReleasedThisFrame)
        {
            TryReleaseBowAttack();
        }
    }

    private void TryBeginBowCharge()
    {
        if (currentWeapon == null) return;
        if (currentWeapon.data == null) return;

        if (Time.time < nextAttackTime)
        {
            Debug.Log("Attack is on cooldown.");
            return;
        }

        if (currentWeapon.IsBroken)
        {
            Debug.Log(
                $"{GetWeaponLabel(currentWeapon.data)} is broken " +
                "and cannot attack.");
            return;
        }

        bowAttack.BeginCharge();
    }

    private void TryReleaseBowAttack()
    {
        if (currentWeapon == null) return;
        if (currentWeapon.data == null) return;

        if (!bowAttack.IsCharging)
        {
            return;
        }

        bool attacked = bowAttack.ReleaseChargedShot();

        if (!attacked)
        {
            return;
        }

        nextAttackTime = Time.time + currentWeapon.data.attackCooldown;

        Debug.Log(
            $"{GetWeaponLabel(currentWeapon.data)} charged shot! / " +
            $"Damage: {currentWeapon.data.damage} / " +
            $"Stamina: {currentWeapon.data.staminaCost} / " +
            $"Durability: {currentWeapon.currentDurability}");
    }
    /// <summary>
    /// Update shield blocking state from right-click hold input.
    /// </summary>
    private void SetBlockState(bool isPressing)
    {
        if (currentWeapon == null) return;

        if (currentWeapon.data.isShield ||
            currentWeapon.data.weaponType == WeaponType.Shield)
        {
            currentWeapon.isBlocking = isPressing;

            if (isPressing)
            {
                Debug.Log("Shield block started.");
                // TODO: Send block animation ON to Animator.
            }
            else
            {
                Debug.Log("Shield block ended.");
                // TODO: Send block animation OFF to Animator.
            }
        }
    }
}
