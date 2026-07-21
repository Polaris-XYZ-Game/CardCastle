using UnityEngine;
using UnityEngine.EventSystems;

namespace CardCastle.UI.PrepPhase
{
    public class PrepCardHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private float normalScale = 1f;
        private float hoverScale = 1.05f;
        private bool hoverEnabled = true;
        private bool isSelected;
        private bool pointerInside;

        public void Configure(float normalScale, float hoverScale, bool hoverEnabled, bool isSelected = false)
        {
            this.normalScale = normalScale;
            this.hoverScale = hoverScale;
            this.hoverEnabled = hoverEnabled;
            this.isSelected = isSelected;
            ApplyCurrentScale();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerInside = true;
            ApplyCurrentScale();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
            ApplyCurrentScale();
        }

        private void OnDisable()
        {
            pointerInside = false;
            ApplyCurrentScale();
        }

        private void ApplyCurrentScale()
        {
            float scale = isSelected || (hoverEnabled && pointerInside) ? hoverScale : normalScale;
            transform.localScale = Vector3.one * scale;
        }
    }
}
