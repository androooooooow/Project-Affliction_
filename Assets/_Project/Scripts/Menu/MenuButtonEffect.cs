using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectAffliction.UI
{
    /// <summary>
    /// Smooth horror-styled hover, selection, and press feedback for main menu buttons.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.UI.Button))]
    public class MenuButtonEffect : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler,
        ISelectHandler,
        IDeselectHandler
    {
        [Header("References")]
        [SerializeField] private TextMeshProUGUI labelText;
        [SerializeField] private UnityEngine.UI.Image accentBar;

        [Header("Colors")]
        [SerializeField] private Color normalColor = new Color(0.90f, 0.88f, 0.83f, 0.94f);
        [SerializeField] private Color hoverColor = new Color(0.88f, 0.24f, 0.20f, 1.0f);
        [SerializeField] private Color pressedColor = new Color(0.60f, 0.12f, 0.10f, 1.0f);

        [Header("Motion")]
        [SerializeField] private float hoverSlideX = 16f;
        [SerializeField] private float hoverScale = 1.03f;
        [SerializeField] private float transitionSpeed = 14f;

        private RectTransform _labelRect;
        private Vector2 _baseLabelPos;
        private bool _isHovered;
        private bool _isSelected;
        private bool _isPressed;
        private float _currentBlend;

        private void Awake()
        {
            if (labelText == null)
            {
                labelText = GetComponentInChildren<TextMeshProUGUI>();
            }

            if (labelText != null)
            {
                _labelRect = labelText.rectTransform;
                _baseLabelPos = _labelRect.anchoredPosition;
                labelText.color = normalColor;
            }

            if (accentBar != null)
            {
                Color barColor = accentBar.color;
                barColor.a = 0f;
                accentBar.color = barColor;
            }
        }

        private void OnDisable()
        {
            _isHovered = false;
            _isSelected = false;
            _isPressed = false;
            _currentBlend = 0f;
            ApplyVisuals(0f);
        }

        private void Update()
        {
            float targetBlend = (_isHovered || _isSelected) ? 1f : 0f;
            float step = 1f - Mathf.Exp(-transitionSpeed * Time.unscaledDeltaTime);
            _currentBlend = Mathf.Lerp(_currentBlend, targetBlend, step);
            ApplyVisuals(_currentBlend);
        }

        public void OnPointerEnter(PointerEventData eventData) => _isHovered = true;
        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            _isPressed = false;
        }

        public void OnPointerDown(PointerEventData eventData) => _isPressed = true;
        public void OnPointerUp(PointerEventData eventData) => _isPressed = false;
        public void OnSelect(BaseEventData eventData) => _isSelected = true;
        public void OnDeselect(BaseEventData eventData) => _isSelected = false;

        private void ApplyVisuals(float blend)
        {
            if (labelText != null)
            {
                Color targetColor = _isPressed
                    ? pressedColor
                    : Color.Lerp(normalColor, hoverColor, blend);
                labelText.color = targetColor;

                if (_labelRect != null)
                {
                    _labelRect.anchoredPosition = _baseLabelPos + new Vector2(hoverSlideX * blend, 0f);
                    float scale = Mathf.Lerp(1f, hoverScale, blend);
                    _labelRect.localScale = new Vector3(scale, scale, 1f);
                }
            }

            if (accentBar != null)
            {
                Color barColor = hoverColor;
                barColor.a = blend * 0.9f;
                accentBar.color = barColor;
            }
        }
    }
}
