using UnityEngine;

public class PlayerEquipmentController : MonoBehaviour
{
    [Header("Equipment Controllers")]
    [SerializeField] private PlayerWeaponController playerWeaponController;
    [SerializeField] private PlayerArmorController playerArmorController;

    private SO_WeaponData equippedMainWeaponData; // [변경]
    private SO_WeaponData equippedShieldData; // [추가]

    private void Awake()
    {
        EnsureControllerReferences(); // [add]
    }

    private void EnsureControllerReferences() // [add]
    {
        if (playerWeaponController == null)
        {
            playerWeaponController = GetComponent<PlayerWeaponController>();
        }

        if (playerArmorController == null)
        {
            playerArmorController = GetComponent<PlayerArmorController>();
        }

        if (playerArmorController == null)
        {
            playerArmorController = gameObject.AddComponent<PlayerArmorController>();
        }
    }

    public bool ToggleEquip(SO_ItemData itemData)
    {
        if (itemData is SO_WeaponData weaponData)
        {
            return ToggleWeapon(weaponData);
        }

        if (itemData is SO_ArmorData armorData)
        {
            return ToggleArmor(armorData);
        }

        return false;
    }

    public bool IsEquipped(SO_ItemData itemData)
    {
        if (itemData is SO_WeaponData weaponData)
        {
            return equippedMainWeaponData == weaponData ||
                equippedShieldData == weaponData || // [추가]
                (playerWeaponController != null &&
                (playerWeaponController.CurrentWeaponData == weaponData ||
                playerWeaponController.CurrentShieldData == weaponData)); // [변경]
        }

        if (itemData is SO_ArmorData armorData)
        {
            return playerArmorController != null &&
                playerArmorController.IsArmorEquipped(armorData);
        }

        return false;
    }

    public string EquippedMainWeaponId => // [add]
        equippedMainWeaponData != null ? equippedMainWeaponData.Id : string.Empty;

    public string EquippedShieldId => // [add]
        equippedShieldData != null ? equippedShieldData.Id : string.Empty;

    public string GetEquippedArmorId(ArmorType armorType) // [add]
    {
        if (playerArmorController == null)
        {
            return string.Empty;
        }

        SO_ArmorData armorData =
            playerArmorController.GetEquippedArmor(armorType);

        return armorData != null ? armorData.Id : string.Empty;
    }

    public void RestoreEquipment( // [add]
        ItemCatalogManager catalog,
        string mainWeaponId,
        string shieldId,
        string helmetId,
        string chestId,
        string pantsId,
        string bootsId)
    {
        EnsureControllerReferences(); // [add]

        if (playerWeaponController != null)
        {
            playerWeaponController.ClearWeapon();
        }

        if (playerArmorController != null)
        {
            playerArmorController.ClearAllArmor();
        }

        equippedMainWeaponData = null;
        equippedShieldData = null;

        RestoreWeaponFromId(catalog, mainWeaponId, false); // [change]
        RestoreWeaponFromId(catalog, shieldId, true); // [change]

        RestoreArmorFromId(catalog, helmetId); // [change]
        RestoreArmorFromId(catalog, chestId); // [change]
        RestoreArmorFromId(catalog, pantsId); // [change]
        RestoreArmorFromId(catalog, bootsId); // [change]
    }

    public void UnequipIfEquipped(SO_ItemData itemData)
    {
        if (itemData is SO_WeaponData weaponData)
        {
            UnequipWeaponIfEquipped(weaponData);
            return;
        }

        if (itemData is SO_ArmorData armorData)
        {
            UnequipArmorIfEquipped(armorData);
        }
    }

    private bool ToggleWeapon(SO_WeaponData weaponData)
    {
        EnsureControllerReferences(); // [add]

        if (weaponData == null || playerWeaponController == null)
        {
            return false;
        }

        if (IsShieldWeapon(weaponData))
        {
            return ToggleShield(weaponData); // [추가]
        }

        if (equippedMainWeaponData == weaponData)
        {
            equippedMainWeaponData = null; // [변경]
            playerWeaponController.ClearMainWeapon(); // [변경]
            PlayWeaponUnequipSound(weaponData);
            return false;
        }

        if (!CanEquipShieldWithWeapon(weaponData))
        {
            bool hadShieldEquipped =
                equippedShieldData != null ||
                playerWeaponController.CurrentShieldData != null;

            equippedShieldData = null; // [추가]
            playerWeaponController.ClearShield(); // [추가]

            if (hadShieldEquipped)
            {
                PlayShieldUnequipSound();
            }
        }

        equippedMainWeaponData = weaponData; // [변경]
        playerWeaponController.EquipWeapon(weaponData);
        PlayWeaponEquipSound(weaponData);
        return true;
    }

    private bool ToggleShield(SO_WeaponData shieldData)
    {
        EnsureControllerReferences(); // [add]

        if (shieldData == null || playerWeaponController == null)
        {
            return false;
        }

        if (equippedShieldData == shieldData)
        {
            equippedShieldData = null;
            playerWeaponController.ClearShield();
            PlayShieldUnequipSound();
            return false;
        }

        if (equippedMainWeaponData != null &&
            !CanEquipShieldWithWeapon(equippedMainWeaponData))
        {
            equippedMainWeaponData = null;
            playerWeaponController.ClearMainWeapon();
        }

        equippedShieldData = shieldData;
        playerWeaponController.EquipWeapon(shieldData);
        PlayEquipmentSound(ResourcePaths.Sounds.ItemEquip);
        return true;
    }

    private bool ToggleArmor(SO_ArmorData armorData)
    {
        EnsureControllerReferences(); // [add]

        if (armorData == null || playerArmorController == null)
        {
            return false;
        }

        bool wasEquipped = playerArmorController.IsArmorEquipped(armorData);
        bool equipped = playerArmorController.ToggleArmor(armorData);

        if (equipped)
        {
            PlayArmorEquipSound();
        }
        else if (wasEquipped)
        {
            PlayArmorUnequipSound();
        }

        return equipped;
    }

