using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerStatusUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerStatus playerStatus;
    [SerializeField] private Slider hpSlider;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private Slider staminaSlider;
    [SerializeField] private TMP_Text staminaText;

    private void Awake()
    {
        if (playerStatus == null)
        {
            playerStatus = GetComponent<PlayerStatus>();
        }
    }

    private void OnEnable()
    {
        if (playerStatus == null)
        {
            return;
        }

        playerStatus.OnHpChanged += UpdateHpUI;
        playerStatus.OnStaminaChanged += UpdateStaminaUI;

        UpdateHpUI();
        UpdateStaminaUI();
    }

    private void OnDisable()
    {
        if (playerStatus == null)
        {
            return;
        }

        playerStatus.OnHpChanged -= UpdateHpUI;
        playerStatus.OnStaminaChanged -= UpdateStaminaUI;
    }

    private void UpdateHpUI()
    {
        if (playerStatus == null)
        {
            return;
        }

        if (hpSlider != null)
        {
            hpSlider.maxValue = playerStatus.MaxHp;
            hpSlider.value = playerStatus.CurrentHp;
        }

        if (hpText != null)
        {
            hpText.text = $"{Mathf.CeilToInt(playerStatus.CurrentHp)}";
        }
    }

    private void UpdateStaminaUI()
    {
        if (playerStatus == null)
        {
            return;
        }

        if (staminaSlider != null)
        {
            staminaSlider.maxValue = playerStatus.MaxStamina;
            staminaSlider.value = playerStatus.CurrentStamina;
        }

        if (staminaText != null)
        {
            staminaText.text = playerStatus.CurrentStamina.ToString("0.0");
        }
    }
}
