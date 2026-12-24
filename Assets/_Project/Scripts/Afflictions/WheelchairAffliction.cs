using UnityEngine;

namespace ProjectAffliction.Afflictions
{
    /// <summary>
    /// SUBJECT 02 — WHEELCHAIR (Index 1):
    /// Reduces walk and sprint speeds to 55% and lowers FPP camera eye height to seated level (Y = 1.15m).
    /// Vision, audio, and mic remain normal.
    /// </summary>
    [DisallowMultipleComponent]
    public class WheelchairAffliction : BaseAffliction
    {
        [SerializeField, Range(0.2f, 1f)] private float speedMultiplier = 0.55f;
        [SerializeField] private float seatedEyeHeight = 1.15f;

        public override string AfflictionName => "WHEELCHAIR";
        public override float SpeedMultiplier => speedMultiplier;
        public override float EyeHeight => seatedEyeHeight;
    }
}
