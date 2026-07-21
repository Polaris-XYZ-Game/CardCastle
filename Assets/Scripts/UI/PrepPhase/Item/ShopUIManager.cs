using System.Collections.Generic;
using CardCastle.Entity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardCastle.UI.PrepPhase
{
    public class ShopUIManager : MonoBehaviour
    {
        [Header("Currency")]
        public TextMeshProUGUI coinDisplay;

        [Header("Shop Offers")]
        public Transform shopItemGrid;
        public GameObject shopItemSlotPrefab;
        public int offerCount = 4;
        [Tooltip("Layer 1 paid refresh base cost. The actual cost is rolled again each time the shop is entered.")]
        public int refreshCost = 10;
        [Min(0)] public int refreshCostPerLayer = 2;
        [Min(0)] public int refreshBaseRandomRange = 2;
        [Min(0)] public int refreshCostIncreasePerPaidRefresh = 3;
        public Button refreshButton;
        public TextMeshProUGUI refreshCostText;
        public string paidRefreshLabelFormat = "刷新 {0}";
        public string freeRefreshLabelFormat = "免费刷新 ({0})";

        [Header("Inventory")]
        public Transform inventoryItemGrid;
        public GameObject inventoryItemSlotPrefab;

        [Header("Item Pool")]
        public List<ItemDataSO> shopItemPool = new List<ItemDataSO>();
        public bool autoLoadItemsFromResources = true;
        public string resourcesItemPath = "Items";
        public bool includeBuiltInGeneralItems = true;
        public bool hideTestItemsWhenBuiltInItemsLoaded = true;

        [Header("Item Pricing")]
        [Min(0)] public int itemCostPerLayer = 2;
        [Min(0)] public int itemCostRandomRange = 2;

        private sealed class ShopOffer
        {
            public ItemDataSO itemData;
            public int cost;
            public bool isLocked;
        }

        private readonly List<ShopOffer> currentShopOffers = new List<ShopOffer>();
        private readonly HashSet<int> soldOutOfferIndices = new HashSet<int>();
        private readonly List<GameObject> spawnedShopSlots = new List<GameObject>();
        private readonly List<GameObject> spawnedInventorySlots = new List<GameObject>();
        private readonly Dictionary<ItemDataSO, int> reservedOfferCounts = new Dictionary<ItemDataSO, int>();
        private readonly List<ShopOfferPriceContext> offerPriceContexts = new List<ShopOfferPriceContext>();
        private int currentRefreshBaseCost = -1;
        private int currentShopLayer = -1;
        private int paidRefreshCount;
        private bool applyShopEntryEffectsOnNextGenerate;
        private bool itemPoolLoaded;

        public int CurrentPaidRefreshCost => CalculateCurrentPaidRefreshCost();
        public int NextRefreshCost => HasFreeRefresh()
            ? 0
            : ApplyPriceDiscount(CurrentPaidRefreshCost, GetPlayerRefreshPriceDiscount());

        private void OnEnable()
        {
            EventBus.Subscribe<CoinChangedEvent>(OnCoinChanged);
            EventBus.Subscribe<ItemInventoryChangedEvent>(OnItemInventoryChanged);

            if (refreshButton != null)
            {
                refreshButton.onClick.AddListener(RefreshShop);
            }

            LoadResourceItemsIfNeeded();
            bool enteredNewShop = EnterShop();

            if (LevelManager.Instance != null)
            {
                UpdateCoinDisplay(LevelManager.Instance.currentCoins);
            }

            if (enteredNewShop || currentShopOffers.Count == 0)
            {
                GenerateShopItems();
            }
            else
            {
                RefreshShopItemSlots();
            }

            RefreshInventorySlots();
            RefreshRefreshButtonState();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CoinChangedEvent>(OnCoinChanged);
            EventBus.Unsubscribe<ItemInventoryChangedEvent>(OnItemInventoryChanged);

            if (refreshButton != null)
            {
                refreshButton.onClick.RemoveListener(RefreshShop);
            }

            ClearSpawnedItems(spawnedShopSlots);
            ClearSpawnedItems(spawnedInventorySlots);
        }

        public int GetCurrentRefreshCost()
        {
            return NextRefreshCost;
        }

        public string GetRefreshPriceLabel()
        {
            int freeCharges = ItemManager.Instance != null ? ItemManager.Instance.FreeShopRefreshCharges : 0;
            if (freeCharges > 0)
            {
                return string.Format(freeRefreshLabelFormat, freeCharges);
            }

            return string.Format(paidRefreshLabelFormat, NextRefreshCost);
        }

        public ShopSaveData CaptureSaveData()
        {
            ShopSaveData data = new ShopSaveData
            {
                currentShopLayer = currentShopLayer,
                currentRefreshBaseCost = currentRefreshBaseCost,
                paidRefreshCount = paidRefreshCount
            };

            for (int i = 0; i < currentShopOffers.Count; i++)
            {
                ShopOffer offer = currentShopOffers[i];
                data.offers.Add(new ShopOfferSaveData
                {
                    itemID = offer != null && offer.itemData != null ? offer.itemData.itemID : string.Empty,
                    cost = offer != null ? offer.cost : 0,
                    isLocked = offer != null && offer.isLocked,
                    isSoldOut = soldOutOfferIndices.Contains(i)
                });
            }

            return data;
        }

        public void RestoreSaveData(ShopSaveData data)
        {
            if (data == null) return;

            LoadResourceItemsIfNeeded();
            currentShopLayer = data.currentShopLayer;
            currentRefreshBaseCost = data.currentRefreshBaseCost;
            paidRefreshCount = Mathf.Max(0, data.paidRefreshCount);
            applyShopEntryEffectsOnNextGenerate = false;

            currentShopOffers.Clear();
            soldOutOfferIndices.Clear();
            reservedOfferCounts.Clear();

            for (int i = 0; i < data.offers.Count; i++)
            {
                ShopOfferSaveData savedOffer = data.offers[i];
                ItemDataSO itemData = SaveAssetResolver.ResolveItem(savedOffer != null ? savedOffer.itemID : null);
                ShopOffer offer = new ShopOffer
                {
                    itemData = itemData,
                    cost = savedOffer != null ? Mathf.Max(0, savedOffer.cost) : 0,
                    isLocked = savedOffer != null && savedOffer.isLocked
                };

                currentShopOffers.Add(offer);
                ReserveOffer(itemData, reservedOfferCounts);

                if (savedOffer != null && savedOffer.isSoldOut)
                {
                    soldOutOfferIndices.Add(i);
                }
            }

            RefreshShopItemSlots();
            RefreshInventorySlots();
            RefreshRefreshButtonState();
        }

        private bool EnterShop()
        {
            int layer = GetCurrentLayer();
            if (currentShopLayer == layer && currentRefreshBaseCost >= 0)
            {
                return false;
            }

            currentShopLayer = layer;
            currentRefreshBaseCost = RollLayeredCost(refreshCost, refreshCostPerLayer, refreshBaseRandomRange, 0);
            paidRefreshCount = 0;
            applyShopEntryEffectsOnNextGenerate = true;
            return true;
        }

        private void OnCoinChanged(CoinChangedEvent evt)
        {
            UpdateCoinDisplay(evt.currentCoins);
            RefreshShopItemSlots();
            RefreshRefreshButtonState();
        }

        private void OnItemInventoryChanged(ItemInventoryChangedEvent evt)
        {
            RefreshShopItemSlots();
            RefreshInventorySlots();
            RefreshRefreshButtonState();
        }

        private void UpdateCoinDisplay(int coins)
        {
            if (coinDisplay != null)
            {
                coinDisplay.text = coins.ToString();
            }
        }

        public void RefreshShop()
        {
            if (LevelManager.Instance == null)
            {
                return;
            }

            if (ItemManager.Instance != null && ItemManager.Instance.TryConsumeFreeShopRefresh())
            {
                GenerateShopItems();
                ItemManager.Instance.NotifyManualShopRefresh();
                RefreshRefreshButtonState();
                return;
            }

            int paidCost = ApplyPriceDiscount(CurrentPaidRefreshCost, GetPlayerRefreshPriceDiscount());
            if (LevelManager.Instance.TryConsumeCoin(paidCost))
            {
                GenerateShopItems();
                paidRefreshCount++;
                if (ItemManager.Instance != null)
                {
                    ItemManager.Instance.NotifyPaidShopRefresh();
                    ItemManager.Instance.NotifyManualShopRefresh();
                }
                RefreshRefreshButtonState();
            }
            else
            {
                Debug.LogWarning("[ShopUIManager] Not enough coins to refresh the shop.");
                RefreshRefreshButtonState();
            }
        }

        private void GenerateShopItems()
        {
            List<ShopOffer> previousOffers = new List<ShopOffer>(currentShopOffers);
            currentShopOffers.Clear();
            soldOutOfferIndices.Clear();
            reservedOfferCounts.Clear();
            LoadResourceItemsIfNeeded();

            for (int i = 0; i < offerCount; i++)
            {
                ShopOffer previousOffer = i < previousOffers.Count ? previousOffers[i] : null;
                if (previousOffer != null && previousOffer.isLocked && previousOffer.itemData != null)
                {
                    currentShopOffers.Add(previousOffer);
                    ReserveOffer(previousOffer.itemData, reservedOfferCounts);
                    continue;
                }

                ItemDataSO itemData = PickRandomItemForSale(reservedOfferCounts);
                ShopOffer newOffer = new ShopOffer
                {
                    itemData = itemData,
                    cost = RollItemCost(itemData)
                };
                currentShopOffers.Add(newOffer);

                ReserveOffer(itemData, reservedOfferCounts);
            }

            ApplyShopRefreshEffects();
            ApplyShopEntryEffectsIfNeeded();
            RefreshShopItemSlots();
        }

        public void RequestBuyItem(ItemDataSO itemData)
        {
            if (itemData == null) return;

            for (int i = 0; i < currentShopOffers.Count; i++)
            {
                if (currentShopOffers[i].itemData == itemData && !soldOutOfferIndices.Contains(i))
                {
                    RequestBuyOffer(i);
                    return;
                }
            }
        }

        private void RequestBuyOffer(int offerIndex)
        {
            if (offerIndex < 0 || offerIndex >= currentShopOffers.Count) return;
            if (soldOutOfferIndices.Contains(offerIndex)) return;

            ShopOffer offer = currentShopOffers[offerIndex];
            ItemDataSO itemData = offer.itemData;
            if (itemData == null || LevelManager.Instance == null || ItemManager.Instance == null)
            {
                return;
            }

            if (!ItemManager.Instance.CanAddItem(itemData))
            {
                Debug.LogWarning($"[ShopUIManager] Cannot buy item: {itemData.itemName}.");
                RefreshShopItemSlots();
                return;
            }

            int actualCost = GetActualItemCost(offer.cost);
            if (!LevelManager.Instance.TryConsumeCoin(actualCost))
            {
                Debug.LogWarning($"[ShopUIManager] Not enough coins to buy {itemData.itemName}.");
                RefreshShopItemSlots();
                return;
            }

            int activeEffectCountBeforePurchase = ItemManager.Instance.ActiveEffectCount;
            if (!ItemManager.Instance.TryAddItem(itemData))
            {
                LevelManager.Instance.AddCoin(actualCost);
                Debug.LogWarning($"[ShopUIManager] Buying failed, refunded {actualCost} coins.");
                RefreshShopItemSlots();
                return;
            }

            ItemManager.Instance.NotifyShopItemPurchased(itemData, actualCost, activeEffectCountBeforePurchase);
            soldOutOfferIndices.Add(offerIndex);
            offer.isLocked = false;
            RefreshShopItemSlots();
            RefreshInventorySlots();
        }

        private void RefreshShopItemSlots()
        {
            if (shopItemGrid == null)
            {
                return;
            }

            if (shopItemSlotPrefab != null)
            {
                ClearSpawnedItems(spawnedShopSlots);
                for (int i = 0; i < currentShopOffers.Count; i++)
                {
                    GameObject slotObject = Instantiate(shopItemSlotPrefab, shopItemGrid);
                    slotObject.name = $"ShopItem_{i}";
                    spawnedShopSlots.Add(slotObject);

                    bool soldOut = soldOutOfferIndices.Contains(i);
                    slotObject.SetActive(!soldOut);
                    if (!soldOut)
                    {
                        BindShopSlot(slotObject, i);
                    }
                }
            }
            else
            {
                int childCount = shopItemGrid.childCount;
                for (int i = 0; i < childCount; i++)
                {
                    GameObject slotObject = shopItemGrid.GetChild(i).gameObject;
                    if (i < currentShopOffers.Count)
                    {
                        bool soldOut = soldOutOfferIndices.Contains(i);
                        slotObject.SetActive(!soldOut);
                        if (!soldOut)
                        {
                            BindShopSlot(slotObject, i);
                        }
                    }
                    else
                    {
                        ShopItemSlotUI slotUI = EnsureShopItemSlot(slotObject);
                        if (slotUI != null) slotUI.Clear();
                    }
                }
            }
        }

        private void BindShopSlot(GameObject slotObject, int offerIndex)
        {
            ShopItemSlotUI slotUI = EnsureShopItemSlot(slotObject);
            if (slotUI == null) return;

            ShopOffer offer = currentShopOffers[offerIndex];
            ItemDataSO itemData = offer.itemData;
            int ownedCount = ItemManager.Instance != null ? ItemManager.Instance.GetOwnedCount(itemData) : 0;
            bool canBuy = LevelManager.Instance != null
                && itemData != null
                && LevelManager.Instance.currentCoins >= GetActualItemCost(offer.cost)
                && ItemManager.Instance != null
                && ItemManager.Instance.CanAddItem(itemData);
            int capturedIndex = offerIndex;

            slotUI.BindForSale(
                itemData,
                ownedCount,
                GetActualItemCost(offer.cost),
                canBuy,
                offer.isLocked,
                _ => RequestBuyOffer(capturedIndex),
                _ => ToggleOfferLock(capturedIndex));
        }

        private void ToggleOfferLock(int offerIndex)
        {
            if (offerIndex < 0 || offerIndex >= currentShopOffers.Count) return;
            if (soldOutOfferIndices.Contains(offerIndex)) return;

            ShopOffer offer = currentShopOffers[offerIndex];
            if (offer == null || offer.itemData == null) return;

            offer.isLocked = !offer.isLocked;
            RefreshShopItemSlots();
        }

        private void RefreshInventorySlots()
        {
            if (inventoryItemGrid == null || ItemManager.Instance == null)
            {
                return;
            }

            IReadOnlyList<OwnedItemStack> ownedItems = ItemManager.Instance.OwnedItems;

            if (inventoryItemSlotPrefab != null)
            {
                ClearSpawnedItems(spawnedInventorySlots);
                for (int i = 0; i < ownedItems.Count; i++)
                {
                    OwnedItemStack stack = ownedItems[i];
                    if (stack == null || stack.itemData == null || stack.count <= 0) continue;

                    GameObject slotObject = Instantiate(inventoryItemSlotPrefab, inventoryItemGrid);
                    slotObject.name = $"OwnedItem_{i}_{stack.itemData.itemName}";
                    spawnedInventorySlots.Add(slotObject);
                    BindInventorySlot(slotObject, stack);
                }
            }
            else
            {
                int childIndex = 0;
                for (int i = 0; i < ownedItems.Count && childIndex < inventoryItemGrid.childCount; i++)
                {
                    OwnedItemStack stack = ownedItems[i];
                    if (stack == null || stack.itemData == null || stack.count <= 0) continue;

                    GameObject slotObject = inventoryItemGrid.GetChild(childIndex).gameObject;
                    slotObject.SetActive(true);
                    BindInventorySlot(slotObject, stack);
                    childIndex++;
                }

                for (int i = childIndex; i < inventoryItemGrid.childCount; i++)
                {
                    PlayerInventoryItemSlotUI slotUI = EnsureInventoryItemSlot(inventoryItemGrid.GetChild(i).gameObject);
                    if (slotUI != null) slotUI.Clear();
                }
            }
        }

        private void BindInventorySlot(GameObject slotObject, OwnedItemStack stack)
        {
            PlayerInventoryItemSlotUI slotUI = EnsureInventoryItemSlot(slotObject);
            if (slotUI == null || stack == null) return;

            slotUI.Bind(stack.itemData, stack.count);
        }

        private PlayerInventoryItemSlotUI EnsureInventoryItemSlot(GameObject slotObject)
        {
            if (slotObject == null) return null;

            PlayerInventoryItemSlotUI slotUI = slotObject.GetComponent<PlayerInventoryItemSlotUI>();
            if (slotUI == null)
            {
                slotUI = slotObject.AddComponent<PlayerInventoryItemSlotUI>();
            }

            return slotUI;
        }

        private ShopItemSlotUI EnsureShopItemSlot(GameObject slotObject)
        {
            if (slotObject == null) return null;

            ShopItemSlotUI slotUI = slotObject.GetComponent<ShopItemSlotUI>();
            if (slotUI == null)
            {
                slotUI = slotObject.AddComponent<ShopItemSlotUI>();
            }

            return slotUI;
        }

        private ItemDataSO PickRandomItemForSale(Dictionary<ItemDataSO, int> currentOfferCounts)
        {
            List<ItemDataSO> candidates = new List<ItemDataSO>();
            List<float> candidateWeights = new List<float>();
            float totalWeight = 0f;
            float playerLuck = GetPlayerLuck();

            for (int i = 0; i < shopItemPool.Count; i++)
            {
                ItemDataSO itemData = shopItemPool[i];
                if (itemData == null) continue;
                if (itemData.sourceType != ItemSourceType.Shop) continue;
                if (!MatchesCurrentCharacter(itemData)) continue;
                if (ItemManager.Instance != null && !ItemManager.Instance.CanOfferShopItem(itemData)) continue;
                int reservedCount = GetReservedOfferCount(itemData, currentOfferCounts);
                if (ItemManager.Instance != null && !ItemManager.Instance.CanAddItem(itemData, reservedCount)) continue;

                float weight = LuckFormula.ApplyLuckToItemRarityWeight(itemData.shopWeight, itemData.rarity, playerLuck);
                if (weight <= 0f) continue;

                candidates.Add(itemData);
                candidateWeights.Add(weight);
                totalWeight += weight;
            }

            if (candidates.Count == 0)
            {
                return null;
            }

            float roll = Random.Range(0f, totalWeight);
            float current = 0f;

            for (int i = 0; i < candidates.Count; i++)
            {
                current += candidateWeights[i];
                if (roll <= current)
                {
                    return candidates[i];
                }
            }

            return candidates[candidates.Count - 1];
        }

        private bool MatchesCurrentCharacter(ItemDataSO itemData)
        {
            if (itemData == null || itemData.requiredCharacterMechanic == CharacterMechanicType.None)
            {
                return true;
            }

            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            return player != null && player.CharacterMechanic == itemData.requiredCharacterMechanic;
        }

        private int GetReservedOfferCount(ItemDataSO itemData, Dictionary<ItemDataSO, int> currentOfferCounts)
        {
            if (itemData == null || currentOfferCounts == null)
            {
                return 0;
            }

            return currentOfferCounts.TryGetValue(itemData, out int count) ? count : 0;
        }

        private void ReserveOffer(ItemDataSO itemData, Dictionary<ItemDataSO, int> currentOfferCounts)
        {
            if (itemData == null || currentOfferCounts == null || !itemData.HasOwnedCountLimit)
            {
                return;
            }

            currentOfferCounts[itemData] = GetReservedOfferCount(itemData, currentOfferCounts) + 1;
        }

        private void LoadResourceItemsIfNeeded()
        {
            if (itemPoolLoaded)
            {
                return;
            }

            itemPoolLoaded = true;

            if (autoLoadItemsFromResources)
            {
                ItemDataSO[] loadedItems = Resources.LoadAll<ItemDataSO>(resourcesItemPath);
                if (loadedItems != null && loadedItems.Length > 0)
                {
                    for (int i = 0; i < loadedItems.Length; i++)
                    {
                        if (hideTestItemsWhenBuiltInItemsLoaded && includeBuiltInGeneralItems && IsTestItem(loadedItems[i]))
                        {
                            continue;
                        }

                        AddItemIfMissing(loadedItems[i]);
                    }
                }
            }

            if (includeBuiltInGeneralItems)
            {
                List<ItemDataSO> builtInItems = GeneralItemCatalog.CreateShopAndEventItems();
                for (int i = 0; i < builtInItems.Count; i++)
                {
                    AddItemIfMissing(builtInItems[i]);
                }
            }
        }

        private void ApplyShopRefreshEffects()
        {
            offerPriceContexts.Clear();
            for (int i = 0; i < currentShopOffers.Count; i++)
            {
                ShopOffer offer = currentShopOffers[i];
                offerPriceContexts.Add(new ShopOfferPriceContext
                {
                    itemData = offer != null ? offer.itemData : null,
                    cost = offer != null ? offer.cost : 0,
                    isLocked = offer != null && offer.isLocked
                });
            }

            if (ItemManager.Instance != null)
            {
                ItemManager.Instance.NotifyShopRefreshCompleted(offerPriceContexts);
            }

            for (int i = 0; i < currentShopOffers.Count && i < offerPriceContexts.Count; i++)
            {
                if (currentShopOffers[i] != null)
                {
                    currentShopOffers[i].cost = Mathf.Max(0, offerPriceContexts[i].cost);
                }
            }
        }

        private void ApplyShopEntryEffectsIfNeeded()
        {
            if (!applyShopEntryEffectsOnNextGenerate)
            {
                return;
            }

            applyShopEntryEffectsOnNextGenerate = false;

            offerPriceContexts.Clear();
            for (int i = 0; i < currentShopOffers.Count; i++)
            {
                ShopOffer offer = currentShopOffers[i];
                offerPriceContexts.Add(new ShopOfferPriceContext
                {
                    itemData = offer != null ? offer.itemData : null,
                    cost = offer != null ? offer.cost : 0,
                    isLocked = offer != null && offer.isLocked
                });
            }

            if (ItemManager.Instance != null)
            {
                ItemManager.Instance.NotifyPrepPhaseShopEntered(offerPriceContexts);
            }

            for (int i = 0; i < currentShopOffers.Count && i < offerPriceContexts.Count; i++)
            {
                if (currentShopOffers[i] != null)
                {
                    currentShopOffers[i].cost = Mathf.Max(0, offerPriceContexts[i].cost);
                }
            }
        }

        private void AddItemIfMissing(ItemDataSO itemData)
        {
            if (itemData == null) return;

            for (int i = 0; i < shopItemPool.Count; i++)
            {
                ItemDataSO existing = shopItemPool[i];
                if (existing == itemData) return;
                if (existing != null && !string.IsNullOrEmpty(existing.itemID) && existing.itemID == itemData.itemID) return;
            }

            shopItemPool.Add(itemData);
        }

        private static bool IsTestItem(ItemDataSO itemData)
        {
            return itemData != null && !string.IsNullOrEmpty(itemData.itemID) && itemData.itemID.StartsWith("test_");
        }

        private void RefreshRefreshButtonState()
        {
            UpdateRefreshCostText();

            if (refreshButton == null || LevelManager.Instance == null)
            {
                return;
            }

            refreshButton.interactable = HasFreeRefresh() || LevelManager.Instance.currentCoins >= NextRefreshCost;
        }

        private void UpdateRefreshCostText()
        {
            TextMeshProUGUI targetText = refreshCostText;
            if (targetText == null && refreshButton != null)
            {
                targetText = refreshButton.GetComponentInChildren<TextMeshProUGUI>();
            }

            if (targetText != null)
            {
                targetText.text = GetRefreshPriceLabel();
            }
        }

        private bool HasFreeRefresh()
        {
            return ItemManager.Instance != null && ItemManager.Instance.FreeShopRefreshCharges > 0;
        }

        private int CalculateCurrentPaidRefreshCost()
        {
            int baseCost = currentRefreshBaseCost >= 0
                ? currentRefreshBaseCost
                : RollLayeredCost(refreshCost, refreshCostPerLayer, refreshBaseRandomRange, 0);

            return Mathf.Max(0, baseCost + Mathf.Max(0, paidRefreshCount) * Mathf.Max(0, refreshCostIncreasePerPaidRefresh));
        }

        private int RollItemCost(ItemDataSO itemData)
        {
            if (itemData == null)
            {
                return 0;
            }

            return RollLayeredCost(itemData.cost, itemCostPerLayer, itemCostRandomRange, 0);
        }

        private int GetActualItemCost(int rolledCost)
        {
            return ApplyPriceDiscount(rolledCost, GetPlayerItemPriceDiscount());
        }

        private static int ApplyPriceDiscount(int baseCost, float discount)
        {
            if (baseCost <= 0)
            {
                return 0;
            }

            return PlayerStatFormulas.CalculatePrice(baseCost, discount);
        }

        private float GetPlayerItemPriceDiscount()
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            return player != null && player.ItemPrice != null ? player.ItemPrice.Value : 0f;
        }

        private float GetPlayerRefreshPriceDiscount()
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            return player != null && player.RefreshPrice != null ? player.RefreshPrice.Value : 0f;
        }

        private float GetPlayerLuck()
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            return PlayerStatFormulas.GetStatValue(player != null ? player.Luck : null);
        }

        private int RollLayeredCost(int baseCost, int costPerLayer, int randomRange, int minCost)
        {
            int layer = GetCurrentLayer();
            int layerBonus = Mathf.Max(0, layer - 1) * Mathf.Max(0, costPerLayer);
            int randomOffset = randomRange > 0 ? Random.Range(-randomRange, randomRange + 1) : 0;

            return Mathf.Max(minCost, baseCost + layerBonus + randomOffset);
        }

        private int GetCurrentLayer()
        {
            return WaveManager.Instance != null ? WaveManager.Instance.currentWaveIndex + 1 : 1;
        }

        private void ClearSpawnedItems(List<GameObject> spawnedItems)
        {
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
