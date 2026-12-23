using UnityEngine;

namespace ProjectAffliction.Environment
{
    /// <summary>
    /// Controls horror interior lighting in either Steady Dim mode
    /// or Blink / Faulty Fluorescent mode with irregular flickers,
    /// intensity dips, and brief blackouts.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Light))]
    public class FlickeringLight : MonoBehaviour
    {
        public enum LightBehaviorMode
        {
            SteadyDim = 0,
            FaultyFluorescent = 1
        }

        [Header("Mode")]
        [SerializeField] private LightBehaviorMode mode = LightBehaviorMode.FaultyFluorescent;

        [Header("Steady Dim Settings")]
        [Tooltip("Constant low eerie intensity when in SteadyDim mode.")]
        [SerializeField, Min(0f)] private float steadyIntensity = 1.6f;

        [Header("Faulty Fluorescent Settings")]
        [SerializeField, Min(0f)] private float minIntensity = 0.08f;
        [SerializeField, Min(0f)] private float maxIntensity = 2.6f;

        [Tooltip("Higher values produce faster irregular tube flickers.")]
        [SerializeField, Range(0.5f, 40f)] private float flickerSpeed = 10f;

        [Tooltip("Probability that a state change drops into a brief complete blackout.")]
        [SerializeField, Range(0f, 0.8f)] private float blackoutChance = 0.22f;

        [Tooltip("Probability that a state change dips sharply without turning fully off.")]
        [SerializeField, Range(0f, 0.8f)] private float dipChance = 0.35f;

        [SerializeField, Min(0.02f)] private float minBlackoutDuration = 0.05f;
        [SerializeField, Min(0.03f)] private float maxBlackoutDuration = 0.40f;

        [Tooltip("How quickly intensity snaps toward the target flicker level.")]
        [SerializeField, Range(1f, 60f)] private float responseSharpness = 28f;

        private Light _light;
        private float _targetIntensity;
        private float _stateTimer;
        private float _noiseOffset;
        private bool _inBlackout;

        public LightBehaviorMode Mode
        {
            get => mode;
            set
            {
                mode = value;
                ApplyImmediateState();
            }
        }

        private void Awake()
        {
            _light = GetComponent<Light>();
            _noiseOffset = Random.Range(0f, 1000f);
            ApplyImmediateState();
        }

        private void OnEnable()
        {
            if (_light == null)
            {
                _light = GetComponent<Light>();
            }
            ApplyImmediateState();
        }

        private void Update()
        {
            if (_light == null)
            {
                return;
            }

            if (mode == LightBehaviorMode.SteadyDim)
            {
                _light.intensity = steadyIntensity;
                return;
            }

            float dt = Time.deltaTime;
            _stateTimer -= dt;

            if (_stateTimer <= 0f)
            {
                ChooseNextFluorescentState();
            }

            if (_inBlackout)
            {
                _light.intensity = Mathf.Lerp(_light.intensity, 0f, 1f - Mathf.Exp(-responseSharpness * 1.5f * dt));
            }
            else
            {
                float buzz = (Mathf.PerlinNoise(_noiseOffset, Time.time * flickerSpeed) - 0.5f) * 0.30f;
                float desired = Mathf.Clamp(_targetIntensity + buzz * (maxIntensity - minIntensity), 0f, maxIntensity);
                float blend = 1f - Mathf.Exp(-responseSharpness * dt);
                _light.intensity = Mathf.Lerp(_light.intensity, desired, blend);
            }
        }

        private void ApplyImmediateState()
        {
            if (_light == null)
            {
                return;
            }

            if (mode == LightBehaviorMode.SteadyDim)
            {
                _inBlackout = false;
                _targetIntensity = steadyIntensity;
                _light.intensity = steadyIntensity;
            }
            else
            {
                _inBlackout = false;
                _targetIntensity = Mathf.Lerp(minIntensity, maxIntensity, 0.75f);
                _light.intensity = _targetIntensity;
                _stateTimer = Random.Range(0.05f, 0.6f);
            }
        }

        private void ChooseNextFluorescentState()
        {
            float roll = Random.value;
            float speedScale = 10f / Mathf.Max(0.5f, flickerSpeed);

            if (roll < blackoutChance)
            {
                _inBlackout = true;
                _targetIntensity = 0f;
                _stateTimer = Random.Range(minBlackoutDuration, maxBlackoutDuration) * Mathf.Clamp(speedScale, 0.35f, 2.5f);
            }
            else if (roll < blackoutChance + dipChance)
            {
                _inBlackout = false;
                _targetIntensity = Random.Range(minIntensity, Mathf.Lerp(minIntensity, maxIntensity, 0.42f));
                _stateTimer = Random.Range(0.04f, 0.22f) * speedScale;
            }
            else
            {
                _inBlackout = false;
                _targetIntensity = Random.Range(Mathf.Lerp(minIntensity, maxIntensity, 0.65f), maxIntensity);
                // Occasional longer stable stretch before the next erratic burst
                bool holdMoment = Random.value < 0.30f;
                _stateTimer = (holdMoment ? Random.Range(0.45f, 1.80f) : Random.Range(0.06f, 0.28f)) * speedScale;
            }
        }

        private void OnValidate()
        {
            if (maxIntensity < minIntensity)
            {
                maxIntensity = minIntensity;
            }
            if (maxBlackoutDuration < minBlackoutDuration)
            {
                maxBlackoutDuration = minBlackoutDuration;
            }
        }
    }
}
