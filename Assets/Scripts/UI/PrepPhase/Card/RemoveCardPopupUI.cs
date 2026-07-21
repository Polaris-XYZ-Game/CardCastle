using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardCastle.UI.PrepPhase
{
    public class RemoveCardPopupUI : MonoBehaviour
    {
        [Header("Panel Root")]
        public GameObject panelRoot;

        [Header("Card View")]
        public Transform cardContainer;
        public GameObject cardItemPrefab;
        public CardViewUI cardView;
        public TextMeshProUGUI costText;

        [Header("Actions")]
        public Button confirmButton;
        public Button cancelButton;

        private Action confirmCallback;
        private Action cancelCallback;
        private CardViewUI spawnedCardView;

        private void OnEnable()
        {
            if (confirmButton) confirmButton.onClick.AddListener(Confirm);
            if (cancelButton) cancelButton.onClick.AddListener(Cancel);
        }

        private void OnDisable()
        {
            if (confirmButton) confirmButton.onClick.RemoveListener(Confirm);
            if (cancelButton) cancelButton.onClick.RemoveListener(Cancel);
        }

        public void Show(CardDataSO card, int removeCost, Action onConfirm, Action onCancel)
        {
            confirmCallback = onConfirm;
            cancelCallback = onCancel;

            EnsureSpawnedCardView();

            if (spawnedCardView != null) spawnedCardView.Bind(card);
            if (cardView != null) cardView.Bind(card);
            if (costText != null) costText.text = $"删除消耗 {removeCost} AP";

            SetVisible(true);
        }

        public void Hide()
        {
            confirmCallback = null;
            cancelCallback = null;
            SetVisible(false);
        }

        private void Confirm()
        {
            confirmCallback?.Invoke();
        }

        private void Cancel()
        {
            cancelCallback?.Invoke();
        }

        private void SetVisible(bool isVisible)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(isVisible);
            }
        }

        private void EnsureSpawnedCardView()
        {
            if (spawnedCardView != null || cardContainer == null || cardItemPrefab == null) return;

            spawnedCardView = PrepCardViewFactory.SpawnCardView(cardItemPrefab, cardContainer, "RemoveCard");
        }
    }
}
