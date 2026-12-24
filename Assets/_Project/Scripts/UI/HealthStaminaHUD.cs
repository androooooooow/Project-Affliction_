using ProjectAffliction.Player;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectAffliction.UI
{
    /// <summary>
    /// Frameless Top-Left Health & Stamina HUD (no dark background boxes).
    /// Displays 5 crisp red Heart icons (20 HP each = 100 HP) with smooth fill over empty outlines,
    /// plus a sleek thin Stamina bar with a bolt icon underneath that fades subtly when full.
    /// </summary>
    [DisallowMultipleComponent]
    public class HealthStaminaHUD : MonoBehaviour
    {
        [Header("Player Source")]
        [SerializeField] private PlayerStats playerStats;

        [Header("5 Heart Icons (20 HP per heart)")]
        [SerializeField] private Image[] heartFillImages;

        [Header("Frameless Stamina Bar")]
        [SerializeField] private CanvasGroup staminaCanvasGroup;
        [SerializeField] private Image staminaFillImage;
        [SerializeField] private Image staminaBoltIcon;

        [Header("Colors & Fade")]
        [SerializeField] private Color heartFullColor = new Color(0.84f, 0.14f, 0.14f, 1f);
        [SerializeField] private Color staminaNormalColor = new Color(0.95f, 0.80f, 0.34f, 0.95f);
        [SerializeField] private Color staminaExhaustedColor = new Color(0.82f, 0.28f, 0.20f, 0.95f);
        [SerializeField, Range(0f, 1f)] private float fullStaminaAlpha = 0.28f;
        [SerializeField] private float fadeSpeed = 5f;

        private float _targetStaminaAlpha = 0.28f;

        private void Awake()
        {
            if (playerStats == null)
            {
                playerStats = FindFirstObjectByType<PlayerStats>();
            }
        }

        private void OnEnable()
        {
            if (playerStats != null)
            {
                playerStats.OnHealthChanged += HandleHealthChanged;
                playerStats.OnStaminaChanged += HandleStaminaChanged;
            }
        }

        private void Start()
        {
            if (playerStats != null)
            {
                HandleHealthChanged(playerStats.CurrentHealth, playerStats.MaxHealth);
                HandleStaminaChanged(playerStats.CurrentStamina, playerStats.MaxStamina);
            }
            if (staminaCanvasGroup != null)
            {
                staminaCanvasGroup.alpha = _targetStaminaAlpha;
            }
        }

        private void OnDisable()
        {
            if (playerStats != null)
            {
                playerStats.OnHealthChanged -= HandleHealthChanged;
                playerStats.OnStaminaChanged -= HandleStaminaChanged;
            }
        }

        private void Update()
        {
            if (staminaCanvasGroup != null && !Mathf.Approximately(staminaCanvasGroup.alpha, _targetStaminaAlpha))
            {
                staminaCanvasGroup.alpha = Mathf.MoveTowards(staminaCanvasGroup.alpha, _targetStaminaAlpha, fadeSpeed * Time.unscaledDeltaTime);
            }
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (heartFillImages == null || heartFillImages.Length == 0) return;

            float hpPerHeart = max / heartFillImages.Length; // 20 HP per heart for 5 hearts
            for (int i = 0; i < heartFillImages.Length; i++)
            {
                if (heartFillImages[i] == null) continue;
                float heartMin = i * hpPerHeart;
                float fill = Mathf.Clamp01((current - heartMin) / hpPerHeart);
                heartFillImages[i].fillAmount = fill;
                heartFillImages[i].color = heartFullColor;
            }
        }

        private void HandleStaminaChanged(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            bool exhausted = playerStats != null && playerStats.IsExhausted;
            Color activeCol = exhausted ? staminaExhaustedColor : staminaNormalColor;

            if (staminaFillImage != null)
            {
                staminaFillImage.fillAmount = ratio;
                staminaFillImage.color = activeCol;
            }
            if (staminaBoltIcon != null)
            {
                staminaBoltIcon.color = activeCol;
            }

            _targetStaminaAlpha = (ratio >= 0.995f && !exhausted) ? fullStaminaAlpha : 1.0f;
        }
    }
}
