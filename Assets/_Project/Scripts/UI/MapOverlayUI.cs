using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectAffliction.UI
{
    /// <summary>
    /// Press 'M' to toggle a sleek centered Hospital Blueprint Map Overlay (hidden by default).
    /// Renders ONLY the player's current floor via the Orthographic MinimapCamera (disabled when closed
    /// for zero idle GPU cost), positions the live rotating player arrow at exact floor coordinates,
    /// and displays readable room labels directly on the map for every room on Floors 1-5.
    /// </summary>
    [DisallowMultipleComponent]
    public class MapOverlayUI : MonoBehaviour
    {
        private struct RoomLabelData
        {
            public string Text;
            public float WorldX;
            public float WorldZ;
            public RoomLabelData(string text, float x, float z) { Text = text; WorldX = x; WorldZ = z; }
        }

        [Header("References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Camera minimapCamera;
        [SerializeField] private GameObject mapOverlayRoot;
        [SerializeField] private RectTransform mapDisplayRect;
        [SerializeField] private RectTransform roomLabelsContainer;
        [SerializeField] private RectTransform playerArrowRect;
        [SerializeField] private TextMeshProUGUI floorHeaderText;
        [SerializeField] private TMP_FontAsset labelFont;

        [Header("Hospital Blueprint Bounds (24m x 18m per floor)")]
        [SerializeField] private float hospitalWidth = 24.0f;
        [SerializeField] private float hospitalDepth = 18.0f;
        [SerializeField] private float floorHeight = 3.80f;
        [SerializeField] private float cameraOffsetBelowCeiling = 2.65f;

        private bool _isOpen;
        private int _displayedFloor = -1;
        private readonly List<GameObject> _activeLabelObjects = new List<GameObject>();

        // Exact room center coordinates matching the compact 24m x 18m 5-story hospital layout
        private static readonly Dictionary<int, RoomLabelData[]> FloorRooms = new Dictionary<int, RoomLabelData[]>
        {
            [1] = new[]
            {
                new RoomLabelData("SPAWN 101", 4.0f, 4.0f),
                new RoomLabelData("MAIN LOBBY", 11.0f, 3.3f),
                new RoomLabelData("MAIN EXIT", 10.0f, 0.7f),
                new RoomLabelData("SECURITY", 16.0f, 3.0f),
                new RoomLabelData("PHARMACY", 21.0f, 3.0f),
                new RoomLabelData("STORAGE", 3.0f, 12.0f),
                new RoomLabelData("GENERATOR", 3.0f, 16.0f),
                new RoomLabelData("STAIRS", 12.0f, 15.0f),
                new RoomLabelData("MORGUE", 20.0f, 15.0f)
            },
            [2] = new[]
            {
                new RoomLabelData("NURSE STATION", 10.0f, 8.0f),
                new RoomLabelData("EXAM ROOM", 3.0f, 15.0f),
                new RoomLabelData("STAIRS", 12.0f, 15.0f),
                new RoomLabelData("PATIENT 201", 3.0f, 2.0f),
                new RoomLabelData("PATIENT 202", 9.0f, 2.0f),
                new RoomLabelData("PATIENT 203", 15.0f, 2.0f),
                new RoomLabelData("PATIENT 204", 21.0f, 2.0f),
                new RoomLabelData("PATIENT 205", 21.0f, 9.0f),
                new RoomLabelData("PATIENT 206", 21.0f, 15.0f)
            },
            [3] = new[]
            {
                new RoomLabelData("OPERATING A", 3.0f, 15.0f),
                new RoomLabelData("STERILIZATION", 3.0f, 9.0f),
                new RoomLabelData("OPERATING B", 3.0f, 3.0f),
                new RoomLabelData("ICU WARD", 12.0f, 3.0f),
                new RoomLabelData("STAIRS", 12.0f, 15.0f),
                new RoomLabelData("PATIENT 301", 21.0f, 16.0f),
                new RoomLabelData("PATIENT 302", 21.0f, 12.0f),
                new RoomLabelData("PATIENT 303", 21.0f, 8.0f),
                new RoomLabelData("PATIENT 304", 21.0f, 2.0f)
            },
            [4] = new[]
            {
                new RoomLabelData("BIO LAB", 3.0f, 14.0f),
                new RoomLabelData("ARCHIVES", 3.0f, 4.0f),
                new RoomLabelData("OBSERVATION", 11.0f, 3.0f),
                new RoomLabelData("STAIRS", 12.0f, 15.0f),
                new RoomLabelData("ISO 401", 22.0f, 2.0f),
                new RoomLabelData("ISO 402", 22.0f, 6.0f),
                new RoomLabelData("ISO 403", 22.0f, 10.0f),
                new RoomLabelData("ISO 404", 22.0f, 14.0f)
            },
            [5] = new[]
            {
                new RoomLabelData("DIRECTOR OFFICE", 3.0f, 15.0f),
                new RoomLabelData("SERVER ROOM", 3.0f, 3.0f),
                new RoomLabelData("RECORD VAULT", 11.0f, 3.0f),
                new RoomLabelData("STAIRS", 12.0f, 15.0f),
                new RoomLabelData("VIP RM 501", 21.0f, 15.0f),
                new RoomLabelData("VIP RM 502", 21.0f, 3.0f)
            }
        };

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            if (playerTransform == null)
            {
                var p = GameObject.Find("Player");
                if (p != null) playerTransform = p.transform;
            }
        }

        private void Start()
        {
            SetMapOpen(false);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.mKey.wasPressedThisFrame)
            {
                SetMapOpen(!_isOpen);
            }
        }

        private void LateUpdate()
        {
            if (_isOpen)
            {
                UpdateMapState();
            }
        }

        public void SetMapOpen(bool open)
        {
            _isOpen = open;
            if (mapOverlayRoot != null)
            {
                mapOverlayRoot.SetActive(_isOpen);
            }
            if (minimapCamera != null)
            {
                minimapCamera.enabled = _isOpen;
            }
            if (_isOpen)
            {
                UpdateMapState();
            }
        }

        private void UpdateMapState()
        {
            if (playerTransform == null) return;

            Vector3 pPos = playerTransform.position;
            int floor = Mathf.Clamp(Mathf.FloorToInt((pPos.y + 1.1f) / floorHeight) + 1, 1, 5);

            if (floor != _displayedFloor)
            {
                _displayedFloor = floor;
                UpdateFloorHeader(floor);
                RebuildRoomLabels(floor);
            }

            // Frame full 24m x 18m hospital blueprint cleanly on current floor
            if (minimapCamera != null)
            {
                float baseY = (_displayedFloor - 1) * floorHeight;
                minimapCamera.orthographic = true;
                minimapCamera.orthographicSize = hospitalDepth * 0.5f; // 9.0m vertical -> 24m horizontal on 4:3 RT
                minimapCamera.nearClipPlane = 0.05f;
                minimapCamera.farClipPlane = 3.10f;
                minimapCamera.transform.position = new Vector3(hospitalWidth * 0.5f, baseY + cameraOffsetBelowCeiling, hospitalDepth * 0.5f);
                minimapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }

            // Place rotating player arrow at exact normalized (u, v) position on the map display
            if (playerArrowRect != null && mapDisplayRect != null)
            {
                float u = Mathf.Clamp01(pPos.x / hospitalWidth);
                float v = Mathf.Clamp01(pPos.z / hospitalDepth);
                playerArrowRect.anchorMin = new Vector2(u, v);
                playerArrowRect.anchorMax = new Vector2(u, v);
                playerArrowRect.anchoredPosition = Vector2.zero;
                playerArrowRect.localEulerAngles = new Vector3(0f, 0f, -playerTransform.eulerAngles.y);
            }
        }

        private void UpdateFloorHeader(int floor)
        {
            if (floorHeaderText == null) return;
            floorHeaderText.text = floor switch
            {
                1 => "1ST FLOOR — GROUND & UTILITIES",
                2 => "2ND FLOOR — GENERAL PATIENT WARDS",
                3 => "3RD FLOOR — SURGERY & RECOVERY",
                4 => "4TH FLOOR — RESEARCH & PSYCHIATRIC",
                5 => "5TH FLOOR — ADMINISTRATION & RESTRICTED",
                _ => $"{floor}TH FLOOR"
            };
        }

        private void RebuildRoomLabels(int floor)
        {
            for (int i = 0; i < _activeLabelObjects.Count; i++)
            {
                if (_activeLabelObjects[i] != null) Destroy(_activeLabelObjects[i]);
            }
            _activeLabelObjects.Clear();

            if (roomLabelsContainer == null || !FloorRooms.TryGetValue(floor, out RoomLabelData[] rooms))
            {
                return;
            }

            foreach (var r in rooms)
            {
                float u = Mathf.Clamp01(r.WorldX / hospitalWidth);
                float v = Mathf.Clamp01(r.WorldZ / hospitalDepth);

                var go = new GameObject($"MapLabel_{r.Text}");
                go.transform.SetParent(roomLabelsContainer, false);
                var tmp = go.AddComponent<TextMeshProUGUI>();
                if (labelFont != null) tmp.font = labelFont;
                tmp.text = r.Text;
                tmp.fontSize = 13.5f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.color = new Color(0.86f, 0.94f, 0.88f, 0.92f);
                tmp.raycastTarget = false;

                var rt = tmp.rectTransform;
                rt.anchorMin = new Vector2(u, v);
                rt.anchorMax = new Vector2(u, v);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(150f, 22f);

                _activeLabelObjects.Add(go);
            }
        }
    }
}
