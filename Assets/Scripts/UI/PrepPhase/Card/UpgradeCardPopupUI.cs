using System;
using UnityEngine;
using UnityEngine.UI;

namespace CardCastle.UI.PrepPhase
{
    public class UpgradeCardPopupUI : MonoBehaviour
    {
        [Header("Panel Root")]
        public GameObject panelRoot;

        [Header("Card Views")]
        public Transform currentCardContainer;
        public Transform resultCardContainer;
        public GameObject cardItemPrefab;
        public CardViewUI currentCardView;
        public CardViewUI resultCardView;

        [Header("Actions")]
        public Button confirmButton;
        public Button cancelButton;

        private Action confirmCallback;
        private Action cancelCallback;
        private CardViewUI spawnedCurrentCardView;
        private CardViewUI spawnedResultCardView;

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

        public void Show(CardDataSO currentCard, CardDataSO resultCard, Action onConfirm, Action onCancel)
        {
            confirmCallback = onConfirm;
            cancelCallback = onCancel;

            EnsureSpawnedCardViews();

            if (spawnedCurrentCardView != null) spawnedCurrentCardView.Bind(currentCard);
            if (spawnedResultCardView != null) spawnedResultCardView.Bind(resultCard);
            if (currentCardView != null) currentCardView.Bind(currentCard);
            if (resultCardView != null) resultCardView.Bind(resultCard);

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

        private void EnsureSpawnedCardViews()
        {
            if (cardItemPrefab == null) return;

            if (spawnedCurrentCardView == null && currentCardContainer != null)
            {
                spawnedCurrentCardView = PrepCardViewFactory.SpawnCardView(cardItemPrefab, currentCardContainer, "UpgradeCurrentCard");
            }

            if (spawnedResultCardView == null && resultCardContainer != null)
            {
                spawnedResultCardView = PrepCardViewFactory.SpawnCardView(cardItemPrefab, resultCardContainer, "UpgradeResultCard");
            }
        }
    }
}
