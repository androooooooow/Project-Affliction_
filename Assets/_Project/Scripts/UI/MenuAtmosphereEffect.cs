using UnityEngine;

namespace ProjectAffliction.UI
{
    /// <summary>
    /// Adds subtle horror ambience to the Menu scene: gentle camera breathing sway
    /// and occasional fluorescent tube flicker.
    /// </summary>
    public class MenuAtmosphereEffect : MonoBehaviour
    {
        [Header("Camera Sway")]
        [SerializeField] private Transform targetCamera;
        [SerializeField] private float swayPositionAmount = 0.014f;
        [SerializeField] private float swayRotationAmount = 0.22f;
        [SerializeField] private float swayFrequency = 0.42f;

        [Header("Fluorescent Flicker")]
        [SerializeField] private Light flickeringLight;
        [SerializeField] private float flickerChancePerSecond = 0.35f;
        [SerializeField] private float minIntensityMultiplier = 0.32f;

        private Vector3 _baseCamPos;
        private Quaternion _baseCamRot;
        private float _baseLightIntensity;
        private float _flickerTimer;
        private float _currentMultiplier = 1f;

        private void Start()
        {
            if (targetCamera == null && Camera.main != null)
            {
                targetCamera = Camera.main.transform;
            }

            if (targetCamera != null)
            {
                _baseCamPos = targetCamera.localPosition;
                _baseCamRot = targetCamera.localRotation;
            }

            if (flickeringLight != null)
            {
                _baseLightIntensity = flickeringLight.intensity;
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime;

            if (targetCamera != null)
            {
                float x = Mathf.Sin(t * swayFrequency) * swayPositionAmount;
                float y = Mathf.Cos(t * swayFrequency * 0.73f) * swayPositionAmount * 0.65f;
                targetCamera.localPosition = _baseCamPos + new Vector3(x, y, 0f);

                float pitch = Mathf.Sin(t * swayFrequency * 0.61f) * swayRotationAmount;
                float yaw = Mathf.Cos(t * swayFrequency * 0.47f) * swayRotationAmount;
                targetCamera.localRotation = _baseCamRot * Quaternion.Euler(pitch, yaw, 0f);
            }

            if (flickeringLight != null)
            {
                if (_flickerTimer > 0f)
                {
                    _flickerTimer -= Time.unscaledDeltaTime;
                    float noise = Mathf.PerlinNoise(t * 42f, 0.37f);
                    _currentMultiplier = noise < 0.45f ? minIntensityMultiplier : 1f;
                }
                else
                {
                    _currentMultiplier = Mathf.Lerp(_currentMultiplier, 1f, Time.unscaledDeltaTime * 18f);
                    if (Random.value < flickerChancePerSecond * Time.unscaledDeltaTime)
                    {
                        _flickerTimer = Random.Range(0.08f, 0.28f);
                    }
                }

                flickeringLight.intensity = _baseLightIntensity * _currentMultiplier;
            }
        }
    }
}