    private void UnequipWeaponIfEquipped(SO_WeaponData weaponData)
    {
        if (weaponData == null || playerWeaponController == null)
        {
            return;
        }

        if (IsShieldWeapon(weaponData))
        {
            if (equippedShieldData != weaponData &&
                playerWeaponController.CurrentShieldData != weaponData)
            {
                return;
            }

            equippedShieldData = null;
            playerWeaponController.ClearShield();
            PlayShieldUnequipSound();
            return;
        }

        if (equippedMainWeaponData != weaponData &&
            playerWeaponController.CurrentWeaponData != weaponData)
        {
            return;
        }

        equippedMainWeaponData = null; // [변경]
        playerWeaponController.ClearMainWeapon(); // [변경]
        PlayWeaponUnequipSound(weaponData);
    }

    private static bool IsShieldWeapon(SO_WeaponData weaponData)
    {
        return weaponData != null &&
            (weaponData.isShield || weaponData.weaponType == WeaponType.Shield);
    }

    private static bool CanEquipShieldWithWeapon(SO_WeaponData weaponData)
    {
        return weaponData != null &&
            weaponData.weaponType == WeaponType.OneHandSword;
    }

    private static bool IsSwordWeapon(SO_WeaponData weaponData)
    {
        return weaponData != null &&
            (weaponData.weaponType == WeaponType.OneHandSword ||
            weaponData.weaponType == WeaponType.TwoHandedSword);
    }

    private static bool IsBowWeapon(SO_WeaponData weaponData)
    {
        return weaponData != null &&
            weaponData.weaponType == WeaponType.Bow;
    }

    private static void PlayWeaponEquipSound(SO_WeaponData weaponData)
    {
        if (IsSwordWeapon(weaponData))
        {
            PlayEquipmentSound(ResourcePaths.Sounds.SwordEquip);
            return;
        }

        if (IsBowWeapon(weaponData))
        {
            PlayEquipmentSound(ResourcePaths.Sounds.BowEquip);
        }
    }

    private static void PlayWeaponUnequipSound(SO_WeaponData weaponData)
    {
        if (IsSwordWeapon(weaponData))
        {
            PlayEquipmentSound(ResourcePaths.Sounds.SwordSheath);
            return;
        }

        if (IsBowWeapon(weaponData))
        {
            PlayEquipmentSound(ResourcePaths.Sounds.BowUnequip);
        }
    }

    private static void PlayArmorEquipSound()
    {
        PlayEquipmentSound(ResourcePaths.Sounds.ItemEquip);
    }

    private static void PlayArmorUnequipSound()
    {
        PlayEquipmentSound(ResourcePaths.Sounds.ArmorUnequip);
    }

    private static void PlayShieldUnequipSound()
    {
        PlayEquipmentSound(ResourcePaths.Sounds.ArmorUnequip);
    }

    private static void PlayEquipmentSound(string resourcePath)
    {
        if (SoundManager.Instance == null ||
            string.IsNullOrWhiteSpace(resourcePath))
        {
            return;
        }

        SoundManager.Instance.PlaySFX(
            resourcePath,
            1f,
            Random.Range(0.95f, 1.05f));
    }

    private void UnequipArmorIfEquipped(SO_ArmorData armorData)
    {
        if (armorData == null || playerArmorController == null)
        {
            return;
        }

        if (!playerArmorController.IsArmorEquipped(armorData))
        {
            return;
        }

        playerArmorController.UnequipArmor(armorData);
        PlayArmorUnequipSound();
    }

    private void RestoreWeaponFromId( // [change]
        ItemCatalogManager catalog,
        string itemId,
        bool expectShield)
    {
        EnsureControllerReferences(); // [add]

        if (catalog == null ||
            string.IsNullOrWhiteSpace(itemId) ||
            !catalog.TryGetItemData(itemId, out SO_ItemData itemData) ||
            itemData is not SO_WeaponData weaponData)
        {
            return;
        }

        if (expectShield && !IsShieldWeapon(weaponData))
        {
            return;
        }

        if (!expectShield && IsShieldWeapon(weaponData))
        {
            return;
        }

        if (playerWeaponController == null) // [add]
        {
            return; // [add]
        }

        if (expectShield)
        {
            if (equippedMainWeaponData != null &&
                !CanEquipShieldWithWeapon(equippedMainWeaponData)) // [add]
            {
                equippedMainWeaponData = null; // [add]
                playerWeaponController.ClearMainWeapon(); // [add]
            }

            equippedShieldData = weaponData; // [add]
        }
        else
        {
            if (!CanEquipShieldWithWeapon(weaponData)) // [add]
            {
                equippedShieldData = null; // [add]
                playerWeaponController.ClearShield(); // [add]
            }

            equippedMainWeaponData = weaponData; // [add]
        }

        if (playerWeaponController != null) // [add]
        {
            playerWeaponController.EquipWeapon(weaponData); // [add]
        }
    }

    private void RestoreArmorFromId( // [change]
        ItemCatalogManager catalog,
        string itemId)
    {
        EnsureControllerReferences(); // [add]

        if (catalog == null ||
            string.IsNullOrWhiteSpace(itemId) ||
            !catalog.TryGetItemData(itemId, out SO_ItemData itemData) ||
            itemData is not SO_ArmorData armorData)
        {
            return;
        }

        if (playerArmorController == null) // [add]
        {
            return; // [add]
        }

        if (playerArmorController != null) // [add]
        {
            playerArmorController.EquipArmor(armorData); // [add]
        }
    }
}
