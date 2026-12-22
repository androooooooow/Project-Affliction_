using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectAffliction.MainMenu
{
    /// <summary>
    /// Controls live 3D character model preview switching, PlayerPrefs persistence,
    /// and launching into the gameplay scene.
    /// </summary>
    public class CharacterSelectController : MonoBehaviour
    {
        public const string SelectedCharacterPrefKey = "SelectedCharacterIndex";

        [Header("Gameplay Scene")]
        [SerializeField] private string gameplaySceneName = "Gameplay";

        [Header("3D Preview Models (one active at a time)")]
        [SerializeField] private GameObject[] characterModels;
        [SerializeField] private CharacterTurntable turntable;

        [Header("Character Metadata")]
        [SerializeField] private string[] characterNames =
        {
            "SUBJECT 01 — DEAF",
            "SUBJECT 02 — WHEELCHAIR",
            "SUBJECT 03 — MUTE",
            "SUBJECT 04 — BLIND"
        };

        [SerializeField] private string[] characterDescriptions =
        {
            "Affliction: Deaf. Cannot hear footsteps, whispers, or distant alarms — must rely on keen vision to spot threats in the halls.",
            "Affliction: Wheelchair-bound. Confined to a rusted hospital wheelchair; struggles with tight spaces, but rolls swiftly down open corridors.",
            "Affliction: Mute. Unable to speak or cry out for help — must survive in complete silence while communicating without a voice.",
            "Affliction: Blind. Sightless in the dark; navigates the corridors using canes and heightened hearing to track what stalks nearby."
        };

        [Header("UI Displays")]
        [SerializeField] private TextMeshProUGUI characterNameText;
        [SerializeField] private TextMeshProUGUI characterInfoText;
        [SerializeField] private TextMeshProUGUI selectionIndexText;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private UnityEngine.UI.Image[] slotHighlights;

        [Header("Highlight Colors")]
        [SerializeField] private Color selectedSlotColor = new Color(0.55f, 0.12f, 0.10f, 0.92f);
        [SerializeField] private Color normalSlotColor = new Color(0.14f, 0.14f, 0.15f, 0.85f);

        private int _selectedIndex;

        private void Awake()
        {
            _selectedIndex = PlayerPrefs.GetInt(SelectedCharacterPrefKey, 0);
            if (characterModels != null && characterModels.Length > 0)
            {
                _selectedIndex = Mathf.Clamp(_selectedIndex, 0, characterModels.Length - 1);
            }
            else
            {
                _selectedIndex = 0;
            }
        }

        private void OnEnable()
        {
            RefreshPreview();
        }

        public void SelectCharacter(int index)
        {
            if (characterModels == null || characterModels.Length == 0)
            {
                Debug.LogWarning("[CharacterSelectController] No character models assigned.", this);
                return;
            }

            _selectedIndex = ((index % characterModels.Length) + characterModels.Length) % characterModels.Length;
            PlayerPrefs.SetInt(SelectedCharacterPrefKey, _selectedIndex);
            PlayerPrefs.Save();

            if (turntable != null)
            {
                turntable.ResetRotation();
            }

            string charName = GetCharacterName(_selectedIndex);
            Debug.Log($"[CharacterSelectController] Selected Character [{_selectedIndex}]: {charName} (Model: {characterModels[_selectedIndex]?.name})");
            RefreshPreview();
        }

        public void SelectNextCharacter()
        {
            Debug.Log("[CharacterSelectController] Next Character clicked.");
            SelectCharacter(_selectedIndex + 1);
        }

        public void SelectPreviousCharacter()
        {
            Debug.Log("[CharacterSelectController] Previous Character clicked.");
            SelectCharacter(_selectedIndex - 1);
        }

        public void StartGame()
        {
            PlayerPrefs.SetInt(SelectedCharacterPrefKey, _selectedIndex);
            PlayerPrefs.Save();

            string charName = GetCharacterName(_selectedIndex);
            Debug.Log($"[CharacterSelectController] Start Game clicked! Saved SelectedCharacterIndex={_selectedIndex} ({charName}). Attempting to load '{gameplaySceneName}'.");

            if (!string.IsNullOrWhiteSpace(gameplaySceneName) && Application.CanStreamedLevelBeLoaded(gameplaySceneName))
            {
                SceneManager.LoadScene(gameplaySceneName);
            }
            else
            {
                string msg = $"SCENE '{gameplaySceneName}' NOT IN BUILD SETTINGS — SAVED CHARACTER #{_selectedIndex + 1}";
                Debug.LogWarning($"[CharacterSelectController] {msg}");
                if (statusText != null)
                {
                    statusText.text = msg;
                }
            }
        }

        public void RefreshPreview()
        {
            if (characterModels != null)
            {
                for (int i = 0; i < characterModels.Length; i++)
                {
                    if (characterModels[i] != null)
                    {
                        characterModels[i].SetActive(i == _selectedIndex);
                    }
                }
            }

            if (characterNameText != null)
            {
                characterNameText.text = GetCharacterName(_selectedIndex);
            }

            if (characterInfoText != null)
            {
                string desc = (_selectedIndex >= 0 && characterDescriptions != null && _selectedIndex < characterDescriptions.Length)
                    ? characterDescriptions[_selectedIndex]
                    : "No dossier available.";
                string modelFile = (characterModels != null && _selectedIndex < characterModels.Length && characterModels[_selectedIndex] != null)
                    ? characterModels[_selectedIndex].name
                    : "None";
                characterInfoText.text = $"{desc}\n<color=#8C857A><size=82%>MODEL ASSET: {modelFile}</size></color>";
            }

            if (selectionIndexText != null && characterModels != null)
            {
                selectionIndexText.text = $"MODEL {_selectedIndex + 1} / {characterModels.Length}";
            }

            if (slotHighlights != null)
            {
                for (int i = 0; i < slotHighlights.Length; i++)
                {
                    if (slotHighlights[i] != null)
                    {
                        slotHighlights[i].color = (i == _selectedIndex) ? selectedSlotColor : normalSlotColor;
                    }
                }
            }

            if (statusText != null)
            {
                statusText.text = string.Empty;
            }
        }

        private string GetCharacterName(int index)
        {
            if (characterNames != null && index >= 0 && index < characterNames.Length)
            {
                return characterNames[index];
            }

            return $"CHARACTER {index + 1}";
        }
    }
}
