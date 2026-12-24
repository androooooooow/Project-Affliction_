using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectAffliction.Environment
{
    /// <summary>
    /// Smooth hinge-based door controller for single and double Door_Swing meshes.
    /// Supports pressing E to open/close when nearby, optional automatic proximity
    /// opening so walking and wheelchair players pass through smoothly without clipping,
    /// and paired double-door synchronization.
    /// </summary>
    [DisallowMultipleComponent]
    public class DoorSwingController : MonoBehaviour
    {
        [Header("Door State")]
        [SerializeField] private bool startOpen = false;
        [SerializeField] private bool isLocked = false;

        [Header("Swing Geometry")]
        [Tooltip("Degrees to rotate around local Y when opened.")]
        [SerializeField] private float openAngle = 95f;
        [Tooltip("Swing direction multiplier (+1 or -1).")]
        [SerializeField] private float swingDirection = 1f;
        [SerializeField, Range(1f, 20f)] private float swingSpeed = 6.5f;

        [Header("Interaction")]
        [SerializeField] private bool allowManualToggleWithE = true;
        [SerializeField] private float interactDistance = 2.6f;
        [SerializeField] private bool autoOpenOnApproach = true;
        [SerializeField] private float autoOpenDistance = 1.85f;
        [SerializeField] private float autoCloseDelay = 4.0f;

        [Header("Optional Paired Double Door")]
        [SerializeField] private DoorSwingController pairedDoor;

        private Quaternion _closedLocalRotation;
        private Quaternion _targetLocalRotation;
        private bool _isOpen;
        private float _currentAngle;
        private float _targetAngle;
        private float _autoCloseTimer;
        private Transform _playerTransform;
        private BoxCollider _doorCollider;

        public bool IsOpen => _isOpen;
        public bool IsLocked => isLocked;

        private void Awake()
        {
            _closedLocalRotation = transform.localRotation;
            _doorCollider = GetComponent<BoxCollider>();
            if (_doorCollider == null)
            {
                _doorCollider = GetComponentInChildren<BoxCollider>();
            }

            _isOpen = !isLocked && startOpen;
            _currentAngle = _isOpen ? openAngle * swingDirection : 0f;
            _targetAngle = _currentAngle;
            ApplyRotationImmediate();
        }

        private void Start()
        {
            FindPlayer();
        }

        private void Update()
        {
            if (!isLocked)
            {
                HandlePlayerInteraction();
            }

            // Smoothly interpolate hinge angle
            if (!Mathf.Approximately(_currentAngle, _targetAngle))
            {
                float blend = 1f - Mathf.Exp(-swingSpeed * Time.deltaTime);
                _currentAngle = Mathf.Lerp(_currentAngle, _targetAngle, blend);
                if (Mathf.Abs(_currentAngle - _targetAngle) < 0.25f)
                {
                    _currentAngle = _targetAngle;
                }

                ApplyRotationImmediate();

                // Prevent clipping/wedging while door leaf is actively sweeping past the player
                if (_doorCollider != null)
                {
                    bool activelySwinging = Mathf.Abs(_currentAngle - _targetAngle) > 2.0f;
                    _doorCollider.isTrigger = activelySwinging;
                }
            }
            else if (_doorCollider != null && _doorCollider.isTrigger)
            {
                _doorCollider.isTrigger = false;
            }
        }

        private void HandlePlayerInteraction()
        {
            if (_playerTransform == null)
            {
                FindPlayer();
                if (_playerTransform == null) return;
            }

            // Use horizontal distance to door center (0.6m along local -X from hinge)
            Vector3 doorCenter = transform.TransformPoint(new Vector3(-0.6f, 1.0f, 0f));
            Vector3 playerPos = _playerTransform.position;

            // Only react to doors on the same floor (vertical tolerance ~2.2m)
            if (Mathf.Abs(playerPos.y - transform.position.y) > 2.2f)
            {
                return;
            }

            Vector2 dXZ = new Vector2(playerPos.x - doorCenter.x, playerPos.z - doorCenter.z);
            float dist = dXZ.magnitude;

            if (allowManualToggleWithE && dist <= interactDistance)
            {
                Keyboard kb = Keyboard.current;
                if (kb != null && kb.eKey.wasPressedThisFrame)
                {
                    SetOpen(!_isOpen, syncPair: true);
                    _autoCloseTimer = 0f;
                    return;
                }
            }

            if (autoOpenOnApproach)
            {
                if (dist <= autoOpenDistance)
                {
                    if (!_isOpen)
                    {
                        SetOpen(true, syncPair: true);
                    }
                    _autoCloseTimer = autoCloseDelay;
                }
                else if (_isOpen && _autoCloseTimer > 0f && dist > autoOpenDistance + 1.1f)
                {
                    _autoCloseTimer -= Time.deltaTime;
                    if (_autoCloseTimer <= 0f)
                    {
                        SetOpen(false, syncPair: true);
                    }
                }
            }
        }

        public void SetOpen(bool open, bool syncPair = false)
        {
            if (isLocked && open)
            {
                return;
            }

            _isOpen = open;
            _targetAngle = _isOpen ? openAngle * swingDirection : 0f;

            if (syncPair && pairedDoor != null && pairedDoor != this)
            {
                pairedDoor.SetOpen(open, syncPair: false);
            }
        }

        private void ApplyRotationImmediate()
        {
            _targetLocalRotation = _closedLocalRotation * Quaternion.Euler(0f, _currentAngle, 0f);
            transform.localRotation = _targetLocalRotation;
        }

        private void FindPlayer()
        {
            var playerGo = GameObject.Find("Player");
            if (playerGo != null)
            {
                _playerTransform = playerGo.transform;
            }
        }
    }
}
