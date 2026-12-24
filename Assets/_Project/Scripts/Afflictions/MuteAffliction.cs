using UnityEngine;

namespace ProjectAffliction.Afflictions
{
    /// <summary>
    /// SUBJECT 03 — MUTE (Index 2):
    /// Permanently locks the player's microphone as disabled/muted (cannot speak).
    /// Vision and audio remain normal.
    /// </summary>
    [DisallowMultipleComponent]
    public class MuteAffliction : BaseAffliction
    {
        public override string AfflictionName => "MUTE";
        public override bool CanSpeak => false;
    }
}
