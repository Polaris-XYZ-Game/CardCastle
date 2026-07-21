using System.Collections.Generic;
using UnityEngine;

namespace CardCastle.Entity
{
    [System.Serializable]
    public class OwnedItemStack
    {
        public ItemDataSO itemData;
        public int count;
    }

    public class ItemManager : EagerSingleton<ItemManager>
    {
        [Header("Owned Items")]
        public List<OwnedItemStack> ownedItems = new List<OwnedItemStack>();

        private readonly List<ItemEffectRuntime> activeEffects = new List<ItemEffectRuntime>();
        private readonly List<ItemStatModifier> permanentOwnedModifiers = new List<ItemStatModifier>();
        private readonly List<ItemStatModifier> effectPermanentModifiers = new List<ItemStatModifier>();

        public IReadOnlyList<OwnedItemStack> OwnedItems => ownedItems;
        public int ActiveEffectCount => activeEffects.Count;

        public int FreeShopRefreshCharges
        {
            get
            {
                int charges = 0;
                for (int i = 0; i < activeEffects.Count; i++)
                {
                    if (activeEffects[i] is IFreeShopRefreshEffect refreshEffect)
                    {
                        charges += refreshEffect.FreeShopRefreshCharges;
                    }
                }

                return charges;
            }
        }

        public float EvasionCapBonusPercentPoints
        {
            get
            {
                float bonus = 0f;
                for (int i = 0; i < activeEffects.Count; i++)
                {
                    if (activeEffects[i] is IEvasionCapBonusEffect capBonusEffect)
                    {
                        bonus += capBonusEffect.EvasionCapBonusPercentPoints;
                    }
                }

                return bonus;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerDamageEvent>(OnPlayerDamaged);
            EventBus.Subscribe<ItemInventoryChangedEvent>(OnItemInventoryChanged);
            EventBus.Subscribe<WaveStartedEvent>(OnWaveStarted);
            EventBus.Subscribe<WaveEndedEvent>(OnWaveEnded);
            EventBus.Subscribe<LevelUpEvent>(OnLevelUp);
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Subscribe<CardSlotFiredEvent>(OnCardSlotFired);
            EventBus.Subscribe<CardAddedToMasterDeckEvent>(OnCardAddedToMasterDeck);
            EventBus.Subscribe<DeckShuffledEvent>(OnDeckShuffled);
            EventBus.Subscribe<PlayerBattleResourcesInitializedEvent>(OnBattleResourcesInitialized);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerDamageEvent>(OnPlayerDamaged);
            EventBus.Unsubscribe<ItemInventoryChangedEvent>(OnItemInventoryChanged);
            EventBus.Unsubscribe<WaveStartedEvent>(OnWaveStarted);
            EventBus.Unsubscribe<WaveEndedEvent>(OnWaveEnded);
            EventBus.Unsubscribe<LevelUpEvent>(OnLevelUp);
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Unsubscribe<CardSlotFiredEvent>(OnCardSlotFired);
            EventBus.Unsubscribe<CardAddedToMasterDeckEvent>(OnCardAddedToMasterDeck);
            EventBus.Unsubscribe<DeckShuffledEvent>(OnDeckShuffled);
            EventBus.Unsubscribe<PlayerBattleResourcesInitializedEvent>(OnBattleResourcesInitialized);
        }

        private void Update()
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            if (player == null)
            {
                return;
            }

            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.Tick(this, player, Time.deltaTime);
            }

            RemoveExpiredEffects();
        }

        public bool CanAddItem(ItemDataSO itemData)
        {
            return CanAddItem(itemData, 0);
        }

        public bool CanAddItem(ItemDataSO itemData, int reservedCount)
        {
            if (itemData == null) return false;

            int ownedCount = GetOwnedCount(itemData);
            int maxOwnedCount = itemData.MaxOwnedCount;
            if (maxOwnedCount <= 0)
            {
                return true;
            }

            return ownedCount + Mathf.Max(0, reservedCount) < maxOwnedCount;
        }

