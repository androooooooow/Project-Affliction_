using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectAffliction.MainMenu
{
    /// <summary>
    /// Handles mock Multiplayer Lobby UI: room code generation, joining rooms,
    /// 4 player slot placeholders, Ready toggle, and Start Match.
    /// </summary>
    public class LobbyUIController : MonoBehaviour
    {
        private const string RoomCodeChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        [Header("Gameplay Scene")]
        [SerializeField] private string gameplaySceneName = "Gameplay";

        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI roomCodeDisplayText;
        [SerializeField] private TMP_InputField joinCodeInputField;
        [SerializeField] private TextMeshProUGUI[] playerSlotTexts;
        [SerializeField] private TextMeshProUGUI readyButtonLabel;
        [SerializeField] private TextMeshProUGUI statusText;

        private string _currentRoomCode = string.Empty;
        private bool _isInRoom;
        private bool _isReady;

        private void OnEnable()
        {
            RefreshLobbyUI();
        }

        public void OnCreateRoomClicked()
        {
            _currentRoomCode = GenerateRoomCode(6);
            _isInRoom = true;
            _isReady = false;

            Debug.Log($"[LobbyUIController] Create Room clicked! Generated Room Code: {_currentRoomCode}");
            if (statusText != null)
            {
                statusText.text = $"ROOM CREATED — SHARE CODE: {_currentRoomCode}";
            }

            RefreshLobbyUI();
        }

        public void OnJoinRoomClicked()
        {
            string enteredCode = joinCodeInputField != null
                ? joinCodeInputField.text.Trim().ToUpperInvariant()
                : string.Empty;

            if (enteredCode.Length < 4)
            {
                Debug.LogWarning($"[LobbyUIController] Join Room clicked with invalid code: '{enteredCode}'.");
                if (statusText != null)
                {
                    statusText.text = "ENTER A VALID ROOM CODE (4–6 CHARACTERS)";
                }
                return;
            }

            _currentRoomCode = enteredCode;
            _isInRoom = true;
            _isReady = false;

            Debug.Log($"[LobbyUIController] Join Room clicked! Joined room '{_currentRoomCode}'.");
            if (statusText != null)
            {
                statusText.text = $"JOINED ROOM: {_currentRoomCode}";
            }

            RefreshLobbyUI();
        }

        public void OnToggleReadyClicked()
        {
            if (!_isInRoom)
            {
                Debug.Log("[LobbyUIController] Ready clicked before creating/joining a room — auto-creating lobby slot.");
                OnCreateRoomClicked();
            }

            _isReady = !_isReady;
            Debug.Log($"[LobbyUIController] Ready toggled: {(_isReady ? "READY" : "NOT READY")} (Room: {_currentRoomCode})");

            if (statusText != null)
            {
                statusText.text = _isReady ? "PLAYER 1 IS READY" : "PLAYER 1 IS NOT READY";
            }

            RefreshLobbyUI();
        }

        public void OnStartMatchClicked()
        {
            if (!_isInRoom)
            {
                Debug.LogWarning("[LobbyUIController] Start Match clicked, but no room is active yet.");
                if (statusText != null)
                {
                    statusText.text = "CREATE OR JOIN A ROOM BEFORE STARTING";
                }
                return;
            }

            Debug.Log($"[LobbyUIController] Start Match clicked! Room={_currentRoomCode}, Ready={_isReady}.");

            if (!string.IsNullOrWhiteSpace(gameplaySceneName) && Application.CanStreamedLevelBeLoaded(gameplaySceneName))
            {
                SceneManager.LoadScene(gameplaySceneName);
            }
            else
            {
                string msg = $"MOCK MATCH STARTED IN ROOM {_currentRoomCode} (SCENE '{gameplaySceneName}' NOT LOADED)";
                Debug.Log($"[LobbyUIController] {msg}");
                if (statusText != null)
                {
                    statusText.text = msg;
                }
            }
        }

        private void RefreshLobbyUI()
        {
            if (roomCodeDisplayText != null)
            {
                roomCodeDisplayText.text = _isInRoom
                    ? $"ROOM CODE: <color=#D9433B>{_currentRoomCode}</color>"
                    : "ROOM CODE: <color=#7A746B>------</color>";
            }

            if (readyButtonLabel != null)
            {
                readyButtonLabel.text = _isReady ? "READY : [YES]" : "READY : [NO]";
            }

            if (playerSlotTexts != null)
            {
                for (int i = 0; i < playerSlotTexts.Length; i++)
                {
                    if (playerSlotTexts[i] == null) continue;

                    if (i == 0 && _isInRoom)
                    {
                        string readyTag = _isReady
                            ? "<color=#8BD96C>[READY]</color>"
                            : "<color=#D9A243>[WAITING]</color>";
                        playerSlotTexts[i].text = $"SLOT 01  |  YOU (HOST)   {readyTag}";
                    }
                    else
                    {
                        playerSlotTexts[i].text = $"SLOT 0{i + 1}  |  <color=#6B655D>OPEN SLOT — WAITING FOR SURVIVOR...</color>";
                    }
                }
            }
        }

        private static string GenerateRoomCode(int length)
        {
            StringBuilder sb = new StringBuilder(length);
            for (int i = 0; i < length; i++)
            {
                sb.Append(RoomCodeChars[Random.Range(0, RoomCodeChars.Length)]);
            }
            return sb.ToString();
        }
    }
}
