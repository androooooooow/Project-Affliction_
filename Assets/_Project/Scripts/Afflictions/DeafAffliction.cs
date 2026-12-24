using UnityEngine;

namespace ProjectAffliction.Afflictions
{
    /// <summary>
    /// SUBJECT 01 — DEAF (Index 0):
    /// Mutes all game audio by setting AudioListener.volume = 0f, and always restores
    /// AudioListener.volume = 1f (or saved volume) in OnDestroy(). Vision and mic remain normal.
    /// </summary>
    [DisallowMultipleComponent]
    public class DeafAffliction : BaseAffliction
    {
        public override string AfflictionName => "DEAF";
        public override bool IsDeaf => true;
        public override bool CanSpeak => true;

        protected override void OnApplyAffliction()
        {
            AudioListener.volume = 0f;
        }

        public override void Cleanup()
        {
            AudioListener.volume = PlayerPrefs.GetFloat(MasterVolumePrefKey, 1f);
        }

        private void OnDestroy()
        {
            AudioListener.volume = 1f;
        }
    }
}