        public int GetOwnedCount(ItemDataSO itemData)
        {
            if (itemData == null) return 0;

            OwnedItemStack stack = FindStack(itemData);
            return stack != null ? stack.count : 0;
        }

        public int GetOwnedCountByID(string itemID)
        {
            OwnedItemStack stack = FindStackByID(itemID);
            return stack != null ? stack.count : 0;
        }

        public bool TryAddItem(ItemDataSO itemData)
        {
            if (!CanAddItem(itemData))
            {
                return false;
            }

            OwnedItemStack stack = FindStack(itemData);
            if (stack == null)
            {
                stack = new OwnedItemStack { itemData = itemData, count = 0 };
                ownedItems.Add(stack);
            }

            stack.count++;
            ApplyItemStatModifiers(itemData);
            ActivateItemEffects(itemData);

            EventBus.Publish(new ItemInventoryChangedEvent
            {
                changedItem = itemData,
                ownedCount = stack.count
            });

            EventBus.Publish(new PlayerStatsChangedEvent());
            return true;
        }

        public bool TryRemoveItemsByID(string itemID, int count)
        {
            int safeCount = Mathf.Max(1, count);
            if (GetOwnedCountByID(itemID) < safeCount)
            {
                return false;
            }

            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            int remaining = safeCount;
            for (int i = ownedItems.Count - 1; i >= 0 && remaining > 0; i--)
            {
                OwnedItemStack stack = ownedItems[i];
                if (stack == null || stack.itemData == null || stack.itemData.itemID != itemID) continue;

                int removedCount = Mathf.Min(stack.count, remaining);
                for (int removeIndex = 0; removeIndex < removedCount; removeIndex++)
                {
                    RemoveItemStatModifiers(stack.itemData, player);
                }

                RemoveItemEffects(stack.itemData, removedCount, player);

                stack.count -= removedCount;
                remaining -= removedCount;

                EventBus.Publish(new ItemInventoryChangedEvent
                {
                    changedItem = stack.itemData,
                    ownedCount = Mathf.Max(0, stack.count)
                });

                if (stack.count <= 0)
                {
                    ownedItems.RemoveAt(i);
                }
            }

            EventBus.Publish(new PlayerStatsChangedEvent());
            return true;
        }

        public bool TryTransformItems(string sourceItemID, int sourceCount, ItemDataSO targetItem)
        {
            if (targetItem == null) return false;
            if (GetOwnedCountByID(sourceItemID) < Mathf.Max(1, sourceCount)) return false;
            if (!CanAddItem(targetItem)) return false;

            return TryRemoveItemsByID(sourceItemID, sourceCount) && TryAddItem(targetItem);
        }

        public void ApplyPermanentStatModifier(PlayerController player, ItemStatModifier modifier)
        {
            ApplyStatModifier(player, modifier);
            permanentOwnedModifiers.Add(modifier);
            effectPermanentModifiers.Add(modifier);
        }

        public ItemInventorySaveData CaptureSaveData()
        {
            ItemInventorySaveData data = new ItemInventorySaveData();

            for (int i = 0; i < ownedItems.Count; i++)
            {
                OwnedItemStack stack = ownedItems[i];
                if (stack == null || stack.itemData == null || string.IsNullOrEmpty(stack.itemData.itemID) || stack.count <= 0)
                {
                    continue;
                }

                data.ownedItems.Add(new ItemStackSaveData
                {
                    itemID = stack.itemData.itemID,
                    count = stack.count
                });
            }

            for (int i = 0; i < effectPermanentModifiers.Count; i++)
            {
                ItemStatModifier modifier = effectPermanentModifiers[i];
                data.effectPermanentModifiers.Add(new ItemStatModifierSaveData
                {
                    statType = (int)modifier.statType,
                    modifierType = (int)modifier.modifierType,
                    value = modifier.value
                });
            }

            return data;
        }

