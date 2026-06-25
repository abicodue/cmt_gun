using TMPro;
using UnityEngine;

public class PlayerStatPanelUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerStatus playerStatus; // [add]
    [SerializeField] private PlayerWeaponController playerWeaponController; // [add]

    [Header("Single Text")]
    [SerializeField] private TMP_Text statsText; // [add]

    [Header("Stat Texts")]
    [SerializeField] private TMP_Text maxHpText; // [add]
    [SerializeField] private TMP_Text maxStaminaText; // [add]
    [SerializeField] private TMP_Text staminaRegenText; // [add]
    [SerializeField] private TMP_Text attackText; // [add]
    [SerializeField] private TMP_Text baseDefenseText; // [add]
    [SerializeField] private TMP_Text blockDefenseText; // [add]

    [Header("Refresh")]
    [SerializeField] private float refreshInterval = 0.1f; // [add]

    private float refreshTimer; // [add]

    private void Awake()
    {
        EnsureReferences(); // [add]
    }

    private void OnEnable()
    {
        EnsureReferences(); // [add]
        Refresh(); // [add]
        refreshTimer = 0f; // [add]
    }

    private void Update()
    {
        refreshTimer -= Time.unscaledDeltaTime; // [add]

        if (refreshTimer > 0f)
        {
            return; // [add]
        }

        Refresh(); // [add]
        refreshTimer = Mathf.Max(0.01f, refreshInterval); // [add]
    }

    private void EnsureReferences() // [add]
    {
        if (playerStatus == null)
        {
            playerStatus = FindFirstObjectByType<PlayerStatus>();
        }

        if (playerWeaponController == null)
        {
            playerWeaponController =
                FindFirstObjectByType<PlayerWeaponController>();
        }
    }

    private void Refresh() // [add]
    {
        if (playerStatus == null)
        {
            EnsureReferences(); // [add]
        }

        if (playerStatus == null)
        {
            return; // [add]
        }

        float currentHp = playerStatus.CurrentHp; // [add]
        float maxHp = playerStatus.MaxHp;
        float currentStamina = playerStatus.CurrentStamina; // [add]
        float maxStamina = playerStatus.MaxStamina;
        float staminaRegen = playerStatus.StaminaRegenRate;
        int attack = GetCurrentAttack();
        float defense = playerStatus.CurrentDefense; // [change]

        SetText(
            maxHpText,
            $"Health: {FormatNumber(currentHp)}/{FormatNumber(maxHp)}"); // [change]
        SetText(
            maxStaminaText,
            $"Stamina: {FormatNumber(currentStamina)}/{FormatNumber(maxStamina)}"); // [change]
        SetText(staminaRegenText, $"Stamina Regen: {FormatNumber(staminaRegen)}/s"); // [change]
        SetText(attackText, $"Attack: {attack}"); // [add]
        SetText(baseDefenseText, $"Defense: {FormatNumber(defense)}"); // [change]
        SetText(blockDefenseText, string.Empty); // [change]

        if (statsText != null)
        {
            statsText.text =
                $"Health: {FormatNumber(currentHp)}/{FormatNumber(maxHp)}\n" +
                $"Stamina: {FormatNumber(currentStamina)}/{FormatNumber(maxStamina)}\n" +
                $"Stamina Regen: {FormatNumber(staminaRegen)}/s\n" +
                $"Attack: {attack}\n" +
                $"Defense: {FormatNumber(defense)}"; // [change]
        }
    }

    private int GetCurrentAttack() // [add]
    {
        if (playerWeaponController == null)
        {
            EnsureReferences(); // [add]
        }

        SO_WeaponData weaponData =
            playerWeaponController != null
                ? playerWeaponController.CurrentWeaponData
                : null;

        if (weaponData == null || weaponData.isShield) // [change]
        {
            return GetUnarmedAttack(); // [change]
        }

        return Mathf.Max(0, weaponData.damage); // [add]
    }

    private int GetUnarmedAttack() // [add]
    {
        if (playerStatus == null)
        {
            EnsureReferences(); // [add]
        }

        return playerStatus != null
            ? playerStatus.UnarmedDamage
            : 0;
    }

    private static void SetText(TMP_Text target, string value) // [add]
    {
        if (target != null)
        {
            target.text = value; // [add]
        }
    }

    private static string FormatNumber(float value) // [add]
    {
        return Mathf.Approximately(value, Mathf.Round(value))
            ? Mathf.RoundToInt(value).ToString()
            : value.ToString("0.0");
    }
}
