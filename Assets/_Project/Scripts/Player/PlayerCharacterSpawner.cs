using System;
using ProjectAffliction.Afflictions;
using UnityEngine;

namespace ProjectAffliction.Player
{
    /// <summary>
    /// Reads PlayerPrefs("SelectedCharacterIndex") on Start(), spawns and normalizes
    /// the matching .glb character model under ModelRoot (hidden locally for strict FPP),
    /// and attaches ONLY the matching BaseAffliction component:
    ///   0 = SUBJECT 01 — DEAF        (DeafAffliction)
    ///   1 = SUBJECT 02 — WHEELCHAIR  (WheelchairAffliction + WheelchairAnimator)
    ///   2 = SUBJECT 03 — MUTE        (MuteAffliction)
    ///   3 = SUBJECT 04 — BLIND       (BlindAffliction)
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerCharacterSpawner : MonoBehaviour
    {
        public const string SelectedCharacterPrefKey = "SelectedCharacterIndex";

        [Header("Character Models (matches Main Menu order)")]
        [SerializeField] private GameObject[] characterPrefabs;

        [Tooltip("Per-character Y-axis rotation offset (degrees) so each .glb faces forward along +Z.")]
        [SerializeField] private float[] modelYawOffsets = { 90f, 0f, 0f, 270f };

        [Header("Spawn & Normalization")]
        [SerializeField] private Transform modelRoot;
        [SerializeField] private float targetHeight = 1.75f;
        [SerializeField] private int fallbackCharacterIndex = 0;

        [Tooltip("Hides local player MeshRenderers/SkinnedMeshRenderers on spawn for strict First-Person Perspective.")]
        [SerializeField] private bool hideLocalBodyInFirstPerson = true;

        [Header("Affliction Integration")]
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private GameObject blindOverlay;

        public event Action<BaseAffliction> OnAfflictionActivated;

        private GameObject _spawnedInstance;
        private Renderer[] _spawnedRenderers;
        private BaseAffliction _activeAffliction;

        public GameObject SpawnedModel => _spawnedInstance;
        public BaseAffliction ActiveAffliction => _activeAffliction;

        private void Awake()
        {
            if (playerMovement == null)
            {
                playerMovement = GetComponent<PlayerMovement>();
            }
        }

        private void Start()
        {
            int selectedIndex = PlayerPrefs.GetInt(SelectedCharacterPrefKey, fallbackCharacterIndex);
            SpawnCharacter(selectedIndex);
        }

        public void SpawnCharacter(int index)
        {
            if (characterPrefabs == null || characterPrefabs.Length == 0)
            {
                Debug.LogWarning("[PlayerCharacterSpawner] No character prefabs assigned in Inspector.", this);
                return;
            }

            if (modelRoot == null)
            {
                var rootObj = new GameObject("ModelRoot");
                rootObj.transform.SetParent(transform, false);
                rootObj.transform.localPosition = Vector3.zero;
                rootObj.transform.localRotation = Quaternion.identity;
                modelRoot = rootObj.transform;
            }

            if (_spawnedInstance != null)
            {
                Destroy(_spawnedInstance);
                _spawnedInstance = null;
                _spawnedRenderers = null;
            }

            int clampedIndex = Mathf.Clamp(index, 0, characterPrefabs.Length - 1);
            GameObject prefab = characterPrefabs[clampedIndex];
            if (prefab == null)
            {
                Debug.LogWarning($"[PlayerCharacterSpawner] Character prefab at index {clampedIndex} is null.", this);
                return;
            }

            _spawnedInstance = Instantiate(prefab, modelRoot, false);
            _spawnedInstance.name = $"SelectedCharacter_{clampedIndex + 1:00}_{prefab.name}";
            _spawnedInstance.transform.localPosition = Vector3.zero;
            _spawnedInstance.transform.localScale = Vector3.one;

            float yawOffset = (modelYawOffsets != null && clampedIndex < modelYawOffsets.Length)
                ? modelYawOffsets[clampedIndex]
                : 0f;
            _spawnedInstance.transform.localRotation = Quaternion.Euler(0f, yawOffset, 0f);

            foreach (Collider col in _spawnedInstance.GetComponentsInChildren<Collider>(true))
            {
                Destroy(col);
            }

            _spawnedRenderers = _spawnedInstance.GetComponentsInChildren<Renderer>(true);
            if (_spawnedRenderers.Length > 0)
            {
                Bounds rawBounds = CalculateCombinedBounds(_spawnedRenderers);
                float scaleFactor = rawBounds.size.y > 0.001f ? targetHeight / rawBounds.size.y : 1f;
                _spawnedInstance.transform.localScale = Vector3.one * scaleFactor;

                Bounds scaledBounds = CalculateCombinedBounds(_spawnedRenderers);
                Vector3 rootWorldPos = modelRoot.position;
                Vector3 worldOffset = new Vector3(
                    rootWorldPos.x - scaledBounds.center.x,
                    rootWorldPos.y - scaledBounds.min.y,
                    rootWorldPos.z - scaledBounds.center.z
                );
                _spawnedInstance.transform.position += worldOffset;
            }

            if (hideLocalBodyInFirstPerson)
            {
                SetModelVisible(false);
            }

            ActivateMatchingAffliction(clampedIndex);

            Debug.Log($"[PlayerCharacterSpawner] Spawned index {clampedIndex} ('{prefab.name}') | Affliction={_activeAffliction?.AfflictionName} | HiddenInFPP={hideLocalBodyInFirstPerson}.");
        }

        private void ActivateMatchingAffliction(int characterIndex)
        {
            // Remove any previously attached BaseAffliction or WheelchairAnimator components
            foreach (BaseAffliction old in GetComponents<BaseAffliction>())
            {
                old.Cleanup();
                Destroy(old);
            }

            var oldWheelAnim = GetComponent<WheelchairAnimator>();
            if (oldWheelAnim != null && characterIndex != 1)
            {
                Destroy(oldWheelAnim);
            }

            // Exact verified index mapping from CharacterSelectController.cs:
            // 0 = DEAF, 1 = WHEELCHAIR, 2 = MUTE, 3 = BLIND
            switch (characterIndex)
            {
                case 0:
                    _activeAffliction = gameObject.AddComponent<DeafAffliction>();
                    break;
                case 1:
                    _activeAffliction = gameObject.AddComponent<WheelchairAffliction>();
                    var wheelAnim = GetComponent<WheelchairAnimator>() ?? gameObject.AddComponent<WheelchairAnimator>();
                    if (_spawnedInstance != null) wheelAnim.BindVisual(_spawnedInstance.transform);
                    break;
                case 2:
                    _activeAffliction = gameObject.AddComponent<MuteAffliction>();
                    break;
                case 3:
                    _activeAffliction = gameObject.AddComponent<BlindAffliction>();
                    break;
                default:
                    _activeAffliction = gameObject.AddComponent<DeafAffliction>();
                    break;
            }

            _activeAffliction.Apply(playerMovement, blindOverlay);
            OnAfflictionActivated?.Invoke(_activeAffliction);
        }

        public void SetModelVisible(bool visible)
        {
            if (_spawnedRenderers == null)
            {
                return;
            }

            for (int i = 0; i < _spawnedRenderers.Length; i++)
            {
                if (_spawnedRenderers[i] != null)
                {
                    _spawnedRenderers[i].enabled = visible;
                }
            }
        }

        private static Bounds CalculateCombinedBounds(Renderer[] renderers)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }
            return b;
        }
    }
}
