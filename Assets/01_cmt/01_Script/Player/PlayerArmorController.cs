using UnityEngine;

public class PlayerArmorController : MonoBehaviour
{
    [Header("Player Status Reference")]
    [SerializeField] private PlayerStatus playerStatus;

    [Header("Armor Visuals")]
    [SerializeField] private Transform armorRoot; // [change]
    [SerializeField] private string plateArmorSetName = "Plate1"; // [add]
    [SerializeField] private string plateArmorPrefix = "PlateSet1"; // [add]

    private ArmorRuntime equippedHelmet;
    private ArmorRuntime equippedChest;
    private ArmorRuntime equippedPants;
    private ArmorRuntime equippedBoots;
    private Transform plateArmorSetRoot; // [add]

    private void Awake()
    {
        if (playerStatus == null)
        {
            playerStatus = GetComponent<PlayerStatus>();
        }

        EnsureArmorVisualRoots(); // [add]
        ApplyAllArmorVisuals(); // [add]
    }

    public bool ToggleArmor(SO_ArmorData armorData)
    {
        if (armorData == null)
        {
            return false;
        }

        if (IsArmorEquipped(armorData))
        {
            UnequipArmor(armorData);
            return false;
        }

        EquipArmor(armorData);
        return true;
    }

    public void EquipArmor(SO_ArmorData armorData)
    {
        if (armorData == null)
        {
            return;
        }

        ArmorRuntime armorRuntime = new ArmorRuntime(armorData);

        switch (armorData.armorType)
        {
            case ArmorType.Helmet:
                equippedHelmet = armorRuntime;
                break;

            case ArmorType.Chestplate:
                equippedChest = armorRuntime;
                break;

            case ArmorType.Leggings:
                equippedPants = armorRuntime;
                break;

            case ArmorType.Boots:
                equippedBoots = armorRuntime;
                break;
        }

        ApplyArmorVisual(armorData, true); // [add]
        ApplyArmorDefenseBonus();

        Debug.Log(
            $"[Armor Equip] {GetArmorLabel(armorData)} " +
            $"(Type: {armorData.armorType})");
    }

    public void UnequipArmor(SO_ArmorData armorData)
    {
        if (armorData == null)
        {
            return;
        }

        bool unequipped = false; // [add]

        switch (armorData.armorType)
        {
            case ArmorType.Helmet:
                if (IsSameArmor(equippedHelmet, armorData))
                {
                    equippedHelmet = null;
                    unequipped = true; // [add]
                }
                break;

            case ArmorType.Chestplate:
                if (IsSameArmor(equippedChest, armorData))
                {
                    equippedChest = null;
                    unequipped = true; // [add]
                }
                break;

            case ArmorType.Leggings:
                if (IsSameArmor(equippedPants, armorData))
                {
                    equippedPants = null;
                    unequipped = true; // [add]
                }
                break;

            case ArmorType.Boots:
                if (IsSameArmor(equippedBoots, armorData))
                {
                    equippedBoots = null;
                    unequipped = true; // [add]
                }
                break;
        }

        if (!unequipped) // [add]
        {
            return;
        }

        ApplyArmorVisual(armorData, false); // [add]
        ApplyArmorDefenseBonus();

        Debug.Log(
            $"[Armor Unequip] {GetArmorLabel(armorData)} " +
            $"(Type: {armorData.armorType})");
    }

    public bool IsArmorEquipped(SO_ArmorData armorData)
    {
        if (armorData == null)
        {
            return false;
        }

        return armorData.armorType switch
        {
            ArmorType.Helmet => IsSameArmor(equippedHelmet, armorData),
            ArmorType.Chestplate => IsSameArmor(equippedChest, armorData),
            ArmorType.Leggings => IsSameArmor(equippedPants, armorData),
            ArmorType.Boots => IsSameArmor(equippedBoots, armorData),
            _ => false
        };
    }

