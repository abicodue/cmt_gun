using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionsSettingsUI : MonoBehaviour
{
    private const string MasterVolumePrefsKey = "cmt_master_volume"; // [add]
    private const string BgmVolumePrefsKey = "cmt_bgm_volume";
    private const string SfxVolumePrefsKey = "cmt_sfx_volume";
    private const float DefaultMasterVolume = 0.5f; // [change]
    private const float DefaultBgmVolume = 0.5f;
    private const float DefaultSfxVolume = 0.5f;
    private const float AudioVolumeStep = 0.1f; // [change]
    private const float AudioVolumeSliderMax =
        1f / AudioVolumeStep; // [add]

    [Header("References")]
    [SerializeField] private PlayerController3D playerController;
    [SerializeField] private EscapeMenuController escapeMenuController; // [add]

    [Header("Mouse Sensitivity")]
    [SerializeField] private Slider mouseSensitivitySlider;
    [SerializeField] private TMP_Text mouseSensitivityValueText;

    [Header("Audio")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Text masterVolumeValueText;
    [SerializeField] private Slider bgmVolumeSlider;
    [SerializeField] private TMP_Text bgmVolumeValueText;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private TMP_Text sfxVolumeValueText;

    private float pendingMouseSensitivity;
    private float pendingMasterVolume;
    private float pendingBgmVolume;
    private float pendingSfxVolume;
    private bool isRefreshing;
    private bool hasInitialized; // [add]

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] // [add]
    private static void ApplySavedAudioVolumesOnLoad() // [add]
    {
        ApplySavedAudioVolumesToSoundManager();
    }

    public static void ApplySavedAudioVolumesToSoundManager()
    {
        float savedMasterVolume = PlayerPrefs.GetFloat(
            MasterVolumePrefsKey,
            DefaultMasterVolume);

        float savedBgmVolume = PlayerPrefs.GetFloat(
            BgmVolumePrefsKey,
            DefaultBgmVolume);

        float savedSfxVolume = PlayerPrefs.GetFloat(
            SfxVolumePrefsKey,
            DefaultSfxVolume);

        ApplyAudioVolumes(
            ClampAudioVolume(savedMasterVolume),
            ClampAudioVolume(savedBgmVolume),
            ClampAudioVolume(savedSfxVolume));
    }

    private void Awake()
    {
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController3D>();
        }

        if (escapeMenuController == null) // [add]
        {
            escapeMenuController =
                FindFirstObjectByType<EscapeMenuController>(
                    FindObjectsInactive.Include); // [add]
        }

        ConfigureSliders();
    }

    private void OnEnable()
    {
        if (!hasInitialized) // [add]
        {
            ApplySavedSettings(); // [add]
            hasInitialized = true; // [add]
        }

        RefreshPendingValues();
    }

    private void OnDisable()
    {
        isRefreshing = false;
    }

    public void OnMouseSensitivityChanged(float value) // [add]
    {
        if (isRefreshing)
        {
            return;
        }

        pendingMouseSensitivity =
            PlayerController3D.ClampMouseSensitivity(value);

        if (mouseSensitivitySlider != null &&
            !Mathf.Approximately(mouseSensitivitySlider.value, pendingMouseSensitivity))
        {
            isRefreshing = true;
            mouseSensitivitySlider.SetValueWithoutNotify(pendingMouseSensitivity);
            isRefreshing = false;
        }

        RefreshMouseSensitivityText();
    }

    public void OnMasterVolumeChanged(float value) // [add]
    {
        if (isRefreshing)
        {
            return;
        }

        pendingMasterVolume = AudioSliderValueToVolume(value); // [change]

        if (masterVolumeSlider != null &&
            !Mathf.Approximately(
                masterVolumeSlider.value,
                VolumeToAudioSliderValue(pendingMasterVolume))) // [change]
        {
            isRefreshing = true;
            masterVolumeSlider.SetValueWithoutNotify(
                VolumeToAudioSliderValue(pendingMasterVolume)); // [change]
            isRefreshing = false;
        }

        RefreshMasterVolumeText();
    }

    public void OnBgmVolumeChanged(float value)
    {
        if (isRefreshing)
        {
            return;
        }

        pendingBgmVolume = AudioSliderValueToVolume(value); // [change]

        if (bgmVolumeSlider != null &&
            !Mathf.Approximately(
                bgmVolumeSlider.value,
                VolumeToAudioSliderValue(pendingBgmVolume))) // [change]
        {
            isRefreshing = true;
            bgmVolumeSlider.SetValueWithoutNotify(
                VolumeToAudioSliderValue(pendingBgmVolume)); // [change]
            isRefreshing = false;
        }

        RefreshBgmVolumeText();
    }

    public void OnSfxVolumeChanged(float value)
    {
        if (isRefreshing)
        {
            return;
        }

        pendingSfxVolume = AudioSliderValueToVolume(value); // [change]

        if (sfxVolumeSlider != null &&
            !Mathf.Approximately(
                sfxVolumeSlider.value,
                VolumeToAudioSliderValue(pendingSfxVolume))) // [change]
        {
            isRefreshing = true;
            sfxVolumeSlider.SetValueWithoutNotify(
                VolumeToAudioSliderValue(pendingSfxVolume)); // [change]
            isRefreshing = false;
        }

        RefreshSfxVolumeText();
    }

    public void Confirm() // [add]
    {
        ApplyPendingSettings();
        SavePendingSettings();
        CloseSettingsPanel(); // [add]
    }

    private void CloseSettingsPanel() // [add]
    {
        if (escapeMenuController == null)
        {
            escapeMenuController =
                FindFirstObjectByType<EscapeMenuController>(
                    FindObjectsInactive.Include);
        }

        if (escapeMenuController != null)
        {
            escapeMenuController.CloseSettings();
        }
    }

    private void ConfigureSliders() // [add]
    {
        if (mouseSensitivitySlider != null)
        {
            mouseSensitivitySlider.minValue = PlayerController3D.MinMouseSensitivity;
            mouseSensitivitySlider.maxValue = PlayerController3D.MaxMouseSensitivity;
            mouseSensitivitySlider.wholeNumbers = false;
        }

        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.minValue = 0f;
            masterVolumeSlider.maxValue = AudioVolumeSliderMax; // [change]
            masterVolumeSlider.wholeNumbers = true; // [change]
        }

        if (bgmVolumeSlider != null)
        {
            bgmVolumeSlider.minValue = 0f;
            bgmVolumeSlider.maxValue = AudioVolumeSliderMax; // [change]
            bgmVolumeSlider.wholeNumbers = true; // [change]
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.minValue = 0f;
            sfxVolumeSlider.maxValue = AudioVolumeSliderMax; // [change]
            sfxVolumeSlider.wholeNumbers = true; // [change]
        }
    }

    private void ApplySavedSettings() // [add]
    {
        pendingMouseSensitivity = PlayerPrefs.GetFloat(
            PlayerController3D.MouseSensitivityPrefsKey,
            PlayerController3D.DefaultMouseSensitivity);

        pendingMouseSensitivity =
            PlayerController3D.ClampMouseSensitivity(pendingMouseSensitivity);

        pendingMasterVolume = PlayerPrefs.GetFloat(
            MasterVolumePrefsKey,
            DefaultMasterVolume);

        pendingBgmVolume = PlayerPrefs.GetFloat(
            BgmVolumePrefsKey,
            DefaultBgmVolume);

        pendingSfxVolume = PlayerPrefs.GetFloat(
            SfxVolumePrefsKey,
            DefaultSfxVolume);

        pendingMasterVolume = ClampAudioVolume(pendingMasterVolume); // [change]
        pendingBgmVolume = ClampAudioVolume(pendingBgmVolume);
        pendingSfxVolume = ClampAudioVolume(pendingSfxVolume);

        ApplyPendingSettings();
    }

    private void RefreshPendingValues() // [add]
    {
        pendingMouseSensitivity = playerController != null
            ? playerController.MouseSensitivity
            : PlayerController3D.DefaultMouseSensitivity;

        pendingMouseSensitivity =
            PlayerController3D.ClampMouseSensitivity(pendingMouseSensitivity);

        if (SoundManager.Instance != null)
        {
            pendingMasterVolume =
                ClampAudioVolume(SoundManager.Instance.masterVolume);
            pendingBgmVolume =
                ClampAudioVolume(SoundManager.Instance.bgmVolume);
            pendingSfxVolume =
                ClampAudioVolume(SoundManager.Instance.sfxVolume);
        }
        else
        {
            pendingMasterVolume = PlayerPrefs.GetFloat(
                MasterVolumePrefsKey,
                DefaultMasterVolume);

            pendingBgmVolume = PlayerPrefs.GetFloat(
                BgmVolumePrefsKey,
                DefaultBgmVolume);

            pendingSfxVolume = PlayerPrefs.GetFloat(
                SfxVolumePrefsKey,
                DefaultSfxVolume);

            pendingMasterVolume = ClampAudioVolume(pendingMasterVolume);
            pendingBgmVolume = ClampAudioVolume(pendingBgmVolume);
            pendingSfxVolume = ClampAudioVolume(pendingSfxVolume);
        }

        RefreshControls();
    }

    private void ApplyPendingSettings() // [add]
    {
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController3D>();
        }

        if (playerController != null)
        {
            playerController.SetMouseSensitivity(pendingMouseSensitivity);
        }

        ApplyAudioVolumes(
            pendingMasterVolume,
            pendingBgmVolume,
            pendingSfxVolume);

        RefreshControls();
    }

    private void SavePendingSettings() // [add]
    {
        PlayerPrefs.SetFloat(
            PlayerController3D.MouseSensitivityPrefsKey,
            pendingMouseSensitivity);

        PlayerPrefs.SetFloat(
            MasterVolumePrefsKey,
            pendingMasterVolume);

        PlayerPrefs.SetFloat(
            BgmVolumePrefsKey,
            pendingBgmVolume);

        PlayerPrefs.SetFloat(
            SfxVolumePrefsKey,
            pendingSfxVolume);

        PlayerPrefs.Save();
    }

    private void RefreshControls() // [add]
    {
        isRefreshing = true;

        if (mouseSensitivitySlider != null)
        {
            mouseSensitivitySlider.SetValueWithoutNotify(
                pendingMouseSensitivity);
        }

        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.SetValueWithoutNotify(
                VolumeToAudioSliderValue(pendingMasterVolume)); // [change]
        }

        if (bgmVolumeSlider != null)
        {
            bgmVolumeSlider.SetValueWithoutNotify(
                VolumeToAudioSliderValue(pendingBgmVolume)); // [change]
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.SetValueWithoutNotify(
                VolumeToAudioSliderValue(pendingSfxVolume)); // [change]
        }

        isRefreshing = false;

        RefreshMouseSensitivityText();
        RefreshMasterVolumeText();
        RefreshBgmVolumeText();
        RefreshSfxVolumeText();
    }

    private void RefreshMouseSensitivityText() // [add]
    {
        if (mouseSensitivityValueText != null)
        {
            mouseSensitivityValueText.text =
                pendingMouseSensitivity.ToString("0.00");
        }
    }

    private void RefreshMasterVolumeText() // [add]
    {
        if (masterVolumeValueText != null)
        {
            masterVolumeValueText.text =
                $"{Mathf.RoundToInt(pendingMasterVolume * 100f)}%";
        }
    }

    private void RefreshBgmVolumeText()
    {
        if (bgmVolumeValueText != null)
        {
            bgmVolumeValueText.text =
                $"{Mathf.RoundToInt(pendingBgmVolume * 100f)}%";
        }
    }

    private void RefreshSfxVolumeText()
    {
        if (sfxVolumeValueText != null)
        {
            sfxVolumeValueText.text =
                $"{Mathf.RoundToInt(pendingSfxVolume * 100f)}%";
        }
    }

    private static void ApplyAudioVolumes(
        float masterVolume,
        float bgmVolume,
        float sfxVolume)
    {
        AudioListener.volume = 1f;

        if (SoundManager.Instance == null)
        {
            return;
        }

        SoundManager.Instance.SetMasterVolume(masterVolume);
        SoundManager.Instance.SetBgmVolume(bgmVolume);
        SoundManager.Instance.SetSfxVolume(sfxVolume);
    }

    private static float ClampAudioVolume(float value) // [add]
    {
        float steppedValue =
            Mathf.Round(value / AudioVolumeStep) * AudioVolumeStep; // [change]

        return Mathf.Clamp01(steppedValue);
    }

    private static float AudioSliderValueToVolume(float sliderValue) // [add]
    {
        return ClampAudioVolume(sliderValue * AudioVolumeStep);
    }

    private static float VolumeToAudioSliderValue(float volume) // [add]
    {
        return Mathf.RoundToInt(ClampAudioVolume(volume) / AudioVolumeStep);
    }
}
