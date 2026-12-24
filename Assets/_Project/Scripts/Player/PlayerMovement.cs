using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectAffliction.Player
{
    /// <summary>
    /// Strict First-Person Perspective (FPP) CharacterController movement, sprinting (stamina-driven),
    /// gravity, and smooth Mouse Look using Unity's New Input System (com.unity.inputsystem).
    /// Positions Main Camera strictly at eye level (1.65m standing / 1.15m Wheelchair),
    /// locks Z-roll to 0, clamps pitch to [-80, +80], and ensures the local player body stays hidden.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        private const string MouseSensitivityPrefKey = "Settings_MouseSensitivity";

        [Header("References")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private PlayerCharacterSpawner characterSpawner;
        [SerializeField] private PlayerStats playerStats;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 4.2f;
        [SerializeField] private float sprintSpeed = 6.8f;
        [SerializeField] private float acceleration = 14.0f;
        [SerializeField] private float gravity = -19.62f;
        [SerializeField] private float groundedStickVelocity = -2.0f;

        [Header("First-Person Camera")]
        [SerializeField] private float defaultEyeHeight = 1.65f;
        [SerializeField] private float mouseSensitivity = 0.20f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        private CharacterController _controller;
        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _yaw;
        private float _pitch;
        private float _speedMultiplier = 1.0f;
        private float _currentEyeHeight = 1.65f;
        private bool _isPaused;
        private bool _cursorLocked;

        public float MouseSensitivity => mouseSensitivity;
        public float SpeedMultiplier => _speedMultiplier;
        public bool IsPaused => _isPaused;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _currentEyeHeight = defaultEyeHeight;

            if (characterSpawner == null)
            {
                characterSpawner = GetComponent<PlayerCharacterSpawner>();
            }

            if (playerStats == null)
            {
                playerStats = GetComponent<PlayerStats>();
            }

            if (cameraPivot == null)
            {
                Transform found = transform.Find("CameraPivot");
                if (found != null) cameraPivot = found;
            }

            if (cameraTransform == null)
            {
                Camera childCam = GetComponentInChildren<Camera>();
                if (childCam != null) cameraTransform = childCam.transform;
                else if (Camera.main != null) cameraTransform = Camera.main.transform;
            }
        }

        private void Start()
        {
            if (PlayerPrefs.HasKey(MouseSensitivityPrefKey))
            {
                mouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(MouseSensitivityPrefKey, mouseSensitivity), 0.05f, 1.0f);
            }

            _yaw = transform.eulerAngles.y;
            _pitch = 0f;

            // Enforce strict FPP camera placement & zero Z-roll
            ApplyEyeHeightImmediate();
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
            if (cameraTransform != null)
            {
                cameraTransform.localPosition = Vector3.zero;
                cameraTransform.localRotation = Quaternion.identity;
            }

            // Strictly hide local player's spawned body in FPP
            if (characterSpawner != null)
            {
                characterSpawner.SetModelVisible(false);
            }

            SetCursorLocked(true);
            Debug.Log($"[PlayerMovement] Strict FPP initialized (eyeY={_currentEyeHeight:F2}m, sens={mouseSensitivity:F2}).");
        }

        private void Update()
        {
            if (_isPaused || Time.timeScale <= 0f)
            {
                return;
            }

            // Re-lock cursor on left-click if unlocked while unpaused
            Mouse mouse = Mouse.current;
            if (!_cursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                SetCursorLocked(true);
            }

            HandleMouseLook();
            HandleMovement();
        }

        private void LateUpdate()
        {
            // Enforce strict FPP zero offset & zero Z-axis roll every frame
            if (cameraTransform != null)
            {
                cameraTransform.localPosition = Vector3.zero;
                cameraTransform.localRotation = Quaternion.identity;
            }
        }

        private void HandleMouseLook()
        {
            Mouse mouse = Mouse.current;
            if (!_cursorLocked || mouse == null)
            {
                return;
            }

            Vector2 delta = mouse.delta.ReadValue();
            if (delta.sqrMagnitude > 0.000001f)
            {
                _yaw += delta.x * mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * mouseSensitivity, minPitch, maxPitch);
            }

            // Strictly lock Z-axis roll to 0 on Player and CameraPivot
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void HandleMovement()
        {
            bool grounded = _controller.isGrounded;
            if (grounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = groundedStickVelocity;
            }

            Vector2 moveInput = Vector2.zero;
            bool wantsSprint = false;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1f;
                wantsSprint = kb.leftShiftKey.isPressed;
            }

            bool hasMoveInput = moveInput.sqrMagnitude > 0.01f;
            if (moveInput.sqrMagnitude > 1f)
            {
                moveInput.Normalize();
            }

            // Drain stamina only while actually moving and holding Shift
            bool isSprinting = false;
            if (wantsSprint && hasMoveInput)
            {
                if (playerStats != null)
                {
                    isSprinting = playerStats.TryConsumeSprintStamina(Time.deltaTime);
                }
                else
                {
                    isSprinting = true;
                }
            }

            float baseSpeed = isSprinting ? sprintSpeed : walkSpeed;
            float speed = baseSpeed * _speedMultiplier;

            Vector3 flatForward = transform.forward;
            flatForward.y = 0f;
            flatForward.Normalize();

            Vector3 flatRight = transform.right;
            flatRight.y = 0f;
            flatRight.Normalize();

            Vector3 desiredHorizontal = (flatForward * moveInput.y + flatRight * moveInput.x) * speed;
            float blend = 1f - Mathf.Exp(-acceleration * Time.deltaTime);
            _horizontalVelocity = Vector3.Lerp(_horizontalVelocity, desiredHorizontal, blend);

            _verticalVelocity += gravity * Time.deltaTime;
            Vector3 totalMove = (_horizontalVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime;
            _controller.Move(totalMove);
        }

        public void SetEyeHeight(float eyeHeight)
        {
            _currentEyeHeight = Mathf.Max(0.5f, eyeHeight);
            ApplyEyeHeightImmediate();
        }

        public void SetSpeedMultiplier(float multiplier)
        {
            _speedMultiplier = Mathf.Clamp(multiplier, 0.1f, 2.0f);
        }

        public void SetMouseSensitivity(float sensitivity)
        {
            mouseSensitivity = Mathf.Clamp(sensitivity, 0.05f, 1.0f);
        }

        public void SetPaused(bool paused)
        {
            _isPaused = paused;
            SetCursorLocked(!paused);
        }

        public void SetCursorLocked(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void ApplyEyeHeightImmediate()
        {
            if (cameraPivot != null)
            {
                Vector3 lp = cameraPivot.localPosition;
                lp.x = 0f;
                lp.y = _currentEyeHeight;
                lp.z = 0f;
                cameraPivot.localPosition = lp;
            }
            if (cameraTransform != null)
            {
                cameraTransform.localPosition = Vector3.zero;
                cameraTransform.localRotation = Quaternion.identity;
            }
        }
    }
}
