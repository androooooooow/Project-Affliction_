using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectAffliction.UI
{
    /// <summary>
    /// Controls the Main Menu buttons, scene loading, and status feedback.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Scene Navigation")]
        [SerializeField] private string singlePlayerSceneName = "Gameplay";

        [Header("Buttons")]
        [SerializeField] private UnityEngine.UI.Button singlePlayerButton;
        [SerializeField] private UnityEngine.UI.Button multiplayerButton;
        [SerializeField] private UnityEngine.UI.Button settingsButton;
        [SerializeField] private UnityEngine.UI.Button shopsButton;

        [Header("Feedback")]
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private float statusDisplayDuration = 2.5f;

        private Coroutine _statusCoroutine;

        private void Awake()
        {
            if (singlePlayerButton != null)
            {
                singlePlayerButton.onClick.AddListener(OnSinglePlayerClicked);
            }

            if (multiplayerButton != null)
            {
                multiplayerButton.onClick.AddListener(OnMultiplayerClicked);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.AddListener(OnSettingsClicked);
            }

            if (shopsButton != null)
            {
                shopsButton.onClick.AddListener(OnShopsClicked);
            }

            if (statusText != null)
            {
                statusText.text = string.Empty;
                Color c = statusText.color;
                c.a = 0f;
                statusText.color = c;
            }
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
        }

        private void OnDestroy()
        {
            if (singlePlayerButton != null)
            {
                singlePlayerButton.onClick.RemoveListener(OnSinglePlayerClicked);
            }

            if (multiplayerButton != null)
            {
                multiplayerButton.onClick.RemoveListener(OnMultiplayerClicked);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveListener(OnSettingsClicked);
            }

            if (shopsButton != null)
            {
                shopsButton.onClick.RemoveListener(OnShopsClicked);
            }
        }

        public void OnSinglePlayerClicked()
        {
            if (string.IsNullOrWhiteSpace(singlePlayerSceneName))
            {
                Debug.LogWarning("[MainMenuController] Single Player scene name is empty.", this);
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(singlePlayerSceneName))
            {
                string msg = $"Scene '{singlePlayerSceneName}' is not in Build Profiles / Build Settings.";
                Debug.LogError($"[MainMenuController] {msg}", this);
                ShowStatus(msg);
                return;
            }

            Debug.Log($"[MainMenuController] Loading scene: {singlePlayerSceneName}", this);
            SceneManager.LoadScene(singlePlayerSceneName);
        }

        public void OnMultiplayerClicked()
        {
            Debug.Log("[MainMenuController] Multiplayer clicked.", this);
            ShowStatus("MULTIPLAYER — COMING SOON");
        }

        public void OnSettingsClicked()
        {
            Debug.Log("[MainMenuController] Settings clicked.", this);
            ShowStatus("SETTINGS — COMING SOON");
        }

        public void OnShopsClicked()
        {
            Debug.Log("[MainMenuController] Shops clicked.", this);
            ShowStatus("SHOPS — COMING SOON");
        }

        private void ShowStatus(string message)
        {
            if (statusText == null)
            {
                return;
            }

            if (_statusCoroutine != null)
            {
                StopCoroutine(_statusCoroutine);
            }

            _statusCoroutine = StartCoroutine(ShowStatusRoutine(message));
        }

        private IEnumerator ShowStatusRoutine(string message)
        {
            statusText.text = message;
            SetStatusAlpha(0.85f);

            yield return new WaitForSecondsRealtime(statusDisplayDuration);

            float fadeTime = 0.5f;
            float elapsed = 0f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.unscaledDeltaTime;
                SetStatusAlpha(Mathf.Lerp(0.85f, 0f, elapsed / fadeTime));
                yield return null;
            }

            SetStatusAlpha(0f);
            statusText.text = string.Empty;
            _statusCoroutine = null;
        }

        private void SetStatusAlpha(float alpha)
        {
            Color c = statusText.color;
            c.a = alpha;
            statusText.color = c;
        }
    }
}