        public void RestoreSaveData(ItemInventorySaveData data)
        {
            ClearInventoryRuntimeState();
            if (data == null) return;

            for (int i = 0; i < data.ownedItems.Count; i++)
            {
                ItemStackSaveData stack = data.ownedItems[i];
                if (stack == null || string.IsNullOrEmpty(stack.itemID) || stack.count <= 0) continue;

                ItemDataSO itemData = SaveAssetResolver.ResolveItem(stack.itemID);
                if (itemData == null)
                {
                    Debug.LogWarning($"[ItemManager] Could not resolve saved item ID: {stack.itemID}");
                    continue;
                }

                for (int count = 0; count < stack.count; count++)
                {
                    TryAddItem(itemData);
                }
            }

            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            for (int i = 0; i < data.effectPermanentModifiers.Count; i++)
            {
                ItemStatModifierSaveData savedModifier = data.effectPermanentModifiers[i];
                ApplyPermanentStatModifier(player, new ItemStatModifier
                {
                    statType = (PlayerStatType)savedModifier.statType,
                    modifierType = (StatModifierType)savedModifier.modifierType,
                    value = savedModifier.value
                });
            }

            EventBus.Publish(new ItemInventoryChangedEvent());
            EventBus.Publish(new PlayerStatsChangedEvent());
        }

        public bool TryConsumeFreeShopRefresh()
        {
            for (int i = 0; i < activeEffects.Count; i++)
            {
                if (activeEffects[i] is IFreeShopRefreshEffect refreshEffect &&
                    refreshEffect.TryConsumeFreeShopRefresh(this))
                {
                    return true;
                }
            }

            return false;
        }

        public void NotifyPaidShopRefresh()
        {
            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnPaidShopRefresh(this);
            }

