using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CardCastle.UI.PrepPhase
{
    public class RecruitCardPopupUI : MonoBehaviour
    {
        [Header("Panel Root")]
        public GameObject panelRoot;

        [Header("Options")]
        public Button[] optionButtons = new Button[0];
        public CardViewUI[] optionCardViews = new CardViewUI[0];

        [Header("Actions")]
        public Button confirmButton;
        public Button cancelButton;

        [Header("Selection Visuals")]
        public float selectedOptionScale = 1.05f;
        public float normalOptionScale = 0.96f;
        [Range(0f, 1f)] public float selectedOptionAlpha = 1f;
        [Range(0f, 1f)] public float normalOptionAlpha = 0.72f;

        private readonly List<CardDataSO> currentOptions = new List<CardDataSO>();
        private UnityAction[] optionHandlers;
        private Action<int> confirmCallback;
        private Action cancelCallback;
        private int selectedIndex = -1;

        private void OnEnable()
        {
            BindOptionButtons();
            if (confirmButton) confirmButton.onClick.AddListener(ConfirmSelection);
            if (cancelButton) cancelButton.onClick.AddListener(CancelSelection);
        }

        private void OnDisable()
        {
            UnbindOptionButtons();
            if (confirmButton) confirmButton.onClick.RemoveListener(ConfirmSelection);
            if (cancelButton) cancelButton.onClick.RemoveListener(CancelSelection);
        }

        public void Show(IReadOnlyList<CardDataSO> options, Action<int> onConfirm, Action onCancel)
        {
            currentOptions.Clear();
            if (options != null)
            {
                for (int i = 0; i < options.Count; i++)
                {
                    currentOptions.Add(options[i]);
                }
            }

            confirmCallback = onConfirm;
            cancelCallback = onCancel;
            selectedIndex = -1;

            RefreshView();
            SetVisible(true);
        }

        public void Hide()
        {
            SetVisible(false);
            currentOptions.Clear();
            selectedIndex = -1;
            confirmCallback = null;
            cancelCallback = null;
        }

        public void SelectOption(int index)
        {
            if (index < 0 || index >= currentOptions.Count) return;
            selectedIndex = index;
            RefreshView();
        }

        private void ConfirmSelection()
        {
            if (selectedIndex < 0 || selectedIndex >= currentOptions.Count) return;
            confirmCallback?.Invoke(selectedIndex);
        }

        private void CancelSelection()
        {
            cancelCallback?.Invoke();
        }

        private void RefreshView()
        {
            for (int i = 0; i < optionButtons.Length; i++)
            {
                bool hasOption = i < currentOptions.Count && currentOptions[i] != null;
                CardDataSO card = hasOption ? currentOptions[i] : null;

                if (optionButtons[i] != null)
                {
                    optionButtons[i].gameObject.SetActive(hasOption);
                    optionButtons[i].interactable = hasOption;
                    ApplyOptionVisual(optionButtons[i].gameObject, hasOption && i == selectedIndex, hasOption);
                }

                if (i < optionCardViews.Length && optionCardViews[i] != null)
                {
                    optionCardViews[i].gameObject.SetActive(hasOption);
                    ApplyOptionVisual(optionCardViews[i].gameObject, hasOption && i == selectedIndex, hasOption);
                    if (hasOption)
                    {
                        optionCardViews[i].Bind(card);
                    }
                    else
                    {
                        optionCardViews[i].Clear();
                    }
                }
            }

            if (confirmButton != null)
            {
                confirmButton.interactable = selectedIndex >= 0 && selectedIndex < currentOptions.Count;
            }
        }

        private void ApplyOptionVisual(GameObject optionObject, bool isSelected, bool canHover)
        {
            if (optionObject == null) return;

            CanvasGroup canvasGroup = optionObject.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = optionObject.AddComponent<CanvasGroup>();
            }

            canvasGroup.alpha = isSelected ? selectedOptionAlpha : normalOptionAlpha;

            PrepCardHoverScale hoverScale = optionObject.GetComponent<PrepCardHoverScale>();
            if (hoverScale == null)
            {
                hoverScale = optionObject.AddComponent<PrepCardHoverScale>();
            }

            hoverScale.Configure(normalOptionScale, selectedOptionScale, canHover, isSelected);
        }

        private void SetVisible(bool isVisible)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(isVisible);
            }
        }

        private void BindOptionButtons()
        {
            optionHandlers = new UnityAction[optionButtons.Length];
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] == null) continue;
                int capturedIndex = i;
                optionHandlers[i] = () => SelectOption(capturedIndex);
                optionButtons[i].onClick.AddListener(optionHandlers[i]);
            }
        }

        private void UnbindOptionButtons()
        {
            if (optionHandlers == null) return;

            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] != null && i < optionHandlers.Length && optionHandlers[i] != null)
                {
                    optionButtons[i].onClick.RemoveListener(optionHandlers[i]);
                }
            }

            optionHandlers = null;
        }
    }
}
