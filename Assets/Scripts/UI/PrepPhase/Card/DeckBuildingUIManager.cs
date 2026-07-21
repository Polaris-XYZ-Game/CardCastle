using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace CardCastle.UI.PrepPhase
{
    public enum PrepDeckPendingAction
    {
        None,
        Upgrade,
        Remove
    }

    public class DeckBuildingUIManager : MonoBehaviour
    {
        [Header("Top Info")]
        public TextMeshProUGUI apDisplay;
        public TextMeshProUGUI deckCountText;
        public TextMeshProUGUI selectedCardInfoText;

        [Header("Deck List")]
        public Transform deckListContainer;
        public GameObject cardItemPrefab;
        public bool autoAddButtonToCardItem = true;
        public float selectedCardScale = 1.05f;
        public float normalCardScale = 1f;
        [Range(0f, 1f)] public float disabledCardAlpha = 0.4f;

        [Header("View Button")]
        [FormerlySerializedAs("reserveViewButton")]
        public Button cardViewButton;

        [Header("Action Buttons")]
        public Button recruitButton;
        public Button upgradeButton;
        public Button removeButton;
        public TextMeshProUGUI recruitCostText;
        public TextMeshProUGUI upgradeCostText;
        public TextMeshProUGUI removeCostText;
        public Image upgradeButtonImage;
        public Image removeButtonImage;
        public Color actionButtonNormalColor = Color.white;
        public Color actionButtonArmedColor = new Color(1f, 0.88f, 0.45f, 1f);

        [Header("Action Costs")]
        public int recruitCost = 2;
        public int upgradeCost = 2;
        public int currentRemoveCost = 2;

        [Header("Popup Managers")]
        public RecruitCardPopupUI recruitPopupUI;
        public UpgradeCardPopupUI upgradePopupUI;
        public RemoveCardPopupUI removePopupUI;

        private PrepDeckPendingAction pendingAction = PrepDeckPendingAction.None;
        private readonly List<CardDataSO> currentRecruitOptions = new List<CardDataSO>();
        private readonly List<GameObject> spawnedDeckCardItems = new List<GameObject>();
        private PrepPhaseSelectableVisual upgradeButtonVisual;
        private PrepPhaseSelectableVisual removeButtonVisual;
        private int selectedCardIndex = -1;
        private int popupCardIndex = -1;

        private void OnEnable()
        {
            EventBus.Subscribe<APChangedEvent>(OnAPChanged);
            EventBus.Subscribe<MasterDeckChangedEvent>(OnMasterDeckChanged);

            if (cardViewButton) cardViewButton.onClick.AddListener(ShowCards);
            if (recruitButton) recruitButton.onClick.AddListener(RequestRecruitCard);
            if (upgradeButton) upgradeButton.onClick.AddListener(ArmUpgradeMode);
            if (removeButton) removeButton.onClick.AddListener(ArmRemoveMode);

            CacheActionButtonVisuals();

            if (LevelManager.Instance != null)
            {
                UpdateAPDisplay(LevelManager.Instance.actionPoints);
            }

            if (recruitPopupUI != null) recruitPopupUI.Hide();
            if (upgradePopupUI != null) upgradePopupUI.Hide();
            if (removePopupUI != null) removePopupUI.Hide();

            ShowCards();
            UpdateAllHandleCost();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<APChangedEvent>(OnAPChanged);
            EventBus.Unsubscribe<MasterDeckChangedEvent>(OnMasterDeckChanged);

            if (cardViewButton) cardViewButton.onClick.RemoveListener(ShowCards);
            if (recruitButton) recruitButton.onClick.RemoveListener(RequestRecruitCard);
            if (upgradeButton) upgradeButton.onClick.RemoveListener(ArmUpgradeMode);
            if (removeButton) removeButton.onClick.RemoveListener(ArmRemoveMode);

            ClearSpawnedDeckCardItems();
        }

        private void OnAPChanged(APChangedEvent evt)
        {
            UpdateAPDisplay(evt.currentAP);
            UpdateAllHandleCost();
            RefreshActionButtons();
        }

        private void OnMasterDeckChanged(MasterDeckChangedEvent evt)
        {
            RefreshDeckView();
        }

        private void UpdateAPDisplay(int ap)
        {
            if (apDisplay != null)
            {
                apDisplay.text = $"AP: {ap}";
            }
        }

        public void UpdateAllHandleCost()
        {
            recruitCostText.text = "-" + recruitCost.ToString();
            upgradeCostText.text = "-" + upgradeCost.ToString();
            removeCostText.text = "-" + currentRemoveCost.ToString();
        }

        public void ShowCards()
        {
            selectedCardIndex = -1;
            CancelPendingAction();
            RefreshDeckView();
        }

        public void ArmUpgradeMode()
        {
            if (pendingAction == PrepDeckPendingAction.Upgrade)
            {
                CancelPendingAction();
                ClearActionButtonFocus(upgradeButton);
                return;
            }

            if (!HasEnoughAP(upgradeCost))
            {
                RefreshActionButtons();
                return;
            }

            SetPendingAction(PrepDeckPendingAction.Upgrade);
            RefreshDeckView();
        }

        public void ArmRemoveMode()
        {
            if (pendingAction == PrepDeckPendingAction.Remove)
            {
                CancelPendingAction();
                ClearActionButtonFocus(removeButton);
                return;
            }

            if (!HasEnoughAP(currentRemoveCost))
            {
                RefreshActionButtons();
                return;
            }

            SetPendingAction(PrepDeckPendingAction.Remove);
            RefreshDeckView();
        }

        public void RequestRecruitCard()
        {
            if (!HasEnoughAP(recruitCost))
            {
                RefreshActionButtons();
                return;
            }

            if (recruitPopupUI == null || DeckManager.Instance == null) return;

            CancelPendingAction();

            currentRecruitOptions.Clear();
            currentRecruitOptions.AddRange(DeckManager.Instance.GenerateRecruitOptions(3));
            recruitPopupUI.Show(currentRecruitOptions, ConfirmRecruit, CancelRecruitPopup);
        }

        public void SelectDeckCard(int index)
        {
            if (pendingAction == PrepDeckPendingAction.Upgrade
                && DeckManager.Instance != null
                && !DeckManager.Instance.CanUpgradeCardAtIndex(index))
            {
                return;
            }

            selectedCardIndex = index;
            RefreshSelectedCardInfo();

            switch (pendingAction)
            {
                case PrepDeckPendingAction.Upgrade:
                    OpenUpgradePopup(index);
                    break;
                case PrepDeckPendingAction.Remove:
                    OpenRemovePopup(index);
                    break;
            }
        }

        private void ConfirmRecruit(int optionIndex)
        {
            if (!HasEnoughAP(recruitCost)) return;
            if (optionIndex < 0 || optionIndex >= currentRecruitOptions.Count) return;
            if (DeckManager.Instance == null || LevelManager.Instance == null) return;

            CardDataSO chosenCard = currentRecruitOptions[optionIndex];
            if (chosenCard == null) return;
            if (!LevelManager.Instance.TryConsumeAP(recruitCost)) return;

            DeckManager.Instance.AddCardToMasterDeck(chosenCard);
            currentRecruitOptions.Clear();

            if (recruitPopupUI != null) recruitPopupUI.Hide();
            RefreshActionButtons();
        }

        private void CancelRecruitPopup()
        {
            currentRecruitOptions.Clear();
            if (recruitPopupUI != null) recruitPopupUI.Hide();
            RefreshActionButtons();
        }

        private void ConfirmUpgrade()
        {
            if (popupCardIndex < 0 || !HasEnoughAP(upgradeCost)) return;
            if (DeckManager.Instance == null || LevelManager.Instance == null) return;

            CardDataSO selectedCard = DeckManager.Instance.GetCardAt(popupCardIndex);
            if (selectedCard == null || selectedCard.upgradedCard == null) return;
            if (!LevelManager.Instance.TryConsumeAP(upgradeCost)) return;

            DeckManager.Instance.UpgradeCardAtIndex(popupCardIndex);
            CloseUpgradeFlow();
        }

        private void CancelUpgradePopup()
        {
            CloseUpgradeFlow();
        }

        private void ConfirmRemove()
        {
            if (popupCardIndex < 0 || !HasEnoughAP(currentRemoveCost)) return;
            if (DeckManager.Instance == null || LevelManager.Instance == null) return;

            if (!LevelManager.Instance.TryConsumeAP(currentRemoveCost)) return;

            if (DeckManager.Instance.RemoveCardAtIndex(popupCardIndex))
            {
                currentRemoveCost += 2;
            }

            CloseRemoveFlow();
        }

        private void CancelRemovePopup()
        {
            CloseRemoveFlow();
        }

        private void OpenUpgradePopup(int index)
        {
            if (DeckManager.Instance == null)
            {
                CancelPendingAction();
                return;
            }

            CardDataSO card = DeckManager.Instance.GetCardAt(index);
            if (card == null || card.upgradedCard == null)
            {
                CancelPendingAction();
                return;
            }

            popupCardIndex = index;
            if (upgradePopupUI != null)
            {
                upgradePopupUI.Show(card, card.upgradedCard, ConfirmUpgrade, CancelUpgradePopup);
            }
        }

        private void OpenRemovePopup(int index)
        {
            if (DeckManager.Instance == null)
            {
                CancelPendingAction();
                return;
            }

            CardDataSO card = DeckManager.Instance.GetCardAt(index);
            if (card == null)
            {
                CancelPendingAction();
                return;
            }

            popupCardIndex = index;
            if (removePopupUI != null)
            {
                removePopupUI.Show(card, currentRemoveCost, ConfirmRemove, CancelRemovePopup);
            }
        }

        private void CloseUpgradeFlow()
        {
            if (upgradePopupUI != null) upgradePopupUI.Hide();
            popupCardIndex = -1;
            pendingAction = PrepDeckPendingAction.None;
            RefreshDeckView();
        }

        private void CloseRemoveFlow()
        {
            if (removePopupUI != null) removePopupUI.Hide();
            popupCardIndex = -1;
            pendingAction = PrepDeckPendingAction.None;
            RefreshDeckView();
        }

        private void CancelPendingAction()
        {
            pendingAction = PrepDeckPendingAction.None;
            popupCardIndex = -1;
            UpdateActionButtonVisuals();
            if (upgradePopupUI != null) upgradePopupUI.Hide();
            if (removePopupUI != null) removePopupUI.Hide();
            RefreshDeckCardItemStates();
        }

        private void SetPendingAction(PrepDeckPendingAction action)
        {
            pendingAction = action;
            popupCardIndex = -1;

            if (upgradePopupUI != null) upgradePopupUI.Hide();
            if (removePopupUI != null) removePopupUI.Hide();
        }

        private void RefreshDeckView()
        {
            List<CardDataSO> deck = DeckManager.Instance != null ? DeckManager.Instance.GetMasterDeck() : null;
            int deckCount = deck != null ? deck.Count : 0;

            if (deckCountText != null)
            {
                deckCountText.text = $"牌库 {deckCount}";
            }

            RebuildDeckCardItems(deck);
            RefreshSelectedCardInfo(deck);

            RefreshActionButtons();
        }

        private void RefreshSelectedCardInfo()
        {
            List<CardDataSO> deck = DeckManager.Instance != null ? DeckManager.Instance.GetMasterDeck() : null;
            RefreshSelectedCardInfo(deck);
        }

        private void RefreshSelectedCardInfo(List<CardDataSO> deck)
        {
            if (selectedCardInfoText != null)
            {
                selectedCardInfoText.text = BuildSelectedCardInfo(deck);
            }
        }

        private void RefreshActionButtons()
        {
            if (recruitButton != null)
            {
                recruitButton.interactable = HasEnoughAP(recruitCost);
            }

            if (upgradeButton != null)
            {
                upgradeButton.interactable = HasEnoughAP(upgradeCost);
            }

            if (removeButton != null)
            {
                removeButton.interactable = HasEnoughAP(currentRemoveCost);
            }

            UpdateActionButtonVisuals();
        }

        private void UpdateActionButtonVisuals()
        {
            if (upgradeButtonVisual != null)
            {
                upgradeButtonVisual.SetSelected(pendingAction == PrepDeckPendingAction.Upgrade);
            }
            else if (upgradeButtonImage != null)
            {
                upgradeButtonImage.color = pendingAction == PrepDeckPendingAction.Upgrade
                    ? actionButtonArmedColor
                    : actionButtonNormalColor;
            }

            if (removeButtonVisual != null)
            {
                removeButtonVisual.SetSelected(pendingAction == PrepDeckPendingAction.Remove);
            }
            else if (removeButtonImage != null)
            {
                removeButtonImage.color = pendingAction == PrepDeckPendingAction.Remove
                    ? actionButtonArmedColor
                    : actionButtonNormalColor;
            }
        }

        private void CacheActionButtonVisuals()
        {
            PrepPhaseSelectableVisual.Ensure(recruitButton);
            upgradeButtonVisual = PrepPhaseSelectableVisual.Ensure(upgradeButton);
            removeButtonVisual = PrepPhaseSelectableVisual.Ensure(removeButton);
        }

        private void ClearActionButtonFocus(Button actionButton)
        {
            if (actionButton == null || EventSystem.current == null) return;
            if (EventSystem.current.currentSelectedGameObject != actionButton.gameObject) return;

            EventSystem.current.SetSelectedGameObject(null);
        }

        private bool HasEnoughAP(int amount)
        {
            return LevelManager.Instance != null && LevelManager.Instance.actionPoints >= amount;
        }

        private string GetTypeLabel(CardDataSO card)
        {
            if (card == null) return "未知";
            return "卡牌";
        }

        private string GetCostLabel(CardDataSO card)
        {
            if (card == null) return "-";
            return "无";
        }

        private string BuildSelectedCardInfo(List<CardDataSO> deck)
        {
            if (deck == null || selectedCardIndex < 0 || selectedCardIndex >= deck.Count)
            {
                return "未选择卡牌";
            }

            CardDataSO card = deck[selectedCardIndex];
            if (card == null) return "未选择卡牌";

            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            return $"{card.cardName}\n类型: {GetTypeLabel(card)}\n描述: {card.GetDynamicDescription(player)}\n费用: {GetCostLabel(card)}";
        }

        private void RebuildDeckCardItems(List<CardDataSO> deck)
        {
            ClearSpawnedDeckCardItems();

            if (deckListContainer == null || cardItemPrefab == null || deck == null)
            {
                return;
            }

            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;

            for (int i = 0; i < deck.Count; i++)
            {
                CardDataSO card = deck[i];
                if (card == null) continue;

                GameObject item = Instantiate(cardItemPrefab, deckListContainer);
                item.name = $"DeckCard_{i}_{card.cardName}";
                spawnedDeckCardItems.Add(item);

                CardViewUI cardView = PrepCardViewFactory.EnsureCardView(item);
                cardView.Bind(card, player);

                bool isDisabledInUpgradeMode = pendingAction == PrepDeckPendingAction.Upgrade
                    && DeckManager.Instance != null
                    && !DeckManager.Instance.CanUpgradeCardAtIndex(i);

                Button button = PrepCardViewFactory.EnsureButton(item, autoAddButtonToCardItem);
                if (button != null)
                {
                    int capturedIndex = i;
                    button.onClick.AddListener(() => SelectDeckCard(capturedIndex));
                    button.interactable = !isDisabledInUpgradeMode;
                }

                ApplyDeckCardVisual(item, isDisabledInUpgradeMode);
            }
        }

        private void RefreshDeckCardItemStates()
        {
            List<CardDataSO> deck = DeckManager.Instance != null ? DeckManager.Instance.GetMasterDeck() : null;
            if (deck == null) return;

            for (int i = 0; i < spawnedDeckCardItems.Count; i++)
            {
                GameObject item = spawnedDeckCardItems[i];
                if (item == null) continue;

                bool isDisabledInUpgradeMode = pendingAction == PrepDeckPendingAction.Upgrade
                    && DeckManager.Instance != null
                    && !DeckManager.Instance.CanUpgradeCardAtIndex(i);

                Button button = item.GetComponent<Button>();
                if (button != null)
                {
                    button.interactable = !isDisabledInUpgradeMode;
                }

                ApplyDeckCardVisual(item, isDisabledInUpgradeMode);
            }
        }

        private void ApplyDeckCardVisual(GameObject item, bool isDisabled)
        {
            if (item == null) return;

            CanvasGroup canvasGroup = item.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = item.AddComponent<CanvasGroup>();
            }

            canvasGroup.alpha = isDisabled ? disabledCardAlpha : 1f;

            PrepCardHoverScale hoverScale = item.GetComponent<PrepCardHoverScale>();
            if (hoverScale == null)
            {
                hoverScale = item.AddComponent<PrepCardHoverScale>();
            }

            hoverScale.Configure(normalCardScale, selectedCardScale, !isDisabled);
        }

        private void ClearSpawnedDeckCardItems()
        {
            PrepCardViewFactory.ClearSpawnedItems(spawnedDeckCardItems);
        }
    }
}
