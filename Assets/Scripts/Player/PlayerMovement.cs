using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectAffliction.Player
{
    /// <summary>
    /// Playable CharacterController walking, sprinting, gravity, and smooth Mouse Look
    /// built for Unity's New Input System (com.unity.inputsystem).
    /// Supports Third-Person follow camera with wall/ceiling SphereCastAll avoidance
    /// and pressing V to toggle First-Person. Strictly locks Z-axis roll to 0.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        private const string MouseSensitivityPrefKey = "Settings_MouseSensitivity";

        [Header("References")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private PlayerCharacterSpawner characterSpawner;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 4.2f;
        [SerializeField] private float sprintSpeed = 6.8f;
        [SerializeField] private float acceleration = 14.0f;
        [SerializeField] private float gravity = -19.62f;
        [SerializeField] private float groundedStickVelocity = -2.0f;

        [Header("Mouse Look")]
        [SerializeField] private float mouseSensitivity = 0.20f;
        [SerializeField] private float minPitch = -28f;
        [SerializeField] private float maxPitch = 52f;

        [Header("Camera View (Press V to Toggle)")]
        [SerializeField] private bool startInThirdPerson = true;
        [SerializeField] private Vector3 thirdPersonOffset = new Vector3(0f, 0.22f, -2.20f);
        [SerializeField] private Vector3 firstPersonOffset = new Vector3(0f, 0.08f, 0.12f);
        [SerializeField] private float thirdPersonLookDownAngle = 5f;
        [SerializeField] private float cameraPositionSmooth = 18f;
        [SerializeField] private float cameraCollisionRadius = 0.24f;
        [SerializeField] private float cameraWallBuffer = 0.14f;
        [SerializeField] private float minThirdPersonDist = 0.35f;
        [SerializeField] private float hideModelDistance = 0.80f;
        [SerializeField] private LayerMask cameraCollisionLayers = ~0;

        private CharacterController _controller;
        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _yaw;
        private float _pitch;
        private bool _isThirdPerson;
        private bool _cursorLocked;
        private float _currentThirdPersonDist;
        private bool _modelCurrentlyVisible = true;
        private readonly RaycastHit[] _cameraHits = new RaycastHit[16];

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();

            if (characterSpawner == null)
            {
                characterSpawner = GetComponent<PlayerCharacterSpawner>();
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
            _pitch = startInThirdPerson ? 8f : 0f;
            _isThirdPerson = startInThirdPerson;
            _currentThirdPersonDist = thirdPersonOffset.magnitude;

            // Strictly zero any Z-axis roll at startup
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
            if (cameraTransform != null)
            {
                cameraTransform.localPosition = _isThirdPerson ? thirdPersonOffset : firstPersonOffset;
                cameraTransform.localRotation = Quaternion.Euler(_isThirdPerson ? thirdPersonLookDownAngle : 0f, 0f, 0f);
            }

            UpdateModelVisibility(_isThirdPerson);
            SetCursorLocked(true);
            Debug.Log($"[PlayerMovement] Initialized ({(_isThirdPerson ? "Third-Person" : "First-Person")}, sensitivity={mouseSensitivity:F2}). Press V to toggle camera, Escape to unlock cursor.");
        }

        private void Update()
        {
            HandleCursorAndViewToggle();
            HandleMouseLook();
            HandleMovement();
        }

        private void LateUpdate()
        {
            UpdateCameraPosition();
        }

        private void HandleCursorAndViewToggle()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(false);
                Debug.Log("[PlayerMovement] Cursor unlocked (Escape pressed). Click inside Game View to re-lock.");
            }
            else if (!_cursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                SetCursorLocked(true);
            }

            if (kb != null && kb.vKey.wasPressedThisFrame)
            {
                _isThirdPerson = !_isThirdPerson;
                UpdateModelVisibility(_isThirdPerson);
                Debug.Log($"[PlayerMovement] Camera view toggled -> {(_isThirdPerson ? "Third-Person" : "First-Person")}");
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

            // Always enforce Z = 0 on Player and CameraPivot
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
            bool isSprinting = false;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1f;
                isSprinting = kb.leftShiftKey.isPressed;
            }

            if (moveInput.sqrMagnitude > 1f)
            {
                moveInput.Normalize();
            }

            // Compute camera-relative horizontal basis
            Transform basis = cameraTransform != null ? cameraTransform : transform;
            Vector3 flatForward = Vector3.ProjectOnPlane(basis.forward, Vector3.up);
            if (flatForward.sqrMagnitude < 0.0001f) flatForward = transform.forward;
            flatForward.Normalize();

            Vector3 flatRight = Vector3.ProjectOnPlane(basis.right, Vector3.up);
            if (flatRight.sqrMagnitude < 0.0001f) flatRight = transform.right;
            flatRight.Normalize();

            float speed = isSprinting ? sprintSpeed : walkSpeed;
            Vector3 desiredHorizontal = (flatForward * moveInput.y + flatRight * moveInput.x) * speed;

            float blend = 1f - Mathf.Exp(-acceleration * Time.deltaTime);
            _horizontalVelocity = Vector3.Lerp(_horizontalVelocity, desiredHorizontal, blend);

            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 totalMove = (_horizontalVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime;
            _controller.Move(totalMove);
        }

        private void UpdateCameraPosition()
        {
            if (cameraPivot == null || cameraTransform == null)
            {
                return;
            }

            Vector3 targetLocalPos;
            float targetPitchOffset;

            if (_isThirdPerson)
            {
                float desiredDist = thirdPersonOffset.magnitude;
                Vector3 localDir = desiredDist > 0.001f ? thirdPersonOffset / desiredDist : Vector3.back;
                Vector3 worldDir = cameraPivot.TransformDirection(localDir);

                // SphereCastNonAlloc ignoring all colliders belonging to Player so walls & ceilings ALWAYS block the camera
                float safeDist = desiredDist;
                int hitCount = Physics.SphereCastNonAlloc(
                    cameraPivot.position,
                    cameraCollisionRadius,
                    worldDir,
                    _cameraHits,
                    desiredDist + cameraWallBuffer,
                    cameraCollisionLayers,
                    QueryTriggerInteraction.Ignore);

                for (int i = 0; i < hitCount; i++)
                {
                    RaycastHit h = _cameraHits[i];
                    if (h.collider == null || h.transform.IsChildOf(transform))
                    {
                        continue;
                    }

                    float candidate = Mathf.Max(minThirdPersonDist, h.distance - cameraWallBuffer);
                    if (candidate < safeDist)
                    {
                        safeDist = candidate;
                    }
                }

                // Snap inward immediately when hitting a wall/ceiling (prevents 1-frame black wall flashes!), smooth gently when pulling back out
                if (safeDist < _currentThirdPersonDist)
                {
                    _currentThirdPersonDist = safeDist;
                }
                else
                {
                    float smooth = 1f - Mathf.Exp(-cameraPositionSmooth * Time.deltaTime);
                    _currentThirdPersonDist = Mathf.Lerp(_currentThirdPersonDist, safeDist, smooth);
                }

                targetLocalPos = localDir * _currentThirdPersonDist;
                targetPitchOffset = thirdPersonLookDownAngle;

                // Auto-hide character mesh if wall forces camera right into the character's head
                UpdateModelVisibility(_currentThirdPersonDist >= hideModelDistance);
            }
            else
            {
                targetLocalPos = firstPersonOffset;
                targetPitchOffset = 0f;
                UpdateModelVisibility(false);
            }

            cameraTransform.localPosition = targetLocalPos;

            // Strictly lock Z-axis roll to 0 every frame
            cameraTransform.localRotation = Quaternion.Euler(targetPitchOffset, 0f, 0f);
        }

        private void UpdateModelVisibility(bool visible)
        {
            if (_modelCurrentlyVisible == visible)
            {
                return;
            }

            _modelCurrentlyVisible = visible;
            if (characterSpawner != null)
            {
                characterSpawner.SetModelVisible(visible);
            }
        }

        public void SetCursorLocked(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
