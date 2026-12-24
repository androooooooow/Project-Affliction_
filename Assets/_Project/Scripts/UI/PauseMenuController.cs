using ProjectAffliction.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProjectAffliction.UI
{
    /// <summary>
    /// Controls the ESC Pause Menu (top UI layer, always visible above BlindOverlay).
    /// Provides Resume, Settings (Volume & Mouse Sensitivity saved to PlayerPrefs),
    /// Exit to Main Menu (restores Time.timeScale = 1f and AudioListener.volume = 1f),
    /// and Exit to Desktop (works in both built Player and Unity Editor).
    /// </summary>
    [DisallowMultipleComponent]
    public class PauseMenuController : MonoBehaviour
    {
        private const string MasterVolumePrefKey = "Settings_MasterVolume";
        private const string MouseSensitivityPrefKey = "Settings_MouseSensitivity";

        [Header("Scene Navigation")]
        [SerializeField] private string mainMenuSceneName = "Menu";

        [Header("Panels")]
        [SerializeField] private GameObject pauseMenuPanel;
        [SerializeField] private GameObject mainPauseButtonsGroup;
        [SerializeField] private GameObject settingsSubPanel;
        [SerializeField] private GameObject crosshairObject;

        [Header("Settings Controls")]
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private TextMeshProUGUI volumeValueText;
        [SerializeField] private TextMeshProUGUI sensitivityValueText;

        [Header("Player References")]
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerCharacterSpawner characterSpawner;

        private bool _isPaused;

        public bool IsPaused => _isPaused;

        private void Awake()
        {
            if (playerMovement == null)
            {
                playerMovement = FindFirstObjectByType<PlayerMovement>();
            }
            if (characterSpawner == null)
            {
                characterSpawner = FindFirstObjectByType<PlayerCharacterSpawner>();
            }
        }

        private void Start()
        {
            LoadSettingsIntoUI();
            SetPaused(false);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (_isPaused && settingsSubPanel != null && settingsSubPanel.activeSelf)
                {
                    CloseSettingsPanel();
                }
                else
                {
                    SetPaused(!_isPaused);
                }
            }
        }

        public void SetPaused(bool paused)
        {
            _isPaused = paused;
            Time.timeScale = _isPaused ? 0f : 1f;

            if (pauseMenuPanel != null)
            {
                pauseMenuPanel.SetActive(_isPaused);
            }

            if (_isPaused)
            {
                if (mainPauseButtonsGroup != null) mainPauseButtonsGroup.SetActive(true);
                if (settingsSubPanel != null) settingsSubPanel.SetActive(false);
            }

            if (crosshairObject != null)
            {
                crosshairObject.SetActive(!_isPaused);
            }

            if (playerMovement != null)
            {
                playerMovement.SetPaused(_isPaused);
            }
            else
            {
                Cursor.lockState = _isPaused ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = _isPaused;
            }
        }

        public void OnResumeClicked()
        {
            SetPaused(false);
        }

        public void OnSettingsClicked()
        {
            LoadSettingsIntoUI();
            if (mainPauseButtonsGroup != null) mainPauseButtonsGroup.SetActive(false);
            if (settingsSubPanel != null) settingsSubPanel.SetActive(true);
        }

        public void CloseSettingsPanel()
        {
            if (settingsSubPanel != null) settingsSubPanel.SetActive(false);
            if (mainPauseButtonsGroup != null) mainPauseButtonsGroup.SetActive(true);
        }

        public void OnVolumeSliderChanged(float value)
        {
            float clamped = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MasterVolumePrefKey, clamped);
            PlayerPrefs.Save();

            bool isDeaf = characterSpawner != null &&
                          characterSpawner.ActiveAffliction != null &&
                          characterSpawner.ActiveAffliction.IsDeaf;
            if (!isDeaf)
            {
                AudioListener.volume = clamped;
            }

            if (volumeValueText != null)
            {
                volumeValueText.text = $"{Mathf.RoundToInt(clamped * 100f)}%";
            }
        }

        public void OnSensitivitySliderChanged(float value)
        {
            float clamped = Mathf.Clamp(value, 0.05f, 1.0f);
            PlayerPrefs.SetFloat(MouseSensitivityPrefKey, clamped);
            PlayerPrefs.Save();

            if (playerMovement != null)
            {
                playerMovement.SetMouseSensitivity(clamped);
            }

            if (sensitivityValueText != null)
            {
                sensitivityValueText.text = $"{clamped:F2}";
            }
        }

        public void OnExitToMainMenuClicked()
        {
            Time.timeScale = 1f;
            AudioListener.volume = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (!string.IsNullOrWhiteSpace(mainMenuSceneName) && Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
            else
            {
                Debug.LogWarning($"[PauseMenuController] Scene '{mainMenuSceneName}' not found in Build Settings.");
            }
        }

        public void OnExitToDesktopClicked()
        {
            Time.timeScale = 1f;
            AudioListener.volume = 1f;
            Debug.Log("[PauseMenuController] Exit to Desktop clicked.");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void LoadSettingsIntoUI()
        {
            float vol = PlayerPrefs.GetFloat(MasterVolumePrefKey, 0.85f);
            float sens = PlayerPrefs.GetFloat(MouseSensitivityPrefKey, 0.20f);

            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(vol);
            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(sens);
            if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(vol * 100f)}%";
            if (sensitivityValueText != null) sensitivityValueText.text = $"{sens:F2}";
        }
    }
}
