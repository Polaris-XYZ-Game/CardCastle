using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CardCastle.UI.PrepPhase
{
    public class PrepPhaseSelectableVisual : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        public Image background;
        public TextMeshProUGUI[] labels;
        public bool isTab;

        private static readonly Color NormalBackground = Hex(0x26, 0x26, 0x26);
        private static readonly Color HoverBackground = Hex(0xF2, 0xF2, 0xF2);
        private static readonly Color FocusedBackground = Hex(0x87, 0xCE, 0xEB);
        private static readonly Color PressedBackground = Hex(0xD0, 0xD0, 0xD0);
        private static readonly Color DisabledBackground = Hex(0x3A, 0x3A, 0x3A);
        private static readonly Color InactiveTabBackground = Hex(0x33, 0x33, 0x33);
        private static readonly Color NormalText = Hex(0xF2, 0xF2, 0xF2);
        private static readonly Color DarkText = Hex(0x20, 0x20, 0x20);
        private static readonly Color MutedText = Hex(0xB8, 0xB8, 0xB8);
        private static readonly Color DisabledText = Hex(0x88, 0x88, 0x88);
        private static readonly Color Accent = Hex(0x3F, 0x5F, 0xC4);

        private Button button;
        private Image underline;
        private bool pointerInside;
        private bool pointerDown;
        private bool focused;
        private bool selected;
        private bool lastInteractable = true;

        public static PrepPhaseSelectableVisual Ensure(Button targetButton, bool tab = false)
        {
            if (targetButton == null) return null;

            PrepPhaseSelectableVisual visual = targetButton.GetComponent<PrepPhaseSelectableVisual>();
            if (visual == null)
            {
                visual = targetButton.gameObject.AddComponent<PrepPhaseSelectableVisual>();
            }

            visual.isTab = tab;
            visual.CacheReferences();
            visual.Apply();
            return visual;
        }

        public void SetSelected(bool value)
        {
            selected = value;
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerInside = true;
            Apply();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
            pointerDown = false;
            Apply();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            pointerDown = true;
            EventSystem.current?.SetSelectedGameObject(gameObject, eventData);
            Apply();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pointerDown = false;
            Apply();
        }

        public void OnSelect(BaseEventData eventData)
        {
            focused = true;
            Apply();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            focused = false;
            pointerDown = false;
            Apply();
        }

        private void Awake()
        {
            CacheReferences();
        }

        private void OnEnable()
        {
            lastInteractable = button == null || button.interactable;
            Apply();
        }

        private void Update()
        {
            bool interactable = button == null || button.interactable;
            if (interactable == lastInteractable) return;

            lastInteractable = interactable;
            Apply();
        }

        private void OnDisable()
        {
            pointerInside = false;
            pointerDown = false;
            focused = false;
        }

        private void CacheReferences()
        {
            if (button == null) button = GetComponent<Button>();
            if (background == null && button != null) background = button.targetGraphic as Image;
            if (background == null) background = GetComponent<Image>();
            if (labels == null || labels.Length == 0) labels = GetComponentsInChildren<TextMeshProUGUI>(true);

            if (button != null)
            {
                button.transition = Selectable.Transition.None;
            }

            if (isTab)
            {
                EnsureUnderline();
            }
        }

        private void EnsureUnderline()
        {
            if (underline != null) return;

            Transform existing = transform.Find("SelectedUnderline");
            if (existing != null)
            {
                underline = existing.GetComponent<Image>();
                return;
            }

            GameObject underlineObject = new GameObject("SelectedUnderline", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            underlineObject.transform.SetParent(transform, false);
            underline = underlineObject.GetComponent<Image>();
            underline.raycastTarget = false;
            RectTransform rect = underlineObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.12f, 0f);
            rect.anchorMax = new Vector2(0.88f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 3f);
        }

        private void Apply()
        {
            CacheReferences();

            bool interactable = button == null || button.interactable;
            Color backgroundColor;
            Color textColor;

            if (!interactable)
            {
                backgroundColor = DisabledBackground;
                textColor = DisabledText;
            }
            else if (pointerDown)
            {
                backgroundColor = PressedBackground;
                textColor = DarkText;
            }
            else if (!isTab && (focused || selected))
            {
                backgroundColor = FocusedBackground;
                textColor = DarkText;
            }
            else if (pointerInside && !selected)
            {
                backgroundColor = HoverBackground;
                textColor = DarkText;
            }
            else if (isTab && !selected)
            {
                backgroundColor = InactiveTabBackground;
                textColor = MutedText;
            }
            else
            {
                backgroundColor = NormalBackground;
                textColor = NormalText;
            }

            if (background != null) background.color = backgroundColor;
            if (labels != null)
            {
                for (int i = 0; i < labels.Length; i++)
                {
                    if (labels[i] != null) labels[i].color = textColor;
                }
            }

            if (underline != null)
            {
                underline.enabled = isTab && selected;
                underline.color = Accent;
            }
        }

        private static Color Hex(byte r, byte g, byte b)
        {
            return new Color32(r, g, b, 255);
        }
    }
}
