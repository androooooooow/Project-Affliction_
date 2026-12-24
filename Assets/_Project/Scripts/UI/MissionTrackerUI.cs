using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectAffliction.UI
{
    /// <summary>
    /// Press 'Tab' to toggle a clean step-by-step 15-mission Hospital Journal (hidden by default).
    /// Highlights the CURRENT active step, shows completed steps with a green checkmark, and dims
    /// future locked steps so progression feels sequential. Press 'P' (debug) to complete the active step.
    /// </summary>
    [DisallowMultipleComponent]
    public class MissionTrackerUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject journalPanelRoot;
        [SerializeField] private TextMeshProUGUI progressHeaderText;
        [SerializeField] private TextMeshProUGUI missionListText;

        [Header("15 Sequential Hospital Missions")]
        [SerializeField] private List<string> missionSteps = new List<string>
        {
            "Leave Spawn Room 101",
            "Inspect Main Exit Locks",
            "Find Security Keypad Code",
            "Unlock Security Room",
            "Search Pharmacy for Solvent",
            "Restore Generator Power",
            "Retrieve Morgue Access Card",
            "Reach 2nd Floor Nurse Station",
            "Search Patient Rooms 201-206",
            "Unlock 3rd Floor Operating Room A",
            "Restore ICU Power",
            "Investigate 4th Floor Bio Lab",
            "Unlock Isolation Wing Clue",
            "Retrieve Master Exit Key from 5th Floor Director Office",
            "Escape via Main Exit with All Players Alive"
        };

        [Header("Debug")]
        [SerializeField] private bool enableDebugCompleteKey = true;

        private int _currentStepIndex;
        private bool _isOpen;
        private readonly StringBuilder _sb = new StringBuilder(1024);

        public int CurrentStepIndex => _currentStepIndex;
        public bool IsOpen => _isOpen;

        private void Start()
        {
            SetJournalOpen(false);
            RefreshUI();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.tabKey.wasPressedThisFrame)
            {
                SetJournalOpen(!_isOpen);
            }

            if (enableDebugCompleteKey && kb.pKey.wasPressedThisFrame)
            {
                CompleteCurrentStep();
            }
        }

        public void SetJournalOpen(bool open)
        {
            _isOpen = open;
            if (journalPanelRoot != null)
            {
                journalPanelRoot.SetActive(_isOpen);
            }
            if (_isOpen)
            {
                RefreshUI();
            }
        }

        public void CompleteCurrentStep()
        {
            if (missionSteps == null || _currentStepIndex >= missionSteps.Count)
            {
                Debug.Log("[MissionTrackerUI] All 15 hospital missions completed!");
                return;
            }

            Debug.Log($"[MissionTrackerUI] Completed Step {_currentStepIndex + 1}/{missionSteps.Count}: {missionSteps[_currentStepIndex]}");
            _currentStepIndex++;
            RefreshUI();
        }

        public void CompleteStep(int index)
        {
            if (missionSteps == null || index < 0 || index >= missionSteps.Count) return;
            if (index >= _currentStepIndex)
            {
                _currentStepIndex = index + 1;
                RefreshUI();
            }
        }

        public void UpdateStepText(int index, string newText)
        {
            if (missionSteps == null || index < 0 || index >= missionSteps.Count) return;
            missionSteps[index] = newText;
            RefreshUI();
        }

        public void RefreshUI()
        {
            if (missionSteps == null) return;

            int completed = Mathf.Clamp(_currentStepIndex, 0, missionSteps.Count);
            if (progressHeaderText != null)
            {
                progressHeaderText.text = $"MISSION JOURNAL   ({completed} / {missionSteps.Count})";
            }

            _sb.Clear();
            for (int i = 0; i < missionSteps.Count; i++)
            {
                int num = i + 1;
                if (i < _currentStepIndex)
                {
                    // Completed step: crisp green checkmark + strikethrough
                    _sb.Append("<color=#5CE67A>[X] <s>");
                    _sb.Append(num).Append(". ").Append(missionSteps[i]);
                    _sb.Append("</s></color>");
                }
                else if (i == _currentStepIndex)
                {
                    // Current active step: highlighted warm gold with pointer
                    _sb.Append("<color=#F2D06B><b>> ");
                    _sb.Append(num).Append(". ").Append(missionSteps[i]);
                    _sb.Append("</b></color>");
                }
                else
                {
                    // Future locked step: dimmed
                    _sb.Append("<color=#5C645E>[ ] ");
                    _sb.Append(num).Append(". ").Append(missionSteps[i]);
                    _sb.Append("</color>");
                }

                if (i < missionSteps.Count - 1)
                {
                    _sb.Append('\n');
                }
            }

            if (missionListText != null)
            {
                missionListText.text = _sb.ToString();
            }
        }
    }
}