    public SO_ArmorData GetEquippedArmor(ArmorType armorType) // [add]
    {
        return armorType switch
        {
            ArmorType.Helmet => equippedHelmet != null ? equippedHelmet.data : null,
            ArmorType.Chestplate => equippedChest != null ? equippedChest.data : null,
            ArmorType.Leggings => equippedPants != null ? equippedPants.data : null,
            ArmorType.Boots => equippedBoots != null ? equippedBoots.data : null,
            _ => null
        };
    }

    public void ClearAllArmor() // [add]
    {
        equippedHelmet = null;
        equippedChest = null;
        equippedPants = null;
        equippedBoots = null;

        ApplyAllArmorVisuals();
        ApplyArmorDefenseBonus();
    }

    private void ApplyAllArmorVisuals()
    {
        ApplyArmorTypeVisual(ArmorType.Helmet); // [change]
        ApplyArmorTypeVisual(ArmorType.Chestplate); // [change]
        ApplyArmorTypeVisual(ArmorType.Leggings); // [change]
        ApplyArmorTypeVisual(ArmorType.Boots); // [change]
    }

    private void ApplyArmorVisual(SO_ArmorData armorData, bool equipped)
    {
        if (armorData == null)
        {
            return;
        }

        ApplyArmorTypeVisual(armorData.armorType); // [change]
    }

    private void ApplyArmorTypeVisual(ArmorType armorType)
    {
        EnsureArmorVisualRoots(); // [add]

        GameObject armorObject = FindArmorObject(armorType); // [add]
        bool equipped = IsArmorTypeEquipped(armorType); // [add]

        if (armorObject != null)
        {
            armorObject.SetActive(equipped); // [add]
        }
    }

    private GameObject FindArmorObject(ArmorType armorType)
    {
        EnsureArmorVisualRoots(); // [add]

        if (plateArmorSetRoot == null)
        {
            return null;
        }

        Transform armorTransform = FindChildByName(
            plateArmorSetRoot,
            $"{plateArmorPrefix}_{GetVisualPartName(armorType)}"); // [add]

        return armorTransform != null ? armorTransform.gameObject : null;
    }

    private bool IsArmorTypeEquipped(ArmorType armorType)
    {
        return armorType switch
        {
            ArmorType.Helmet => equippedHelmet != null,
            ArmorType.Chestplate => equippedChest != null,
            ArmorType.Leggings => equippedPants != null,
            ArmorType.Boots => equippedBoots != null,
            _ => false
        };
    }

    private void ApplyArmorDefenseBonus()
    {
        int totalDefense =
            GetEffectiveDefense(equippedHelmet) +
            GetEffectiveDefense(equippedChest) +
            GetEffectiveDefense(equippedPants) +
            GetEffectiveDefense(equippedBoots);

        if (playerStatus != null)
        {
            playerStatus.SetArmorDefenseBonus(totalDefense);
        }
    }

    private void EnsureArmorVisualRoots()
    {
        if (armorRoot == null)
        {
            armorRoot = FindChildByName(transform, "Armors"); // [add]
        }

        if (plateArmorSetRoot == null && armorRoot != null)
        {
            plateArmorSetRoot =
                FindChildByName(armorRoot, plateArmorSetName); // [add]
        }
    }

    private static string GetVisualPartName(ArmorType armorType)
    {
        return armorType switch
        {
            ArmorType.Helmet => "Helmet",
            ArmorType.Chestplate => "Chest",
            ArmorType.Leggings => "Pants",
            ArmorType.Boots => "Boots",
            _ => string.Empty
        };
    }

    private static Transform FindChildByName(Transform root, string childName)
    {
        if (root == null || string.IsNullOrWhiteSpace(childName))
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

    private static bool IsSameArmor(
        ArmorRuntime armorRuntime,
        SO_ArmorData armorData)
    {
        return armorRuntime != null && armorRuntime.data == armorData;
    }

    private static int GetEffectiveDefense(ArmorRuntime armorRuntime)
    {
        return armorRuntime != null ? armorRuntime.EffectiveDefense : 0;
    }

    private static string GetArmorLabel(SO_ArmorData armorData)
    {
        if (armorData == null) return "(null)";
        return string.IsNullOrWhiteSpace(armorData.itemName)
            ? armorData.name
            : armorData.itemName;
    }
}
