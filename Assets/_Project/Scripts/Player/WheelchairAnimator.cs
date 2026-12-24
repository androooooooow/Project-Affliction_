using UnityEngine;

namespace ProjectAffliction.Player
{
    /// <summary>
    /// Applies subtle rolling wheel / chassis tilt feedback for the Wheelchair character model
    /// based on horizontal CharacterController velocity (ready for multiplayer/remote player views).
    /// </summary>
    [DisallowMultipleComponent]
    public class WheelchairAnimator : MonoBehaviour
    {
        [SerializeField] private CharacterController controller;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float rollBobAmplitude = 0.012f;
        [SerializeField] private float rollBobFrequency = 6.5f;
        [SerializeField] private float maxPitchTilt = 2.0f;

        private float _distancePhase;
        private Vector3 _baseLocalPos;
        private bool _initialized;

        private void Awake()
        {
            if (controller == null)
            {
                controller = GetComponentInParent<CharacterController>();
            }
        }

        public void BindVisual(Transform targetVisual)
        {
            visualRoot = targetVisual;
            if (visualRoot != null)
            {
                _baseLocalPos = visualRoot.localPosition;
                _initialized = true;
            }
        }

        private void LateUpdate()
        {
            if (!_initialized || visualRoot == null || controller == null || Time.timeScale <= 0f)
            {
                return;
            }

            Vector3 horizVel = controller.velocity;
            horizVel.y = 0f;
            float speed = horizVel.magnitude;

            if (speed > 0.05f)
            {
                _distancePhase += speed * Time.deltaTime * rollBobFrequency;
                float bob = Mathf.Sin(_distancePhase) * rollBobAmplitude;
                visualRoot.localPosition = _baseLocalPos + new Vector3(0f, bob, 0f);
            }
            else
            {
                visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, _baseLocalPos, Time.deltaTime * 10f);
            }
        }
    }
}
