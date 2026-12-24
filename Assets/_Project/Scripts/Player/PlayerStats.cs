using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectAffliction.Player
{
    /// <summary>
    /// Manages player Health (0..100) and Stamina (0..100) with sprint exhaustion,
    /// 1.5s stamina regeneration delay, UI events, and debug test keys (K = damage, H = heal).
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerStats : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField] private float currentHealth = 100f;

        [Header("Stamina")]
        [SerializeField, Min(1f)] private float maxStamina = 100f;
        [SerializeField] private float currentStamina = 100f;
        [SerializeField, Min(1f)] private float sprintDrainPerSecond = 24f;
        [SerializeField, Min(0f)] private float staminaRegenDelay = 1.5f;
        [SerializeField, Min(1f)] private float staminaRegenPerSecond = 18f;
        [Tooltip("Minimum stamina required after exhaustion before sprinting is allowed again.")]
        [SerializeField, Range(1f, 40f)] private float exhaustRecoveryThreshold = 15f;

        [Header("Debug Test Keys")]
        [SerializeField] private bool enableDebugKeys = true;
        [SerializeField] private float debugDamageAmount = 15f;
        [SerializeField] private float debugHealAmount = 15f;

        public event Action<float, float> OnHealthChanged;
        public event Action<float, float> OnStaminaChanged;
        public event Action OnPlayerDied;

        private float _regenDelayTimer;
        private bool _isExhausted;
        private bool _isDead;
        private bool _sprintedThisFrame;

        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public float MaxStamina => maxStamina;
        public float CurrentStamina => currentStamina;
        public bool IsDead => _isDead;
        public bool IsExhausted => _isExhausted;
        public bool CanSprint => !_isDead && !_isExhausted && currentStamina > 0.01f;

        private void Awake()
        {
            currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
            currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
            _isDead = currentHealth <= 0f;
        }

        private void Start()
        {
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            HandleDebugKeys();
            UpdateStaminaRegen(Time.deltaTime);
            _sprintedThisFrame = false;
        }

        private void HandleDebugKeys()
        {
            if (!enableDebugKeys) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.kKey.wasPressedThisFrame)
            {
                TakeDamage(debugDamageAmount);
            }
            if (kb.hKey.wasPressedThisFrame)
            {
                Heal(debugHealAmount);
            }
        }

        public void TakeDamage(float amount)
        {
            if (_isDead || amount <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            Debug.Log($"[PlayerStats] Took {amount:F0} damage -> HP: {currentHealth:F0}/{maxHealth:F0}");
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (currentHealth <= 0f)
            {
                _isDead = true;
                Debug.Log("[PlayerStats] Player has died.");
                OnPlayerDied?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (amount <= 0f) return;

            float previous = currentHealth;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            if (_isDead && currentHealth > 0f)
            {
                _isDead = false;
            }

            if (!Mathf.Approximately(previous, currentHealth))
            {
                Debug.Log($"[PlayerStats] Healed {amount:F0} HP -> HP: {currentHealth:F0}/{maxHealth:F0}");
                OnHealthChanged?.Invoke(currentHealth, maxHealth);
            }
        }

        /// <summary>
        /// Attempts to drain stamina for sprinting this frame. Returns true if sprint is allowed.
        /// </summary>
        public bool TryConsumeSprintStamina(float deltaTime)
        {
            if (!CanSprint)
            {
                return false;
            }

            _sprintedThisFrame = true;
            _regenDelayTimer = staminaRegenDelay;

            float previous = currentStamina;
            currentStamina = Mathf.Max(0f, currentStamina - sprintDrainPerSecond * deltaTime);

            if (currentStamina <= 0f)
            {
                _isExhausted = true;
                Debug.Log("[PlayerStats] Stamina depleted! Sprint locked until regeneration.");
            }

            if (!Mathf.Approximately(previous, currentStamina))
            {
                OnStaminaChanged?.Invoke(currentStamina, maxStamina);
            }

            return true;
        }

        private void UpdateStaminaRegen(float deltaTime)
        {
            if (_sprintedThisFrame)
            {
                return;
            }

            if (_regenDelayTimer > 0f)
            {
                _regenDelayTimer -= deltaTime;
                return;
            }

            if (currentStamina < maxStamina)
            {
                float previous = currentStamina;
                currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenPerSecond * deltaTime);

                if (_isExhausted && currentStamina >= Mathf.Min(exhaustRecoveryThreshold, maxStamina))
                {
                    _isExhausted = false;
                }

                if (!Mathf.Approximately(previous, currentStamina))
                {
                    OnStaminaChanged?.Invoke(currentStamina, maxStamina);
                }
            }
            else if (_isExhausted)
            {
                _isExhausted = false;
            }
        }
    }
}
