using ProjectAffliction.Afflictions;
using ProjectAffliction.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ProjectAffliction.UI
{
    /// <summary>
    /// Frameless Bottom-Left Player Mic Indicator (floating Mic icon + tiny "[V]" label).
    /// Press 'V' to toggle ON (green) / MUTED (grey); permanently locked red crossed-out
    /// when the active character has MuteAffliction (CanSpeak == false).
    /// </summary>
    [DisallowMultipleComponent]
    public class MicHUD : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerCharacterSpawner characterSpawner;
        [SerializeField] private Image micIconImage;
        [SerializeField] private TextMeshProUGUI keyHintText;

        [Header("Sprites")]
        [SerializeField] private Sprite micOnSprite;
        [SerializeField] private Sprite micMutedSprite;
        [SerializeField] private Sprite micLockedSprite;

        [Header("Colors")]
        [SerializeField] private Color micOnColor = new Color(0.28f, 0.90f, 0.44f, 0.95f);
        [SerializeField] private Color micMutedColor = new Color(0.62f, 0.65f, 0.63f, 0.72f);
        [SerializeField] private Color micLockedColor = new Color(0.88f, 0.22f, 0.20f, 0.95f);

        private bool _canSpeak = true;
        private bool _isMicOn = false;

        public bool IsMicOn => _isMicOn;
        public bool CanSpeak => _canSpeak;

        private void Awake()
        {
            if (characterSpawner == null)
            {
                characterSpawner = FindFirstObjectByType<PlayerCharacterSpawner>();
            }
        }

        private void OnEnable()
        {
            if (characterSpawner != null)
            {
                characterSpawner.OnAfflictionActivated += HandleAfflictionActivated;
            }
        }

        private void Start()
        {
            if (characterSpawner != null && characterSpawner.ActiveAffliction != null)
            {
                HandleAfflictionActivated(characterSpawner.ActiveAffliction);
            }
            else
            {
                RefreshVisuals();
            }
        }

        private void OnDisable()
        {
            if (characterSpawner != null)
            {
                characterSpawner.OnAfflictionActivated -= HandleAfflictionActivated;
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.vKey.wasPressedThisFrame)
            {
                ToggleMic();
            }
        }

        private void HandleAfflictionActivated(BaseAffliction affliction)
        {
            _canSpeak = affliction == null || affliction.CanSpeak;
            if (!_canSpeak)
            {
                _isMicOn = false;
            }
            RefreshVisuals();
        }

        public void ToggleMic()
        {
            if (!_canSpeak)
            {
                _isMicOn = false;
                Debug.Log("Mute character cannot speak");
                RefreshVisuals();
                return;
            }

            _isMicOn = !_isMicOn;
            Debug.Log($"[MicHUD] Mic -> {(_isMicOn ? "ON" : "MUTED")}");
            RefreshVisuals();
        }

        private void RefreshVisuals()
        {
            if (micIconImage == null) return;

            if (!_canSpeak)
            {
                if (micLockedSprite != null) micIconImage.sprite = micLockedSprite;
                micIconImage.color = micLockedColor;
                if (keyHintText != null)
                {
                    keyHintText.text = "[V]";
                    keyHintText.color = micLockedColor;
                }
            }
            else if (_isMicOn)
            {
                if (micOnSprite != null) micIconImage.sprite = micOnSprite;
                micIconImage.color = micOnColor;
                if (keyHintText != null)
                {
                    keyHintText.text = "[V]";
                    keyHintText.color = micOnColor;
                }
            }
            else
            {
                if (micMutedSprite != null) micIconImage.sprite = micMutedSprite;
                micIconImage.color = micMutedColor;
                if (keyHintText != null)
                {
                    keyHintText.text = "[V]";
                    keyHintText.color = micMutedColor;
                }
            }
        }
    }
}
