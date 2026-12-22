using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectAffliction.Player
{
    /// <summary>
    /// First-person player movement and look controller using Unity's CharacterController
    /// and the Input System (defaulting to Project-Wide InputSystem_Actions).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Input")]
        [Tooltip("Optional override. Leave empty to use the project-wide InputSystem_Actions asset.")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";

        [Header("References")]
        [Tooltip("Transform pitched up/down for vertical look (typically the child Main Camera).")]
        [SerializeField] private Transform cameraPivot;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 4.0f;
        [SerializeField] private float sprintSpeed = 6.5f;
        [SerializeField] private float crouchSpeed = 2.2f;
        [SerializeField] private float speedSmoothRate = 12.0f;
        [SerializeField] private float gravity = -19.62f;
        [SerializeField] private float jumpHeight = 1.2f;
        [SerializeField] private float groundedStickVelocity = -2.0f;

        [Header("Crouch")]
        [SerializeField] private bool toggleCrouch = true;
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchingHeight = 1.1f;
        [SerializeField] private float crouchTransitionSpeed = 10.0f;
        [SerializeField] private LayerMask ceilingCheckLayers = ~0;

        [Header("Look")]
        [SerializeField] private float mouseSensitivity = 0.15f;
        [SerializeField] private float gamepadLookSpeed = 140.0f;
        [SerializeField] private float minPitch = -85.0f;
        [SerializeField] private float maxPitch = 85.0f;
        [SerializeField] private bool invertY;
        [SerializeField] private bool lockCursorOnStart = true;

        private CharacterController _controller;
        private InputActionMap _playerMap;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _sprintAction;
        private InputAction _jumpAction;
        private InputAction _crouchAction;
        private bool _ownsActionMapLifecycle;

        private float _pitch;
        private float _verticalVelocity;
        private Vector3 _horizontalVelocity;
        private bool _isCrouching;
        private float _baseFootOffsetY;
        private float _standingCameraLocalY;

        private readonly Collider[] _ceilingOverlapResults = new Collider[8];

        /// <summary>
        /// Enables or disables player movement and look input (useful for menus or cutscenes).
        /// </summary>
        public bool InputEnabled { get; set; } = true;

        public bool IsCrouching => _isCrouching;
        public bool IsGrounded => _controller != null && _controller.isGrounded;

        private void Reset()
        {
            var controller = GetComponent<CharacterController>();
            if (controller != null)
            {
                controller.height = standingHeight;
                controller.radius = 0.35f;
                controller.center = new Vector3(0f, standingHeight * 0.5f, 0f);
            }

            if (cameraPivot == null)
            {
                var childCamera = GetComponentInChildren<Camera>();
                if (childCamera != null)
                {
                    cameraPivot = childCamera.transform;
                }
            }
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();

            if (cameraPivot == null)
            {
                var childCamera = GetComponentInChildren<Camera>();
                if (childCamera != null)
                {
                    cameraPivot = childCamera.transform;
                }
                else
                {
                    Debug.LogWarning(
                        $"{nameof(FirstPersonController)} on '{name}' has no Camera Pivot assigned and no child Camera was found. Vertical look will be disabled.",
                        this);
                }
            }

            standingHeight = Mathf.Max(standingHeight, _controller.radius * 2f);
            crouchingHeight = Mathf.Clamp(crouchingHeight, _controller.radius * 2f, standingHeight);

            _baseFootOffsetY = _controller.center.y - (_controller.height * 0.5f);
            _controller.height = standingHeight;
            _controller.center = new Vector3(_controller.center.x, _baseFootOffsetY + (standingHeight * 0.5f), _controller.center.z);

            if (cameraPivot != null)
            {
                _standingCameraLocalY = cameraPivot.localPosition.y;
                _pitch = NormalizePitch(cameraPivot.localEulerAngles.x);
            }

            BindInputActions();
        }

        private void OnEnable()
        {
            if (_playerMap == null)
            {
                BindInputActions();
            }

            if (_playerMap != null && !_playerMap.enabled)
            {
                _playerMap.Enable();
                _ownsActionMapLifecycle = true;
            }
        }

        private void Start()
        {
            if (lockCursorOnStart)
            {
                SetCursorLocked(true);
            }
        }

        private void OnDisable()
        {
            if (_ownsActionMapLifecycle && _playerMap != null)
            {
                _playerMap.Disable();
                _ownsActionMapLifecycle = false;
            }
        }

        private void Update()
        {
            if (!InputEnabled)
            {
                ApplyGravityOnly();
                return;
            }

            HandleLook();
            HandleCrouch();
            HandleMovement();
        }

        /// <summary>
        /// Locks or unlocks the mouse cursor for gameplay or UI interaction.
        /// </summary>
        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void BindInputActions()
        {
            var actionsAsset = inputActions != null ? inputActions : InputSystem.actions;
            if (actionsAsset == null)
            {
                Debug.LogError(
                    $"{nameof(FirstPersonController)} on '{name}' could not find an InputActionAsset. Assign one in the Inspector or configure Project-Wide Actions in Project Settings > Input System Package.",
                    this);
                return;
            }

            _playerMap = actionsAsset.FindActionMap(actionMapName, throwIfNotFound: false);
            if (_playerMap == null)
            {
                Debug.LogError(
                    $"{nameof(FirstPersonController)} on '{name}' could not find action map '{actionMapName}' in '{actionsAsset.name}'.",
                    this);
                return;
            }

            _moveAction = _playerMap.FindAction("Move", throwIfNotFound: false);
            _lookAction = _playerMap.FindAction("Look", throwIfNotFound: false);
            _sprintAction = _playerMap.FindAction("Sprint", throwIfNotFound: false);
            _jumpAction = _playerMap.FindAction("Jump", throwIfNotFound: false);
            _crouchAction = _playerMap.FindAction("Crouch", throwIfNotFound: false);
        }

        private void HandleLook()
        {
            if (_lookAction == null)
            {
                return;
            }

            Vector2 lookInput = _lookAction.ReadValue<Vector2>();
            if (lookInput.sqrMagnitude < 0.000001f)
            {
                return;
            }

            bool isPointer = _lookAction.activeControl?.device is Pointer;
            if (isPointer && lockCursorOnStart && Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            float scale = isPointer ? mouseSensitivity : gamepadLookSpeed * Time.deltaTime;

            float yawDelta = lookInput.x * scale;
            float pitchDelta = lookInput.y * scale * (invertY ? 1f : -1f);

            transform.Rotate(Vector3.up * yawDelta, Space.Self);

            if (cameraPivot != null)
            {
                _pitch = Mathf.Clamp(_pitch + pitchDelta, minPitch, maxPitch);
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void HandleCrouch()
        {
            if (_crouchAction != null)
            {
                if (toggleCrouch)
                {
                    if (_crouchAction.WasPressedThisFrame())
                    {
                        if (!_isCrouching)
                        {
                            _isCrouching = true;
                        }
                        else if (CanStandUp())
                        {
                            _isCrouching = false;
                        }
                    }
                }
                else
                {
                    bool wantsCrouch = _crouchAction.IsPressed();
                    if (wantsCrouch)
                    {
                        _isCrouching = true;
                    }
                    else if (_isCrouching && CanStandUp())
                    {
                        _isCrouching = false;
                    }
                }
            }

            if (!_isCrouching && _controller.height < standingHeight && !CanStandUp())
            {
                _isCrouching = true;
            }

            float targetHeight = _isCrouching ? crouchingHeight : standingHeight;
            if (!Mathf.Approximately(_controller.height, targetHeight))
            {
                float newHeight = Mathf.Lerp(_controller.height, targetHeight, 1f - Mathf.Exp(-crouchTransitionSpeed * Time.deltaTime));
                if (Mathf.Abs(newHeight - targetHeight) < 0.005f)
                {
                    newHeight = targetHeight;
                }

                _controller.height = newHeight;
                _controller.center = new Vector3(_controller.center.x, _baseFootOffsetY + (newHeight * 0.5f), _controller.center.z);
            }

            if (cameraPivot != null)
            {
                float heightDelta = standingHeight - _controller.height;
                Vector3 localPos = cameraPivot.localPosition;
                localPos.y = _standingCameraLocalY - heightDelta;
                cameraPivot.localPosition = localPos;
            }
        }

        private void HandleMovement()
        {
            bool grounded = _controller.isGrounded;
            if (grounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = groundedStickVelocity;
            }

            Vector2 moveInput = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            if (moveInput.sqrMagnitude > 1f)
            {
                moveInput.Normalize();
            }

            bool isSprinting = !_isCrouching && _sprintAction != null && _sprintAction.IsPressed() && moveInput.y > 0.1f;
            float targetSpeed = _isCrouching ? crouchSpeed : (isSprinting ? sprintSpeed : walkSpeed);

            Vector3 desiredDirection = (transform.right * moveInput.x) + (transform.forward * moveInput.y);
            Vector3 targetHorizontalVelocity = desiredDirection * targetSpeed;

            float blend = 1f - Mathf.Exp(-speedSmoothRate * Time.deltaTime);
            _horizontalVelocity = Vector3.Lerp(_horizontalVelocity, targetHorizontalVelocity, blend);

            if (grounded && !_isCrouching && _jumpAction != null && _jumpAction.WasPressedThisFrame())
            {
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 motion = (_horizontalVelocity + (Vector3.up * _verticalVelocity)) * Time.deltaTime;
            _controller.Move(motion);
        }

        private void ApplyGravityOnly()
        {
            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = groundedStickVelocity;
            }

            _verticalVelocity += gravity * Time.deltaTime;
            _controller.Move(Vector3.up * (_verticalVelocity * Time.deltaTime));
        }

        private bool CanStandUp()
        {
            float radius = Mathf.Max(_controller.radius - 0.02f, 0.05f);
            Vector3 feetWorldPos = transform.TransformPoint(new Vector3(_controller.center.x, _baseFootOffsetY, _controller.center.z));

            Vector3 bottomSphere = feetWorldPos + Vector3.up * (_controller.height - radius);
            Vector3 topSphere = feetWorldPos + Vector3.up * (standingHeight - radius);

            if (topSphere.y <= bottomSphere.y)
            {
                return true;
            }

            int hitCount = Physics.OverlapCapsuleNonAlloc(
                bottomSphere,
                topSphere,
                radius,
                _ceilingOverlapResults,
                ceilingCheckLayers,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = _ceilingOverlapResults[i];
                if (hit != null && !hit.transform.IsChildOf(transform))
                {
                    return false;
                }
            }

            return true;
        }

        private static float NormalizePitch(float eulerX)
        {
            return eulerX > 180f ? eulerX - 360f : eulerX;
        }
    }
}
