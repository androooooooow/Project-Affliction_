using TMPro;
using UnityEngine;

namespace ProjectAffliction.MainMenu
{
    /// <summary>
    /// Controls Master Volume, Mouse Sensitivity, and Fullscreen settings
    /// with PlayerPrefs persistence and live console logging.
    /// </summary>
    public class SettingsUIController : MonoBehaviour
    {
        public const string MasterVolumePrefKey = "Settings_MasterVolume";
        public const string MouseSensitivityPrefKey = "Settings_MouseSensitivity";
        public const string FullscreenPrefKey = "Settings_Fullscreen";

        [Header("Controls")]
        [SerializeField] private UnityEngine.UI.Slider masterVolumeSlider;
        [SerializeField] private UnityEngine.UI.Slider mouseSensitivitySlider;
        [SerializeField] private UnityEngine.UI.Toggle fullscreenToggle;

        [Header("Value Labels")]
        [SerializeField] private TextMeshProUGUI masterVolumeValueText;
        [SerializeField] private TextMeshProUGUI mouseSensitivityValueText;

        private bool _isInitializing;

        private void Start()
        {
            LoadAndApplySettings();
        }

        public void LoadAndApplySettings()
        {
            _isInitializing = true;

            float savedVolume = PlayerPrefs.GetFloat(MasterVolumePrefKey, 0.8f);
            float savedSensitivity = PlayerPrefs.GetFloat(MouseSensitivityPrefKey, 0.25f);
            bool savedFullscreen = PlayerPrefs.GetInt(FullscreenPrefKey, Screen.fullScreen ? 1 : 0) == 1;

            AudioListener.volume = savedVolume;
            Screen.fullScreen = savedFullscreen;

            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.SetValueWithoutNotify(savedVolume);
            }

            if (mouseSensitivitySlider != null)
            {
                mouseSensitivitySlider.SetValueWithoutNotify(savedSensitivity);
            }

            if (fullscreenToggle != null)
            {
                fullscreenToggle.SetIsOnWithoutNotify(savedFullscreen);
            }

            UpdateVolumeLabel(savedVolume);
            UpdateSensitivityLabel(savedSensitivity);

            _isInitializing = false;
        }

        public void OnMasterVolumeChanged(float value)
        {
            float clamped = Mathf.Clamp01(value);
            AudioListener.volume = clamped;
            PlayerPrefs.SetFloat(MasterVolumePrefKey, clamped);
            PlayerPrefs.Save();
            UpdateVolumeLabel(clamped);

            if (!_isInitializing)
            {
                Debug.Log($"[SettingsUIController] Master Volume changed -> {Mathf.RoundToInt(clamped * 100f)}% (AudioListener.volume={AudioListener.volume:F2})");
            }
        }

        public void OnMouseSensitivityChanged(float value)
        {
            float clamped = Mathf.Clamp(value, 0.05f, 1.0f);
            PlayerPrefs.SetFloat(MouseSensitivityPrefKey, clamped);
            PlayerPrefs.Save();
            UpdateSensitivityLabel(clamped);

            if (!_isInitializing)
            {
                Debug.Log($"[SettingsUIController] Mouse Sensitivity changed -> {clamped:F2} (saved to PlayerPrefs)");
            }
        }

        public void OnFullscreenToggled(bool isFullscreen)
        {
            Screen.fullScreen = isFullscreen;
            PlayerPrefs.SetInt(FullscreenPrefKey, isFullscreen ? 1 : 0);
            PlayerPrefs.Save();

            if (!_isInitializing)
            {
                Debug.Log($"[SettingsUIController] Fullscreen toggled -> {isFullscreen} (Screen.fullScreen={Screen.fullScreen})");
            }
        }

        private void UpdateVolumeLabel(float value)
        {
            if (masterVolumeValueText != null)
            {
                masterVolumeValueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
            }
        }

        private void UpdateSensitivityLabel(float value)
        {
            if (mouseSensitivityValueText != null)
            {
                mouseSensitivityValueText.text = $"{value:F2}";
            }
        }
    }
}
