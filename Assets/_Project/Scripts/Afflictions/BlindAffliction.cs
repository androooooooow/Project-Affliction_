using UnityEngine;

namespace ProjectAffliction.Afflictions
{
    /// <summary>
    /// SUBJECT 04 — BLIND (Index 3):
    /// Enables full-screen solid black overlay covering the 3D world and gameplay HUD
    /// while keeping the ESC Pause Menu rendered above it. Keeps audio and mic normal.
    /// </summary>
    [DisallowMultipleComponent]
    public class BlindAffliction : BaseAffliction
    {
        public override string AfflictionName => "BLIND";
        public override bool IsBlind => true;
        public override bool CanSpeak => true;

        protected override void OnApplyAffliction()
        {
            if (BlindOverlay != null)
            {
                BlindOverlay.SetActive(true);
            }
        }

        public override void Cleanup()
        {
            if (BlindOverlay != null)
            {
                BlindOverlay.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            Cleanup();
        }
    }
}
