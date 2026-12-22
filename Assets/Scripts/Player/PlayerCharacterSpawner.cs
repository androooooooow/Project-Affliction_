using UnityEngine;

namespace ProjectAffliction.Player
{
    /// <summary>
    /// Reads the selected character index from PlayerPrefs ("SelectedCharacterIndex")
    /// on Start() and spawns the matching .glb character model as a child of the Player,
    /// normalized to ~1.75m height with feet grounded at local Y = 0 and facing +Z.
    /// </summary>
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

        private GameObject _spawnedInstance;
        private Renderer[] _spawnedRenderers;

        public GameObject SpawnedModel => _spawnedInstance;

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

            // Strip any colliders from the visual mesh so they do not interfere with CharacterController
            foreach (Collider col in _spawnedInstance.GetComponentsInChildren<Collider>(true))
            {
                Destroy(col);
            }

            _spawnedRenderers = _spawnedInstance.GetComponentsInChildren<Renderer>(true);
            if (_spawnedRenderers.Length > 0)
            {
                // Measure bounds in current orientation, scale purely by Y height so wide props (e.g. canes) do not shrink the character
                Bounds rawBounds = CalculateCombinedBounds(_spawnedRenderers);
                float scaleFactor = rawBounds.size.y > 0.001f ? targetHeight / rawBounds.size.y : 1f;
                _spawnedInstance.transform.localScale = Vector3.one * scaleFactor;

                // Re-measure after scaling and align X/Z center + ground feet at modelRoot Y = 0
                Bounds scaledBounds = CalculateCombinedBounds(_spawnedRenderers);
                Vector3 rootWorldPos = modelRoot.position;
                Vector3 worldOffset = new Vector3(
                    rootWorldPos.x - scaledBounds.center.x,
                    rootWorldPos.y - scaledBounds.min.y,
                    rootWorldPos.z - scaledBounds.center.z
                );
                _spawnedInstance.transform.position += worldOffset;
            }

            Debug.Log($"[PlayerCharacterSpawner] Spawned character index {clampedIndex} ('{prefab.name}') normalized to height {targetHeight:F2}m, yawOffset={yawOffset}°.");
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
