using UnityEngine;

using System.Collections;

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
    [SerializeField] private PlayerController3D playerController; // [add]

    [Header("Attack References")]
    [SerializeField] private MeleeSweepAttack meleeSweepAttack;
    [SerializeField] private UnarmedComboAttack unarmedComboAttack; // [add]
    [SerializeField] private BowAttack bowAttack;

    [Header("Equipped Weapon Objects")]
    [SerializeField] private Transform weaponSocket;
    [SerializeField] private WeaponObjectEntry[] weaponObjects;
    [SerializeField] private bool equipActiveWeaponOnStart = true;

    private static readonly bool showWeaponInputDebugLog = false; // [change]

    private WeaponRuntime currentWeapon;
    private WeaponRuntime currentShield; // [추가]
    private GameObject currentWeaponObject;
    private GameObject currentShieldObject; // [추가]
    private bool wasBlockHeld;
    private bool waitForBowAttackRelease; // [add]
    private Coroutine blockRefreshCoroutine; // [add]

    public SO_WeaponData CurrentWeaponData =>
        currentWeapon != null ? currentWeapon.data : null; // [추가]

    public SO_WeaponData CurrentShieldData =>
        currentShield != null ? currentShield.data : null; // [추가]

    public int CurrentBlockStyle => GetCurrentBlockStyle(); // [add]

    public bool IsCurrentBlockUsingShield()
    {
        SO_WeaponData blockWeaponData = GetCurrentBlockWeaponData();

        return IsShieldWeapon(blockWeaponData);
    }

    public bool TryGetCurrentBlockWeaponType(out WeaponType weaponType)
    {
        SO_WeaponData blockWeaponData = GetCurrentBlockWeaponData();

        if (blockWeaponData == null)
        {
            weaponType = default;
            return false;
        }

        weaponType = blockWeaponData.weaponType;
        return true;
    }

    public float GetCurrentBlockDefenseBonus() // [add]
    {
        SO_WeaponData blockWeaponData = GetCurrentBlockWeaponData(); // [add]

        return blockWeaponData != null
            ? Mathf.Max(0f, blockWeaponData.blockDefense)
            : 0f; // [add]
    }

    public bool TryUseCurrentBlockStamina(float costMultiplier) // [add]
    {
        SO_WeaponData blockWeaponData = GetCurrentBlockWeaponData(); // [add]

        if (blockWeaponData == null)
        {
            return true; // [add]
        }

        float staminaCost =
            Mathf.Max(0f, blockWeaponData.staminaCost * costMultiplier); // [add]

        if (staminaCost <= 0f)
        {
            return true; // [add]
        }

        return playerStatus != null &&
            playerStatus.UseStamina(staminaCost); // [add]
    }

    private static string GetWeaponLabel(SO_WeaponData weaponData)
    {
        if (weaponData == null) return "(null)";
        return string.IsNullOrWhiteSpace(weaponData.itemName)
            ? weaponData.name
            : weaponData.itemName;
    }

    private static bool IsShieldWeapon(SO_WeaponData weaponData)
    {
        return weaponData != null && (weaponData.isShield || weaponData.weaponType == WeaponType.Shield);
    }

    private static bool CanEquipShieldWithWeapon(SO_WeaponData weaponData)
    {
        return weaponData != null && weaponData.weaponType == WeaponType.OneHandSword; // [추가]
    }

    private int GetCurrentBlockStyle() // [add]
    {
        SO_WeaponData blockWeaponData = GetCurrentBlockWeaponData(); // [add]

        if (blockWeaponData == null)
        {
            return 0; // [add]
        }

        return blockWeaponData.blockStyle; // [add]
    }

    private SO_WeaponData GetCurrentBlockWeaponData() // [add]
    {
        if (currentShield != null && currentShield.data != null)
        {
            return currentShield.data; // [add]
        }

        WeaponObjectEntry activeShieldEntry = FindActiveShieldEntry(); // [add]

        if (activeShieldEntry != null &&
            activeShieldEntry.weaponData != null)
        {
            return activeShieldEntry.weaponData; // [add]
        }

        return currentWeapon != null ? currentWeapon.data : null; // [add]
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

        if (playerController == null) // [add]
        {
            playerController = GetComponent<PlayerController3D>(); // [add]
        }

        if (meleeSweepAttack == null)
        {
            meleeSweepAttack = GetComponent<MeleeSweepAttack>();
        }

        if (bowAttack == null)
        {
            bowAttack = GetComponent<BowAttack>();
        }

        if (unarmedComboAttack == null) // [add]
        {
            unarmedComboAttack = GetComponent<UnarmedComboAttack>(); // [add]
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

    private void OnDisable() // [add]
    {
        CancelMouseInputState(); // [add]
    }

    private void Update()
    {
        if (inputReader == null)
        {
            return;
        }

        if (IsMouseActionBlocked()) // [add]
        {
            CancelMouseInputState(); // [add]
            return; // [add]
        }

        if (playerController != null && playerController.IsHitReacting) // [add]
        {
            CancelMouseInputState(); // [add]
            return; // [add]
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

    private bool IsMouseActionBlocked() // [add]
    {
        return Cursor.lockState != CursorLockMode.Locked; // [add]
    }

    private void CancelMouseInputState() // [add]
    {
        waitForBowAttackRelease = false; // [add]

        if (bowAttack != null && bowAttack.IsCharging) // [add]
        {
            bowAttack.CancelCharge(); // [add]
        }

        if (meleeSweepAttack != null &&
            meleeSweepAttack.IsAttacking) // [add]
        {
            meleeSweepAttack.CancelAttack(); // [add]
        }

        if (unarmedComboAttack != null &&
            unarmedComboAttack.IsAttacking) // [add]
        {
            unarmedComboAttack.CancelAttack(); // [add]
        }

        if (wasBlockHeld) // [add]
        {
            SetBlockState(false); // [add]
            wasBlockHeld = false; // [add]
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

        if (IsShieldWeapon(weaponRuntime.data))
        {
            EquipShield(weaponRuntime); // [추가]
            return;
        }

        EquipMainWeapon(weaponRuntime); // [추가]
    }

    private void EquipMainWeapon(WeaponRuntime weaponRuntime)
    {
        bool shouldRefreshBlock = IsBlockInputHeld(); // [add]

        currentWeapon = weaponRuntime;
        waitForBowAttackRelease = false; // [add]
        currentWeapon.isBlocking = false;

        if (!CanEquipShieldWithWeapon(currentWeapon.data))
        {
            ClearShield(); // [추가]
        }

        if (playerStatus != null)
        {
            playerStatus.SetBlockDefenseState(false, 0f);
        }

        GameObject weaponObject = ActivateWeaponObject(currentWeapon.data);
        ApplyWeaponToAttackHandlers(weaponObject);

        Debug.Log(
            $"[Weapon Equip] {GetWeaponLabel(currentWeapon.data)} " +
            $"(Type: {currentWeapon.data.weaponType})");

        RefreshBlockAfterEquipmentChanged(shouldRefreshBlock); // [add]
    }

    private void EquipShield(WeaponRuntime shieldRuntime)
    {
        bool shouldRefreshBlock = IsBlockInputHeld(); // [add]

        currentShield = shieldRuntime;
        currentShield.isBlocking = false;

        if (currentWeapon != null &&
            !CanEquipShieldWithWeapon(currentWeapon.data))
        {
            ClearMainWeapon(); // [추가]
        }

        ActivateWeaponObject(currentShield.data); // [추가]

        Debug.Log(
            $"[Weapon Equip] {GetWeaponLabel(currentShield.data)} " +
            $"(Type: {currentShield.data.weaponType})");

        RefreshBlockAfterEquipmentChanged(shouldRefreshBlock); // [add]
    }

    public void ClearWeapon()
    {
        ClearMainWeapon(); // [변경]
        ClearShield(); // [추가]
    }

    public void ClearMainWeapon()
    {
        bool shouldRefreshBlock = IsBlockInputHeld(); // [add]
        GameObject previousWeaponObject = currentWeaponObject; // [추가]

        currentWeapon = null;
        currentWeaponObject = null;
        waitForBowAttackRelease = false; // [add]
        
        if (playerStatus != null)
        {
            playerStatus.SetBlockDefenseState(false, 0f);
        }

        SetWeaponObjectsActiveByShieldState(false, false); // [변경]

        if (previousWeaponObject != null)
        {
            previousWeaponObject.SetActive(false); // [추가]
        }

        if (meleeSweepAttack != null)
        {
            meleeSweepAttack.ClearWeapon();
        }

        if (bowAttack != null)
        {
            bowAttack.ClearWeapon();
        }

        RefreshBlockAfterEquipmentChanged(shouldRefreshBlock); // [add]
    }

    public void ClearShield()
    {
        bool shouldRefreshBlock = IsBlockInputHeld(); // [add]
        GameObject previousShieldObject = currentShieldObject; // [추가]

        currentShield = null;
        currentShieldObject = null;

        if (playerStatus != null)
        {
            playerStatus.SetBlockDefenseState(false, 0f);
        }

        SetWeaponObjectsActiveByShieldState(true, false); // [추가]

        if (previousShieldObject != null)
        {
            previousShieldObject.SetActive(false); // [추가]
        }

        RefreshBlockAfterEquipmentChanged(shouldRefreshBlock); // [add]
    }

    private bool IsBlockInputHeld() // [add]
    {
        return inputReader != null && inputReader.BlockHeld; // [add]
    }

    private void RefreshBlockAfterEquipmentChanged(
        bool shouldRefreshBlock) // [add]
    {
        if (blockRefreshCoroutine != null) // [add]
        {
            StopCoroutine(blockRefreshCoroutine); // [add]
            blockRefreshCoroutine = null; // [add]
        }

        SetBlockState(false); // [add]
        wasBlockHeld = false; // [add]

        if (playerController != null) // [add]
        {
            playerController.SuppressBlockInputForOneFrame(); // [add]
        }

        if (!shouldRefreshBlock)
        {
            return; // [add]
        }

        blockRefreshCoroutine =
            StartCoroutine(RefreshBlockAfterEquipmentChangedRoutine()); // [add]
    }

    private IEnumerator RefreshBlockAfterEquipmentChangedRoutine() // [add]
    {
        yield return null; // [add]

        blockRefreshCoroutine = null; // [add]

        if (!IsBlockInputHeld()) // [add]
        {
            yield break; // [change]
        }

        if (IsMouseActionBlocked()) // [add]
        {
            yield break; // [change]
        }

        if (playerController != null && playerController.IsHitReacting) // [add]
        {
            yield break; // [change]
        }

        SetBlockState(true); // [add]
        wasBlockHeld = true; // [add]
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

        bool isShield = IsShieldWeapon(weaponData); // [추가]

        if (isShield && currentShieldObject != null)
        {
            currentShieldObject.SetActive(false); // [추가]
        }

        if (!isShield && currentWeaponObject != null)
        {
            currentWeaponObject.SetActive(false); // [추가]
        }

        SetWeaponObjectsActiveByShieldState(isShield, false); // [변경]

        targetEntry.weaponObject.SetActive(true);

        if (isShield)
        {
            currentShieldObject = targetEntry.weaponObject; // [추가]
            return currentShieldObject;
        }

        currentWeaponObject = targetEntry.weaponObject; // [변경]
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

            if (entry == null || entry.weaponObject == null || entry.weaponData == null)
            {
                continue;
            }

            if (IsShieldWeapon(entry.weaponData))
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

    private WeaponObjectEntry FindActiveShieldEntry()
    {
        if (weaponObjects == null)
        {
            return null;
        }

        for (int i = 0; i < weaponObjects.Length; i++)
        {
            WeaponObjectEntry entry = weaponObjects[i];

            if (entry == null || entry.weaponObject == null || entry.weaponData == null)
            {
                continue;
            }

            if (!entry.weaponObject.activeSelf)
            {
                continue;
            }

            if (IsShieldWeapon(entry.weaponData))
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

    private void SetWeaponObjectsActiveByShieldState(
        bool isShield,
        bool isActive)
    {
        if (weaponObjects == null)
        {
            return;
        }

        for (int i = 0; i < weaponObjects.Length; i++)
        {
            WeaponObjectEntry entry = weaponObjects[i];

            if (entry == null ||
                entry.weaponObject == null ||
                entry.weaponData == null)
            {
                continue;
            }

            if (IsShieldWeapon(entry.weaponData) != isShield)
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
        if (currentWeapon == null) // [add]
        {
            TryUnarmedAttack(); // [add]
            return; // [add]
        }

        if (currentWeapon.data == null) return;

        if (currentWeapon.data.isShield)
        {
            Debug.Log("Shield cannot attack. Use right-click to block.");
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

        playerStatus.NotifyCombatActivity(); // [add]

        Debug.Log(
            $"{GetWeaponLabel(currentWeapon.data)} attack! / " +
            $"Damage: {currentWeapon.data.damage} / " +
            $"Stamina: {currentWeapon.data.staminaCost} / " +
            $"Durability: {currentWeapon.currentDurability}");
    }

    private void TryUnarmedAttack() // [add]
    {
        if (unarmedComboAttack == null)
        {
            return;
        }

        float staminaCost = playerStatus != null
            ? playerStatus.UnarmedStaminaCost
            : 0f; // [change]

        if (staminaCost > 0f &&
            (playerStatus == null ||
            !playerStatus.UseStamina(staminaCost))) // [change]
        {
            Debug.Log("Not enough stamina to use unarmed attack.");
            return;
        }

        bool attacked = unarmedComboAttack.TryAttack();

        if (!attacked)
        {
            if (playerStatus != null && staminaCost > 0f) // [change]
            {
                playerStatus.RecoverStamina(staminaCost);
            }

            return;
        }

        if (playerStatus != null) // [add]
        {
            playerStatus.NotifyCombatActivity(); // [add]
        }

        Debug.Log(
            "Unarmed attack! / " +
            $"Stamina: {staminaCost}");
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

        if (bowAttack.IsCharging)
        {
            if (inputReader.BlockHeld) // [add]
            {
                CancelBowChargeForBlock(); // [add]
                return; // [add]
            }

            if (inputReader.AttackHeld)
            {
                bowAttack.UpdateCharge();
            }

            if (inputReader.AttackReleasedThisFrame)
            {
                TryReleaseBowAttack();
            }

            return; // [add]
        }

        if (waitForBowAttackRelease)
        {
            if (!inputReader.AttackHeld)
            {
                waitForBowAttackRelease = false; // [add]
                LogWeaponInputDebug("Bow input gate released"); // [add]
            }

            return;
        }

        if (bowAttack.IsBusy)
        {
            if (inputReader.AttackPressedThisFrame ||
                inputReader.AttackHeld ||
                inputReader.AttackReleasedThisFrame)
            {
                waitForBowAttackRelease = true; // [add]
                LogWeaponInputDebug(
                    "Bow input ignored while busy. " +
                    $"pressed:{inputReader.AttackPressedThisFrame} " +
                    $"held:{inputReader.AttackHeld} " +
                    $"released:{inputReader.AttackReleasedThisFrame}"); // [add]
            }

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

        if (bowAttack != null && bowAttack.IsBusy)
        {
            waitForBowAttackRelease = true; // [add]
            LogWeaponInputDebug("TryBeginBowCharge blocked by busy bow"); // [add]
            return; // [add]
        }

        if (currentWeapon.IsBroken)
        {
            Debug.Log(
                $"{GetWeaponLabel(currentWeapon.data)} is broken " +
                "and cannot attack.");
            return;
        }

        bool began = bowAttack.BeginCharge(); // [change]

        if (began && playerStatus != null) // [add]
        {
            playerStatus.NotifyCombatActivity(); // [add]
        }
    }

    private void CancelBowChargeForBlock() // [add]
    {
        if (bowAttack == null || !bowAttack.IsCharging)
        {
            return;
        }

        bowAttack.CancelCharge();
        waitForBowAttackRelease = inputReader != null &&
            inputReader.AttackHeld; // [add]
        LogWeaponInputDebug("Bow charge canceled by block input"); // [add]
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
            LogWeaponInputDebug("TryReleaseBowAttack failed"); // [add]
            return;
        }

        waitForBowAttackRelease = true; // [add]
        LogWeaponInputDebug("TryReleaseBowAttack success"); // [add]

        Debug.Log(
            $"{GetWeaponLabel(currentWeapon.data)} charged shot! / " +
            $"Damage: {currentWeapon.data.damage} / " +
            "Release Stamina: 0 / " + // [change]
            $"Durability: {currentWeapon.currentDurability}");
    }
    /// <summary>
    /// Update shield blocking state from right-click hold input.
    /// </summary>
    private void SetBlockState(bool isPressing)
    {
        float blockDefenseBonus = isPressing
            ? GetCurrentBlockDefenseBonus()
            : 0f; // [change]
        WeaponObjectEntry activeShieldEntry = FindActiveShieldEntry(); // [add]

        if (currentShield != null && currentShield.data != null)
        {
            currentShield.isBlocking = isPressing; // [추가]
        }

        if (currentWeapon != null && currentWeapon.data != null) // [change]
        {
            currentWeapon.isBlocking =
                isPressing &&
                currentShield == null &&
                activeShieldEntry == null; // [change]
        }

        if (playerStatus != null)
        {
            playerStatus.SetBlockDefenseState(isPressing, blockDefenseBonus); // [change]
        }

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

    private void LogWeaponInputDebug(string message)
    {
        if (!showWeaponInputDebugLog)
        {
            return;
        }

        Debug.Log($"[WeaponInputDebug] {message}");
    }
}
