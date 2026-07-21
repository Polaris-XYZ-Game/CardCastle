using System.Collections.Generic;
using CardCastle.Entity;
using CardCastle.UI.PrepPhase;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardCastle.UI
{
    public class PauseMenuUIManager : MonoBehaviour
    {
        [Header("Panel")]
        public GameObject panelRoot;
        public KeyCode toggleKey = KeyCode.Escape;
        public bool allowEscapeClose = true;
        public bool hideExistingContainerChildren = true;

        [Header("Cards")]
        public Transform cardListContainer;
        public GameObject cardItemPrefab;
        public TextMeshProUGUI deckCountText;
        public string cardPrefabResourcesPath = "Prefabs/UI/CardUI";

        [Header("Items")]
        public Transform itemListContainer;
        public GameObject itemSlotPrefab;
        public string itemPrefabResourcesPath = "Prefabs/UI/Item";

        [Header("Buttons")]
        public Button continueButton;
        public Button returnTitleButton;
        public Button abandonButton;
        public Button settingsButton;
        public bool disableUnimplementedButtons = true;
        public string titleSceneName = "MainMenuScene";

        private readonly List<GameObject> spawnedCardItems = new List<GameObject>();
        private readonly List<GameObject> spawnedItemSlots = new List<GameObject>();
        private readonly List<GameObject> cardDesignChildren = new List<GameObject>();
        private readonly List<GameObject> itemDesignChildren = new List<GameObject>();
        private CanvasGroup panelCanvasGroup;
        private float previousTimeScale = 1f;
        private bool isOpen;

        private void Awake()
        {
            if (panelRoot == null) panelRoot = gameObject;

            panelCanvasGroup = panelRoot.GetComponent<CanvasGroup>();
            if (panelCanvasGroup == null)
            {
                panelCanvasGroup = panelRoot.AddComponent<CanvasGroup>();
            }

            LoadDefaultPrefabsIfNeeded();
            CacheDesignChildren();
            SetPanelVisible(false);
        }

        private void OnEnable()
        {
            if (continueButton != null) continueButton.onClick.AddListener(OnContinueClicked);
            if (returnTitleButton != null) returnTitleButton.onClick.AddListener(OnReturnTitleClicked);
            if (abandonButton != null) abandonButton.onClick.AddListener(OnAbandonClicked);

            EventBus.Subscribe<MasterDeckChangedEvent>(OnMasterDeckChanged);
            EventBus.Subscribe<ItemInventoryChangedEvent>(OnItemInventoryChanged);

            ApplyUnimplementedButtonState();
        }

        private void OnDisable()
        {
            if (continueButton != null) continueButton.onClick.RemoveListener(OnContinueClicked);
            if (returnTitleButton != null) returnTitleButton.onClick.RemoveListener(OnReturnTitleClicked);
            if (abandonButton != null) abandonButton.onClick.RemoveListener(OnAbandonClicked);

            EventBus.Unsubscribe<MasterDeckChangedEvent>(OnMasterDeckChanged);
            EventBus.Unsubscribe<ItemInventoryChangedEvent>(OnItemInventoryChanged);
        }

        private void Update()
        {
            if (!Input.GetKeyDown(toggleKey)) return;

            if (isOpen)
            {
                if (allowEscapeClose) Hide();
            }
            else
            {
                Show();
            }
        }

        public void Show()
        {
            if (isOpen) return;

            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            isOpen = true;

            RefreshAll();
            SetPanelVisible(true);
        }

        public void Hide()
        {
            if (!isOpen) return;

            ClearSpawnedItems(spawnedCardItems);
            ClearSpawnedItems(spawnedItemSlots);
            SetPanelVisible(false);

            isOpen = false;
            Time.timeScale = previousTimeScale;
        }

        private void OnContinueClicked()
        {
            Hide();
        }

        private void OnReturnTitleClicked()
        {
            SaveGameService.EnsureCheckpointWritten();
            Time.timeScale = 1f;
            SceneTransitionManager.LoadScene(titleSceneName);
        }

        private void OnAbandonClicked()
        {
            SaveGameService.DeleteSave();
            Time.timeScale = 1f;
            SceneTransitionManager.LoadScene(titleSceneName);
        }

        private void RefreshAll()
        {
            RefreshDeckCards();
            RefreshInventoryItems();
        }

        private void OnMasterDeckChanged(MasterDeckChangedEvent evt)
        {
            if (isOpen) RefreshDeckCards();
        }

        private void OnItemInventoryChanged(ItemInventoryChangedEvent evt)
        {
            if (isOpen) RefreshInventoryItems();
        }

        private void RefreshDeckCards()
        {
            ClearSpawnedItems(spawnedCardItems);
            SetChildrenActive(cardDesignChildren, false);

            List<CardDataSO> deck = DeckManager.Instance != null ? DeckManager.Instance.GetMasterDeck() : null;
            int deckCount = deck != null ? deck.Count : 0;
            if (deckCountText != null) deckCountText.text = $"牌库 {deckCount}";

            if (cardListContainer == null || cardItemPrefab == null || deck == null) return;

            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            for (int i = 0; i < deck.Count; i++)
            {
                CardDataSO card = deck[i];
                if (card == null) continue;

                GameObject item = Instantiate(cardItemPrefab, cardListContainer);
                item.name = $"PauseDeckCard_{i}_{card.cardName}";
                spawnedCardItems.Add(item);

                CardViewUI cardView = PrepCardViewFactory.EnsureCardView(item);
                if (cardView != null)
                {
                    cardView.Bind(card, player);
                }
            }
        }

        private void RefreshInventoryItems()
        {
            ClearSpawnedItems(spawnedItemSlots);
            SetChildrenActive(itemDesignChildren, false);

            if (itemListContainer == null || itemSlotPrefab == null || ItemManager.Instance == null) return;

            IReadOnlyList<OwnedItemStack> ownedItems = ItemManager.Instance.OwnedItems;
            for (int i = 0; i < ownedItems.Count; i++)
            {
                OwnedItemStack stack = ownedItems[i];
                if (stack == null || stack.itemData == null || stack.count <= 0) continue;

                GameObject slot = Instantiate(itemSlotPrefab, itemListContainer);
                slot.name = $"PauseOwnedItem_{i}_{stack.itemData.itemName}";
                spawnedItemSlots.Add(slot);

                PlayerInventoryItemSlotUI slotUI = slot.GetComponent<PlayerInventoryItemSlotUI>();
                if (slotUI == null)
                {
                    slotUI = slot.AddComponent<PlayerInventoryItemSlotUI>();
                }

                slotUI.Bind(stack.itemData, stack.count);
            }
        }

        private void SetPanelVisible(bool visible)
        {
            if (panelCanvasGroup == null) return;

            panelCanvasGroup.alpha = visible ? 1f : 0f;
            panelCanvasGroup.interactable = visible;
            panelCanvasGroup.blocksRaycasts = visible;
        }

        private void ApplyUnimplementedButtonState()
        {
            if (!disableUnimplementedButtons) return;

            if (returnTitleButton != null) returnTitleButton.interactable = true;
            if (abandonButton != null) abandonButton.interactable = true;
            if (settingsButton != null) settingsButton.interactable = true;
        }

        private void LoadDefaultPrefabsIfNeeded()
        {
            if (cardItemPrefab == null && !string.IsNullOrWhiteSpace(cardPrefabResourcesPath))
            {
                cardItemPrefab = Resources.Load<GameObject>(cardPrefabResourcesPath);
            }

            if (itemSlotPrefab == null && !string.IsNullOrWhiteSpace(itemPrefabResourcesPath))
            {
                itemSlotPrefab = Resources.Load<GameObject>(itemPrefabResourcesPath);
            }
        }

        private void CacheDesignChildren()
        {
            if (!hideExistingContainerChildren) return;

            CacheChildren(cardListContainer, cardDesignChildren);
            CacheChildren(itemListContainer, itemDesignChildren);
            SetChildrenActive(cardDesignChildren, false);
            SetChildrenActive(itemDesignChildren, false);
        }

        private static void CacheChildren(Transform parent, List<GameObject> cache)
        {
            if (parent == null || cache == null) return;

            cache.Clear();
            for (int i = 0; i < parent.childCount; i++)
            {
                cache.Add(parent.GetChild(i).gameObject);
            }
        }

        private static void SetChildrenActive(List<GameObject> children, bool active)
        {
            if (children == null) return;

            for (int i = 0; i < children.Count; i++)
            {
                if (children[i] != null) children[i].SetActive(active);
            }
        }

        private static void ClearSpawnedItems(List<GameObject> spawnedItems)
        {
            if (spawnedItems == null) return;

            for (int i = 0; i < spawnedItems.Count; i++)
            {
                if (spawnedItems[i] != null)
                {
                    Destroy(spawnedItems[i]);
                }
            }

            spawnedItems.Clear();
        }
    }
}
