using ProjectAffliction.Player;
using UnityEngine;

namespace ProjectAffliction.Afflictions
{
    /// <summary>
    /// Base class for all playable character afflictions.
    /// Attached dynamically to the local Player by PlayerCharacterSpawner based on SelectedCharacterIndex.
    /// </summary>
    public abstract class BaseAffliction : MonoBehaviour
    {
        protected const string MasterVolumePrefKey = "Settings_MasterVolume";

        public abstract string AfflictionName { get; }
        public virtual bool CanSpeak => true;
        public virtual bool IsDeaf => false;
        public virtual bool IsBlind => false;
        public virtual float SpeedMultiplier => 1.0f;
        public virtual float EyeHeight => 1.65f;

        protected PlayerMovement Movement;
        protected GameObject BlindOverlay;

        /// <summary>
        /// Applies baseline character settings and then invokes affliction-specific behavior.
        /// </summary>
        public void Apply(PlayerMovement movement, GameObject blindOverlay)
        {
            Movement = movement;
            BlindOverlay = blindOverlay;

            // Baseline defaults before specialization
            AudioListener.volume = PlayerPrefs.GetFloat(MasterVolumePrefKey, 1f);
            if (BlindOverlay != null)
            {
                BlindOverlay.SetActive(false);
            }
            if (Movement != null)
            {
                Movement.SetSpeedMultiplier(SpeedMultiplier);
                Movement.SetEyeHeight(EyeHeight);
            }

            OnApplyAffliction();
            Debug.Log($"[Affliction] Active: {AfflictionName} | CanSpeak={CanSpeak} | IsDeaf={IsDeaf} | IsBlind={IsBlind} | Speed={SpeedMultiplier:F2}x | EyeY={EyeHeight:F2}m");
        }

        protected virtual void OnApplyAffliction() { }

        public virtual void Cleanup() { }
    }
}
