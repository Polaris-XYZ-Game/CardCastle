using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardCastle.UI
{
    public class ButtonTextHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public TextMeshProUGUI targetText;
        public Color hoverColor = new Color(1f, 0.78f, 0.18f, 1f);
        public Color disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.75f);
        [Min(1f)] public float hoverFontSizeScale = 1.12f;
        [Min(0.01f)] public float transitionDuration = 0.14f;

        private Button button;
        private Color normalColor;
        private float normalFontSize;
        private float progress;
        private bool pointerInside;
        private bool initialized;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        private void OnEnable()
        {
            InitializeIfNeeded();
            pointerInside = false;
            progress = 0f;
            Apply(0f);
        }

        private void OnDisable()
        {
            pointerInside = false;
            progress = 0f;
            Apply(0f);
        }

        private void Update()
        {
            if (targetText == null) return;

            if (!IsInteractable())
            {
                progress = 0f;
                ApplyDisabled();
                return;
            }

            float targetProgress = pointerInside && IsInteractable() ? 1f : 0f;
            progress = Mathf.MoveTowards(
                progress,
                targetProgress,
                Time.unscaledDeltaTime / Mathf.Max(0.01f, transitionDuration)
            );

            Apply(progress);
        }

        public void Configure(Color color, float fontSizeScale, float duration)
        {
            InitializeIfNeeded();
            hoverColor = color;
            hoverFontSizeScale = Mathf.Max(1f, fontSizeScale);
            transitionDuration = Mathf.Max(0.01f, duration);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerInside = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
        }

        private void InitializeIfNeeded()
        {
            if (button == null) button = GetComponent<Button>();
            if (targetText == null) targetText = GetComponentInChildren<TextMeshProUGUI>(true);
            if (initialized || targetText == null) return;

            normalColor = targetText.color;
            normalFontSize = targetText.fontSize;
            initialized = true;
        }

        private bool IsInteractable()
        {
            return button == null || button.interactable;
        }

        private void Apply(float amount)
        {
            if (!initialized || targetText == null) return;

            targetText.color = Color.Lerp(normalColor, hoverColor, amount);
            targetText.fontSize = Mathf.Lerp(normalFontSize, normalFontSize * hoverFontSizeScale, amount);
        }

        private void ApplyDisabled()
        {
            if (!initialized || targetText == null) return;

            targetText.color = disabledColor;
            targetText.fontSize = normalFontSize;
        }
    }
}
