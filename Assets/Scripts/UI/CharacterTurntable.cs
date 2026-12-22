using UnityEngine;

namespace ProjectAffliction.MainMenu
{
    /// <summary>
    /// Slowly rotates the 3D character turntable around the Y-axis for live inspection.
    /// </summary>
    public class CharacterTurntable : MonoBehaviour
    {
        [SerializeField] private float rotationSpeed = 22f;
        [SerializeField] private bool autoRotate = true;

        private void Update()
        {
            if (autoRotate)
            {
                transform.Rotate(Vector3.up, rotationSpeed * Time.unscaledDeltaTime, Space.Self);
            }
        }

        public void ResetRotation()
        {
            transform.localRotation = Quaternion.identity;
        }
    }
}