            RemoveExpiredEffects();
        }

        public void NotifyManualShopRefresh()
        {
            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnManualShopRefresh(this);
            }

            RemoveExpiredEffects();
        }

        public bool CanOfferShopItem(ItemDataSO itemData)
        {
            if (itemData == null)
            {
                return false;
            }

            for (int i = 0; i < activeEffects.Count; i++)
            {
                if (activeEffects[i] != null && !activeEffects[i].CanOfferShopItem(this, itemData))
                {
                    return false;
                }
            }

            return true;
        }

        public void NotifyShopRefreshCompleted(IList<ShopOfferPriceContext> offers)
        {
            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnShopRefreshCompleted(this, offers);
            }

            RemoveExpiredEffects();
        }

        public void NotifyPrepPhaseShopEntered(IList<ShopOfferPriceContext> offers)
        {
            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnPrepPhaseShopEntered(this, offers);
            }

            RemoveExpiredEffects();
        }

        public void NotifyShopItemPurchased(ItemDataSO purchasedItem, int actualCost, int activeEffectLimit)
        {
            int count = Mathf.Clamp(activeEffectLimit, 0, activeEffects.Count);
            for (int i = 0; i < count; i++)
            {
                activeEffects[i]?.OnShopItemPurchased(this, purchasedItem, actualCost);
            }

            RemoveExpiredEffects();
        }

        public void NotifyFruitPickupSpawned(FruitPickup fruitPickup)
        {
            if (fruitPickup == null) return;

            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnFruitPickupSpawned(this, fruitPickup);
            }

            RemoveExpiredEffects();
        }

        public bool TryPreventPlayerDeath(PlayerController player)
        {
            for (int i = 0; i < activeEffects.Count; i++)
            {
                if (activeEffects[i] != null && activeEffects[i].TryPreventPlayerDeath(this, player))
                {
                    RemoveExpiredEffects();
                    return true;
                }
            }

            return false;
        }

        public float ModifyCardDamage(PlayerController player, CardDataSO cardData, EnemyBase targetEnemy, float damage)
        {
            CardDamageContext context = new CardDamageContext
            {
                cardData = cardData,
                targetEnemy = targetEnemy,
                damage = damage
            };

            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.ModifyCardDamage(this, player, context);
            }

            return Mathf.Max(1f, context.damage);
        }

        public void ModifyCardDamageScaling(
            PlayerController player,
            CardDataSO cardData,
            ref float physicalScaling,
            ref float elementalScaling)
        {
            CardDamageScalingContext context = new CardDamageScalingContext
            {
                cardData = cardData,
                physicalScaling = physicalScaling,
                elementalScaling = elementalScaling
            };

            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.ModifyCardDamageScaling(this, player, context);
            }

            physicalScaling = Mathf.Max(0f, context.physicalScaling);
            elementalScaling = Mathf.Max(0f, context.elementalScaling);
        }

        public float GetPermanentOwnedStatValue(PlayerStatType statType)
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            Stat targetStat = GetPlayerStat(player, statType);
            float value = targetStat != null ? targetStat.BaseValue : 0f;

            for (int i = 0; i < permanentOwnedModifiers.Count; i++)
            {
                ItemStatModifier modifier = permanentOwnedModifiers[i];
                if (modifier.statType != statType) continue;

                value = modifier.modifierType == StatModifierType.Percent
                    ? value * (1f + modifier.value)
                    : value + modifier.value;
            }

            return Mathf.Max(0f, value);
        }

        public void ApplyStatModifier(PlayerController player, ItemStatModifier modifier)
        {
            Stat targetStat = GetPlayerStat(player, modifier.statType);
            if (targetStat == null)
            {
                return;
            }

            float oldMaxHealth = player.MaxHealth != null ? player.MaxHealth.Value : 0f;
            bool isPercent = modifier.modifierType == StatModifierType.Percent;

            targetStat.AddModifier(modifier.value, isPercent);
            ClampResourceAfterMaxStatChange(player, modifier, oldMaxHealth);
        }

        public void RemoveStatModifier(PlayerController player, ItemStatModifier modifier)
        {
            Stat targetStat = GetPlayerStat(player, modifier.statType);
            if (targetStat == null)
            {
                return;
            }

            bool isPercent = modifier.modifierType == StatModifierType.Percent;
            targetStat.RemoveModifier(modifier.value, isPercent);

            if (modifier.statType == PlayerStatType.MaxHealth)
            {
                player.ClampCurrentHealthToMax();
            }
            else if (modifier.statType == PlayerStatType.ExclusiveStat)
            {
                player.PublishCharacterResourceChanged();
            }
        }

        private void ApplyItemStatModifiers(ItemDataSO itemData)
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            if (player == null || itemData == null || itemData.statModifiers == null)
            {
                return;
            }

            for (int i = 0; i < itemData.statModifiers.Count; i++)
            {
                ApplyStatModifier(player, itemData.statModifiers[i]);
                permanentOwnedModifiers.Add(itemData.statModifiers[i]);
            }
        }

        private void RemoveItemStatModifiers(ItemDataSO itemData, PlayerController player)
        {
            if (player == null || itemData == null || itemData.statModifiers == null)
            {
                return;
            }

            for (int i = 0; i < itemData.statModifiers.Count; i++)
            {
                ItemStatModifier modifier = itemData.statModifiers[i];
                RemoveStatModifier(player, modifier);
                permanentOwnedModifiers.Remove(modifier);
            }
        }

        private void RemoveItemEffects(ItemDataSO itemData, int removedCount, PlayerController player)
        {
            if (itemData == null || itemData.effects == null || removedCount <= 0)
            {
                return;
            }

            int effectsToRemove = itemData.effects.Count * removedCount;
            for (int i = activeEffects.Count - 1; i >= 0 && effectsToRemove > 0; i--)
            {
                ItemEffectRuntime effect = activeEffects[i];
                if (effect == null || !effect.HasSourceItem(itemData)) continue;

                effect.OnRemove(this, player);
                activeEffects.RemoveAt(i);
                effectsToRemove--;
            }
        }

        private void ActivateItemEffects(ItemDataSO itemData)
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            if (player == null || itemData == null || itemData.effects == null)
            {
                return;
            }

            for (int i = 0; i < itemData.effects.Count; i++)
            {
                ItemEffectSO effectData = itemData.effects[i];
                if (effectData == null) continue;

                ItemEffectRuntime runtime = effectData.CreateRuntime(itemData);
                if (runtime == null) continue;

                activeEffects.Add(runtime);
                runtime.OnAcquire(this, player);
            }
        }

        private void OnPlayerDamaged(PlayerDamageEvent evt)
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            if (player == null)
            {
                return;
            }

            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnPlayerDamaged(this, player, evt);
            }

            RemoveExpiredEffects();
        }

        private void OnItemInventoryChanged(ItemInventoryChangedEvent evt)
        {
            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnItemInventoryChanged(this, evt);
            }

            RemoveExpiredEffects();
        }

        private void OnWaveStarted(WaveStartedEvent evt)
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            if (player == null) return;

            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnWaveStarted(this, player, evt);
            }

            RemoveExpiredEffects();
        }

        private void OnWaveEnded(WaveEndedEvent evt)
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            if (player == null) return;

            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnWaveEnded(this, player, evt);
            }

            RemoveExpiredEffects();
        }

        private void OnLevelUp(LevelUpEvent evt)
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            if (player == null) return;

            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnLevelUp(this, player, evt);
            }

            RemoveExpiredEffects();
        }

        private void OnEnemyDied(EnemyDiedEvent evt)
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            if (player == null) return;

            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnEnemyDied(this, player, evt);
            }

            RemoveExpiredEffects();
        }

        private void OnCardSlotFired(CardSlotFiredEvent evt)
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            if (player == null) return;

            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnCardSlotFired(this, player, evt);
            }

            RemoveExpiredEffects();
        }

        private void OnCardAddedToMasterDeck(CardAddedToMasterDeckEvent evt)
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            if (player == null) return;

            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnCardAddedToMasterDeck(this, player, evt);
            }

            RemoveExpiredEffects();
        }

        private void OnDeckShuffled(DeckShuffledEvent evt)
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            if (player == null) return;

            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnDeckShuffled(this, player, evt);
            }

            RemoveExpiredEffects();
        }

        private void OnBattleResourcesInitialized(PlayerBattleResourcesInitializedEvent evt)
        {
            PlayerController player = evt.player != null
                ? evt.player
                : PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            if (player == null) return;

            for (int i = 0; i < activeEffects.Count; i++)
            {
                activeEffects[i]?.OnBattleResourcesInitialized(this, player, evt);
            }

            RemoveExpiredEffects();
        }

        private OwnedItemStack FindStack(ItemDataSO itemData)
        {
            if (itemData == null) return null;

            for (int i = 0; i < ownedItems.Count; i++)
            {
                OwnedItemStack stack = ownedItems[i];
                if (stack != null && (stack.itemData == itemData || HasSameItemID(stack.itemData, itemData)))
                {
                    return stack;
                }
            }

            return null;
        }

        private OwnedItemStack FindStackByID(string itemID)
        {
            if (string.IsNullOrEmpty(itemID)) return null;

            for (int i = 0; i < ownedItems.Count; i++)
            {
                OwnedItemStack stack = ownedItems[i];
                if (stack != null && stack.itemData != null && stack.itemData.itemID == itemID)
                {
                    return stack;
                }
            }

            return null;
        }

        private static bool HasSameItemID(ItemDataSO first, ItemDataSO second)
        {
            return first != null
                && second != null
                && !string.IsNullOrEmpty(first.itemID)
                && first.itemID == second.itemID;
        }

        private void ClampResourceAfterMaxStatChange(PlayerController player, ItemStatModifier modifier, float oldMaxHealth)
        {
            if (modifier.statType == PlayerStatType.MaxHealth)
            {
                int oldMaxHealthUnits = Mathf.Max(1, Mathf.FloorToInt(oldMaxHealth));
                int gainedMaxHealth = player.MaxHealthUnits - oldMaxHealthUnits;
                if (gainedMaxHealth > 0f)
                {
                    player.currentHealth = Mathf.Min(Mathf.Floor(player.currentHealth) + gainedMaxHealth, player.MaxHealthUnits);
                }
                else
                {
                    player.ClampCurrentHealthToMax();
                }
            }
            else if (modifier.statType == PlayerStatType.ExclusiveStat)
            {
                player.PublishCharacterResourceChanged();
            }
        }

        private Stat GetPlayerStat(PlayerController player, PlayerStatType statType)
        {
            if (player == null) return null;

            switch (statType)
            {
                case PlayerStatType.MaxHealth:
                    return player.MaxHealth;
                case PlayerStatType.HealthRegen:
                    return player.HealthRegen;
                case PlayerStatType.Defense:
                    return player.Defense;
                case PlayerStatType.Evasion:
                    return player.Evasion;
                case PlayerStatType.MoveSpeed:
                    return player.MoveSpeed;
                case PlayerStatType.PhysicalDamage:
                    return player.PhysicalDamage;
                case PlayerStatType.ElementalDamage:
                    return player.ElementalDamage;
                case PlayerStatType.DamageBonus:
                    return player.DamageBonus;
                case PlayerStatType.FlowRate:
                    return player.FlowRate;
                case PlayerStatType.Luck:
                    return player.Luck;
                case PlayerStatType.ExperienceGain:
                    return player.ExperienceGain;
                case PlayerStatType.ItemPrice:
                    return player.ItemPrice;
                case PlayerStatType.RefreshPrice:
                    return player.RefreshPrice;
                case PlayerStatType.PickupRange:
                    return player.PickupRange;
                case PlayerStatType.EnemyDamage:
                    return player.EnemyDamage;
                case PlayerStatType.EnemyHealth:
                    return player.EnemyHealth;
                case PlayerStatType.EnemySpeed:
                    return player.EnemySpeed;
                case PlayerStatType.EnemyCount:
                    return player.EnemyCount;
                case PlayerStatType.BossDamageBonus:
                    return player.BossDamageBonus;
                case PlayerStatType.FruitRecovery:
                    return player.FruitRecovery;
                case PlayerStatType.ExclusiveStat:
                    return player.ExclusiveStat;
                default:
                    return null;
            }
        }

        private void RemoveExpiredEffects()
        {
            for (int i = activeEffects.Count - 1; i >= 0; i--)
            {
                if (activeEffects[i] != null && activeEffects[i].IsExpired)
                {
                    activeEffects.RemoveAt(i);
                }
            }
        }

        private void ClearInventoryRuntimeState()
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;

            for (int i = ownedItems.Count - 1; i >= 0; i--)
            {
                OwnedItemStack stack = ownedItems[i];
                if (stack == null || stack.itemData == null) continue;

                int count = Mathf.Max(0, stack.count);
                for (int removeIndex = 0; removeIndex < count; removeIndex++)
                {
                    RemoveItemStatModifiers(stack.itemData, player);
                }
            }

            for (int i = activeEffects.Count - 1; i >= 0; i--)
            {
                activeEffects[i]?.OnRemove(this, player);
            }

            for (int i = effectPermanentModifiers.Count - 1; i >= 0; i--)
            {
                RemoveStatModifier(player, effectPermanentModifiers[i]);
            }

            ownedItems.Clear();
            activeEffects.Clear();
            permanentOwnedModifiers.Clear();
            effectPermanentModifiers.Clear();
        }
    }
}
