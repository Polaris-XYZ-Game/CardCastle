using System.Collections.Generic;
using UnityEngine;

namespace CardCastle.Entity
{
    public abstract class RuntimeConfiguredItemEffectSO : ItemEffectSO
    {
        public override string GetEffectDescription()
        {
            return description;
        }

        [TextArea] public string description;
    }

    public class FreeShopRefreshChargeItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Min(1)] public int charges = 1;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime, IFreeShopRefreshEffect
        {
            private int charges;

            public Runtime(ItemDataSO sourceItem, FreeShopRefreshChargeItemEffectSO effectData) : base(sourceItem)
            {
                charges = Mathf.Max(1, effectData.charges);
            }

            public int FreeShopRefreshCharges => charges;

            public bool TryConsumeFreeShopRefresh(ItemManager itemManager)
            {
                if (charges <= 0) return false;

                charges--;
                EventBus.Publish(new PlayerStatsChangedEvent());
                return true;
            }
        }
    }

    public class CardDamageMultiplierItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Min(0f)] public float bonusMultiplier = 0.1f;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly CardDamageMultiplierItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, CardDamageMultiplierItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void ModifyCardDamage(ItemManager itemManager, PlayerController player, CardDamageContext context)
            {
                if (context == null) return;

                context.MultiplyDamage(1f + Mathf.Max(0f, effectData.bonusMultiplier));
            }
        }
    }

    public class CardDamageScalingBonusItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public CardFamily requiredFamily = CardFamily.None;
        [Min(0f)] public float physicalScalingBonus;
        [Min(0f)] public float elementalScalingBonus;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly CardDamageScalingBonusItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, CardDamageScalingBonusItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void ModifyCardDamageScaling(ItemManager itemManager, PlayerController player, CardDamageScalingContext context)
            {
                if (context == null || context.cardData == null) return;
                if (effectData.requiredFamily != CardFamily.None && context.cardData.cardFamily != effectData.requiredFamily) return;

                context.physicalScaling += Mathf.Max(0f, effectData.physicalScalingBonus);
                context.elementalScaling += Mathf.Max(0f, effectData.elementalScalingBonus);
            }
        }
    }

    public class ManualShopRefreshPermanentStatChanceItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Range(0f, 1f)] public float chance = 0.5f;
        public ItemStatModifier modifier;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly ManualShopRefreshPermanentStatChanceItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, ManualShopRefreshPermanentStatChanceItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnManualShopRefresh(ItemManager itemManager)
            {
                PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
                if (itemManager == null || player == null || Random.value > effectData.chance) return;

                itemManager.ApplyPermanentStatModifier(player, effectData.modifier);
                EventBus.Publish(new PlayerStatsChangedEvent());
            }
        }
    }

    public class CardFamilyWeaponGainChanceItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public CardFamily requiredFamily = CardFamily.None;
        [Range(0f, 1f)] public float chance = 0.1f;
        [Min(1)] public int weaponAmount = 1;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly CardFamilyWeaponGainChanceItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, CardFamilyWeaponGainChanceItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnCardSlotFired(ItemManager itemManager, PlayerController player, CardSlotFiredEvent evt)
            {
                if (player == null || evt.card == null || Random.value > effectData.chance) return;
                if (effectData.requiredFamily != CardFamily.None && evt.card.cardFamily != effectData.requiredFamily) return;

                player.AddWeapons(effectData.weaponAmount);
            }
        }
    }

    public class WeaponDepletedRefillOnceItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Range(0f, 1f)] public float refillPortion = 0.3f;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly WeaponDepletedRefillOnceItemEffectSO effectData;
            private bool waveRunning;
            private bool triggered;
            private bool hadWeapons;

            public Runtime(ItemDataSO sourceItem, WeaponDepletedRefillOnceItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnBattleResourcesInitialized(ItemManager itemManager, PlayerController player, PlayerBattleResourcesInitializedEvent evt)
            {
                waveRunning = player != null && player.IsArmMaster;
                triggered = false;
                hadWeapons = player != null && player.CurrentWeapons > 0;
            }

            public override void Tick(ItemManager itemManager, PlayerController player, float deltaTime)
            {
                if (!waveRunning || triggered || player == null || !player.IsArmMaster) return;

                if (player.CurrentWeapons > 0)
                {
                    hadWeapons = true;
                    return;
                }

                if (!hadWeapons) return;

                int amount = Mathf.RoundToInt(player.MaxBattleWeapons * Mathf.Clamp01(effectData.refillPortion));
                if (amount <= 0) return;

                player.AddWeapons(Mathf.Max(1, amount));
                triggered = true;
            }

            public override void OnWaveEnded(ItemManager itemManager, PlayerController player, WaveEndedEvent evt)
            {
                waveRunning = false;
                triggered = false;
                hadWeapons = false;
            }
        }
    }

    public class WaveTimedWeaponGainItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Min(0.1f)] public float tickInterval = 4f;
        [Min(1)] public int weaponAmount = 1;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly WaveTimedWeaponGainItemEffectSO effectData;
            private float timer;
            private bool waveRunning;

            public Runtime(ItemDataSO sourceItem, WaveTimedWeaponGainItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnWaveStarted(ItemManager itemManager, PlayerController player, WaveStartedEvent evt)
            {
                timer = 0f;
                waveRunning = player != null && player.IsArmMaster;
            }

            public override void Tick(ItemManager itemManager, PlayerController player, float deltaTime)
            {
                if (!waveRunning || player == null || !player.IsArmMaster || deltaTime <= 0f) return;

                timer += deltaTime;
                float interval = Mathf.Max(0.1f, effectData.tickInterval);
                while (timer >= interval)
                {
                    timer -= interval;
                    player.AddWeapons(effectData.weaponAmount);
                }
            }

            public override void OnWaveEnded(ItemManager itemManager, PlayerController player, WaveEndedEvent evt)
            {
                timer = 0f;
                waveRunning = false;
            }
        }
    }

    public class EvasionCapBonusItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Min(0f)] public float bonusPercentPoints = 5f;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime, IEvasionCapBonusEffect
        {
            private readonly EvasionCapBonusItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, EvasionCapBonusItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public float EvasionCapBonusPercentPoints => Mathf.Max(0f, effectData.bonusPercentPoints);
        }
    }

    public class BattleStartHealthPortionItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Range(0f, 1f)] public float healthPortion = 0.5f;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly BattleStartHealthPortionItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, BattleStartHealthPortionItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnBattleResourcesInitialized(ItemManager itemManager, PlayerController player, PlayerBattleResourcesInitializedEvent evt)
            {
                if (player == null) return;

                player.currentHealth = Mathf.Clamp(
                    Mathf.RoundToInt(player.MaxHealthUnits * Mathf.Clamp01(effectData.healthPortion)),
                    1,
                    player.MaxHealthUnits);
                EventBus.Publish(new PlayerStatsChangedEvent());
            }
        }
    }

    public class PrepLockedOfferDiscountItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Range(0f, 1f)] public float discount = 0.1f;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly PrepLockedOfferDiscountItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, PrepLockedOfferDiscountItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnPrepPhaseShopEntered(ItemManager itemManager, IList<ShopOfferPriceContext> offers)
            {
                if (offers == null) return;

                float multiplier = 1f - Mathf.Clamp01(effectData.discount);
                for (int i = 0; i < offers.Count; i++)
                {
                    if (offers[i] != null && offers[i].isLocked)
                    {
                        offers[i].MultiplyCost(multiplier);
                    }
                }
            }
        }
    }

    public class PermanentHeldStatBonusItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public PlayerStatType sourceStatType;
        [Min(0.0001f)] public float sourceValuePerBonus = 1f;
        public PlayerStatType targetStatType;
        public StatModifierType modifierType;
        public float valuePerBonus = 1f;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly PermanentHeldStatBonusItemEffectSO effectData;
            private int appliedBonusCount;

            public Runtime(ItemDataSO sourceItem, PermanentHeldStatBonusItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnAcquire(ItemManager itemManager, PlayerController player)
            {
                Recalculate(itemManager, player);
            }

            public override void OnItemInventoryChanged(ItemManager itemManager, ItemInventoryChangedEvent evt)
            {
                PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
                Recalculate(itemManager, player);
            }

            private void Recalculate(ItemManager itemManager, PlayerController player)
            {
                if (itemManager == null || player == null) return;

                RemoveApplied(itemManager, player);

                float permanentSourceValue = itemManager.GetPermanentOwnedStatValue(effectData.sourceStatType);
                int bonusCount = Mathf.FloorToInt(permanentSourceValue / Mathf.Max(0.0001f, effectData.sourceValuePerBonus));
                if (bonusCount <= 0) return;

                ItemStatModifier modifier = BuildModifier(effectData.valuePerBonus * bonusCount);
                itemManager.ApplyStatModifier(player, modifier);
                appliedBonusCount = bonusCount;
                EventBus.Publish(new PlayerStatsChangedEvent());
            }

            private void RemoveApplied(ItemManager itemManager, PlayerController player)
            {
                if (appliedBonusCount <= 0) return;

                itemManager.RemoveStatModifier(player, BuildModifier(effectData.valuePerBonus * appliedBonusCount));
                appliedBonusCount = 0;
            }

            private ItemStatModifier BuildModifier(float value)
            {
                return new ItemStatModifier
                {
                    statType = effectData.targetStatType,
                    modifierType = effectData.modifierType,
                    value = value
                };
            }
        }
    }

    public class ItemCountStatBonusItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public string countedItemID;
        public PlayerStatType targetStatType;
        public StatModifierType modifierType;
        public float valuePerItem = 1f;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly ItemCountStatBonusItemEffectSO effectData;
            private int appliedCount;

            public Runtime(ItemDataSO sourceItem, ItemCountStatBonusItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnAcquire(ItemManager itemManager, PlayerController player)
            {
                Recalculate(itemManager, player);
            }

            public override void OnItemInventoryChanged(ItemManager itemManager, ItemInventoryChangedEvent evt)
            {
                PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
                Recalculate(itemManager, player);
            }

            private void Recalculate(ItemManager itemManager, PlayerController player)
            {
                if (itemManager == null || player == null) return;

                RemoveApplied(itemManager, player);

                int count = ItemEffectCounting.CountOwnedItems(itemManager.OwnedItems, effectData.countedItemID);
                if (count <= 0) return;

                itemManager.ApplyStatModifier(player, BuildModifier(effectData.valuePerItem * count));
                appliedCount = count;
                EventBus.Publish(new PlayerStatsChangedEvent());
            }

            private void RemoveApplied(ItemManager itemManager, PlayerController player)
            {
                if (appliedCount <= 0) return;

                itemManager.RemoveStatModifier(player, BuildModifier(effectData.valuePerItem * appliedCount));
                appliedCount = 0;
            }

            private ItemStatModifier BuildModifier(float value)
            {
                return new ItemStatModifier
                {
                    statType = effectData.targetStatType,
                    modifierType = effectData.modifierType,
                    value = value
                };
            }
        }
    }

    public class ShopPurchaseCoinChanceItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Range(0f, 1f)] public float chance = 0.1f;
        [Range(0f, 1f)] public float costPortion = 0.3f;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly ShopPurchaseCoinChanceItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, ShopPurchaseCoinChanceItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnShopItemPurchased(ItemManager itemManager, ItemDataSO purchasedItem, int actualCost)
            {
                if (LevelManager.Instance == null || actualCost <= 0 || Random.value > effectData.chance) return;

                LevelManager.Instance.AddCoin(Mathf.Max(1, Mathf.RoundToInt(actualCost * effectData.costPortion)));
            }
        }
    }

    public class NextPurchaseDuplicateItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private bool expired;
            public override bool IsExpired => expired;

            public Runtime(ItemDataSO sourceItem) : base(sourceItem) { }

            public override void OnShopItemPurchased(ItemManager itemManager, ItemDataSO purchasedItem, int actualCost)
            {
                if (itemManager == null || purchasedItem == null || expired) return;

                if (itemManager.CanAddItem(purchasedItem))
                {
                    itemManager.TryAddItem(purchasedItem);
                }

                expired = true;
            }
        }
    }

    public class ShopRefreshNoCommonOnceItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Min(0)] public int cooldownRefreshes = 5;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly ShopRefreshNoCommonOnceItemEffectSO effectData;
            private int cooldown;

            public Runtime(ItemDataSO sourceItem, ShopRefreshNoCommonOnceItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override bool CanOfferShopItem(ItemManager itemManager, ItemDataSO itemData)
            {
                return cooldown > 0 || itemData == null || itemData.rarity != ItemRarity.Common;
            }

            public override void OnShopRefreshCompleted(ItemManager itemManager, IList<ShopOfferPriceContext> offers)
            {
                if (cooldown <= 0)
                {
                    cooldown = Mathf.Max(0, effectData.cooldownRefreshes);
                }
                else
                {
                    cooldown--;
                }
            }
        }
    }

    public class ShopRefreshRandomHalfPriceItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Range(0f, 1f)] public float chance = 0.5f;
        [Range(0f, 1f)] public float multiplier = 0.5f;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly ShopRefreshRandomHalfPriceItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, ShopRefreshRandomHalfPriceItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnShopRefreshCompleted(ItemManager itemManager, IList<ShopOfferPriceContext> offers)
            {
                if (offers == null || offers.Count == 0 || Random.value > effectData.chance) return;

                List<ShopOfferPriceContext> candidates = new List<ShopOfferPriceContext>();
                for (int i = 0; i < offers.Count; i++)
                {
                    if (offers[i] != null && offers[i].itemData != null && !offers[i].isLocked)
                    {
                        candidates.Add(offers[i]);
                    }
                }

                if (candidates.Count == 0) return;

                candidates[Random.Range(0, candidates.Count)].MultiplyCost(effectData.multiplier);
            }
        }
    }

    public class ShopRefreshRandomPermanentStatItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public ItemStatModifier successModifier;
        public ItemStatModifier failureModifier;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly ShopRefreshRandomPermanentStatItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, ShopRefreshRandomPermanentStatItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnShopRefreshCompleted(ItemManager itemManager, IList<ShopOfferPriceContext> offers)
            {
                PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
                if (itemManager == null || player == null) return;

                itemManager.ApplyPermanentStatModifier(player, Random.value < 0.5f ? effectData.successModifier : effectData.failureModifier);
                EventBus.Publish(new PlayerStatsChangedEvent());
            }
        }
    }

    public class BattleStartLoseAllCoinsItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            public Runtime(ItemDataSO sourceItem) : base(sourceItem) { }

            public override void OnWaveStarted(ItemManager itemManager, PlayerController player, WaveStartedEvent evt)
            {
                if (LevelManager.Instance == null || LevelManager.Instance.currentCoins <= 0) return;

                LevelManager.Instance.TryConsumeCoin(LevelManager.Instance.currentCoins);
            }
        }
    }

    public class WaveEndPermanentStatItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public ItemStatModifier modifier;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly WaveEndPermanentStatItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, WaveEndPermanentStatItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnWaveEnded(ItemManager itemManager, PlayerController player, WaveEndedEvent evt)
            {
                if (itemManager == null || player == null) return;

                itemManager.ApplyPermanentStatModifier(player, effectData.modifier);
                EventBus.Publish(new PlayerStatsChangedEvent());
            }
        }
    }

    public class WaveTimedTemporaryStatItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public ItemStatModifier modifierPerTick;
        [Min(0.1f)] public float tickInterval = 5f;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly WaveTimedTemporaryStatItemEffectSO effectData;
            private float timer;
            private int appliedTicks;
            private bool waveRunning;

            public Runtime(ItemDataSO sourceItem, WaveTimedTemporaryStatItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnWaveStarted(ItemManager itemManager, PlayerController player, WaveStartedEvent evt)
            {
                timer = 0f;
                appliedTicks = 0;
                waveRunning = true;
            }

            public override void Tick(ItemManager itemManager, PlayerController player, float deltaTime)
            {
                if (!waveRunning || itemManager == null || player == null || deltaTime <= 0f) return;

                timer += deltaTime;
                float interval = Mathf.Max(0.1f, effectData.tickInterval);
                bool changed = false;
                while (timer >= interval)
                {
                    timer -= interval;
                    itemManager.ApplyStatModifier(player, effectData.modifierPerTick);
                    appliedTicks++;
                    changed = true;
                }

                if (changed)
                {
                    EventBus.Publish(new PlayerStatsChangedEvent());
                }
            }

            public override void OnWaveEnded(ItemManager itemManager, PlayerController player, WaveEndedEvent evt)
            {
                if (itemManager != null && player != null)
                {
                    for (int i = 0; i < appliedTicks; i++)
                    {
                        itemManager.RemoveStatModifier(player, effectData.modifierPerTick);
                    }
                }

                timer = 0f;
                appliedTicks = 0;
                waveRunning = false;
                EventBus.Publish(new PlayerStatsChangedEvent());
            }
        }
    }

    public class WaveHalfTimeTemporaryStatsItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public List<ItemStatModifier> modifiers = new List<ItemStatModifier>();

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly WaveHalfTimeTemporaryStatsItemEffectSO effectData;
            private float halfTime;
            private float elapsed;
            private bool waveRunning;
            private bool applied;

            public Runtime(ItemDataSO sourceItem, WaveHalfTimeTemporaryStatsItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnWaveStarted(ItemManager itemManager, PlayerController player, WaveStartedEvent evt)
            {
                halfTime = Mathf.Max(0f, evt.waveDuration * 0.5f);
                elapsed = 0f;
                applied = false;
                waveRunning = true;
            }

            public override void Tick(ItemManager itemManager, PlayerController player, float deltaTime)
            {
                if (!waveRunning || applied || itemManager == null || player == null) return;

                elapsed += Mathf.Max(0f, deltaTime);
                if (elapsed < halfTime) return;

                for (int i = 0; i < effectData.modifiers.Count; i++)
                {
                    itemManager.ApplyStatModifier(player, effectData.modifiers[i]);
                }

                applied = true;
                EventBus.Publish(new PlayerStatsChangedEvent());
            }

            public override void OnWaveEnded(ItemManager itemManager, PlayerController player, WaveEndedEvent evt)
            {
                if (applied && itemManager != null && player != null)
                {
                    for (int i = 0; i < effectData.modifiers.Count; i++)
                    {
                        itemManager.RemoveStatModifier(player, effectData.modifiers[i]);
                    }
                }

                waveRunning = false;
                applied = false;
                elapsed = 0f;
                EventBus.Publish(new PlayerStatsChangedEvent());
            }
        }
    }

    public class TreasureMapRewardZoneItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Min(0f)] public float spawnDelay = 10f;
        [Min(0.1f)] public float zoneRadius = 2.5f;
        [Min(0.1f)] public float requiredStayDuration = 10f;
        public List<int> coinRewards = new List<int> { 40, 50, 60 };

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly TreasureMapRewardZoneItemEffectSO effectData;
            private GameObject zoneObject;
            private Vector2 zoneCenter;
            private float elapsed;
            private float stayTimer;
            private bool waveRunning;
            private bool zoneSpawned;
            private bool rewarded;

            public Runtime(ItemDataSO sourceItem, TreasureMapRewardZoneItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnWaveStarted(ItemManager itemManager, PlayerController player, WaveStartedEvent evt)
            {
                elapsed = 0f;
                stayTimer = 0f;
                waveRunning = true;
                zoneSpawned = false;
                rewarded = false;
                DestroyZone();
            }

            public override void Tick(ItemManager itemManager, PlayerController player, float deltaTime)
            {
                if (!waveRunning || rewarded || player == null || deltaTime <= 0f) return;

                elapsed += deltaTime;
                if (!zoneSpawned)
                {
                    if (elapsed < Mathf.Max(0f, effectData.spawnDelay)) return;

                    SpawnZone(player);
                }

                float radius = Mathf.Max(0.1f, effectData.zoneRadius);
                bool playerInZone = ((Vector2)player.transform.position - zoneCenter).sqrMagnitude <= radius * radius;
                stayTimer = playerInZone ? stayTimer + deltaTime : 0f;

                if (stayTimer < Mathf.Max(0.1f, effectData.requiredStayDuration)) return;

                if (LevelManager.Instance != null)
                {
                    LevelManager.Instance.AddCoin(PickReward());
                }

                rewarded = true;
                DestroyZone();
            }

            public override void OnWaveEnded(ItemManager itemManager, PlayerController player, WaveEndedEvent evt)
            {
                waveRunning = false;
                DestroyZone();
            }

            private void SpawnZone(PlayerController player)
            {
                zoneCenter = PickZoneCenter(player);
                zoneSpawned = true;

                zoneObject = new GameObject("TreasureMapRewardZone");
                zoneObject.transform.position = zoneCenter;
                LineRenderer line = zoneObject.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.loop = true;
                line.positionCount = 48;
                line.startWidth = 0.08f;
                line.endWidth = 0.08f;
                line.material = new Material(Shader.Find("Sprites/Default"));
                line.startColor = new Color(1f, 0.82f, 0.25f, 0.9f);
                line.endColor = line.startColor;

                float radius = Mathf.Max(0.1f, effectData.zoneRadius);
                for (int i = 0; i < line.positionCount; i++)
                {
                    float angle = i / (float)line.positionCount * Mathf.PI * 2f;
                    line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
                }
            }

            private Vector2 PickZoneCenter(PlayerController player)
            {
                Vector2 origin = player != null ? (Vector2)player.transform.position : Vector2.zero;
                Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(4f, 8f);
                if (offset.sqrMagnitude <= 0.01f)
                {
                    offset = Vector2.right * 4f;
                }

                return MapBounds.ClampToMap(origin + offset);
            }

            private int PickReward()
            {
                if (effectData.coinRewards == null || effectData.coinRewards.Count == 0)
                {
                    return 0;
                }

                return Mathf.Max(0, effectData.coinRewards[Random.Range(0, effectData.coinRewards.Count)]);
            }

            private void DestroyZone()
            {
                if (zoneObject == null) return;

                Object.Destroy(zoneObject);
                zoneObject = null;
            }
        }
    }

    public class StationaryTemporaryStatItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public ItemStatModifier modifier;
        [Min(0f)] public float movementThreshold = 0.01f;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly StationaryTemporaryStatItemEffectSO effectData;
            private bool applied;

            public Runtime(ItemDataSO sourceItem, StationaryTemporaryStatItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void Tick(ItemManager itemManager, PlayerController player, float deltaTime)
            {
                if (itemManager == null || player == null) return;

                float threshold = Mathf.Max(0f, effectData.movementThreshold);
                bool isStationary = player.MoveInput.sqrMagnitude <= threshold * threshold;
                if (isStationary == applied) return;

                if (isStationary)
                {
                    itemManager.ApplyStatModifier(player, effectData.modifier);
                    applied = true;
                }
                else
                {
                    itemManager.RemoveStatModifier(player, effectData.modifier);
                    applied = false;
                }

                EventBus.Publish(new PlayerStatsChangedEvent());
            }
        }
    }

    public class LevelUpRandomPermanentStatItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public List<ItemStatModifier> candidates = new List<ItemStatModifier>();

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly LevelUpRandomPermanentStatItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, LevelUpRandomPermanentStatItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnLevelUp(ItemManager itemManager, PlayerController player, LevelUpEvent evt)
            {
                if (itemManager == null || player == null || effectData.candidates.Count == 0) return;

                itemManager.ApplyPermanentStatModifier(player, effectData.candidates[Random.Range(0, effectData.candidates.Count)]);
                EventBus.Publish(new PlayerStatsChangedEvent());
            }
        }
    }

    public class EnemyKillHealChanceItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Range(0f, 1f)] public float chance = 0.1f;
        [Min(1)] public int healAmount = 5;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly EnemyKillHealChanceItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, EnemyKillHealChanceItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnEnemyDied(ItemManager itemManager, PlayerController player, EnemyDiedEvent evt)
            {
                if (player == null || Random.value > effectData.chance) return;

                player.Heal(effectData.healAmount);
            }
        }
    }

    public class CardFiredCoinChanceItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Range(0f, 1f)] public float chance = 0.05f;
        [Min(1)] public int coinAmount = 10;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly CardFiredCoinChanceItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, CardFiredCoinChanceItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnCardSlotFired(ItemManager itemManager, PlayerController player, CardSlotFiredEvent evt)
            {
                if (LevelManager.Instance == null || Random.value > effectData.chance) return;

                LevelManager.Instance.AddCoin(effectData.coinAmount);
            }
        }
    }

    public class DeckShuffleFireWaitingCardsItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            public Runtime(ItemDataSO sourceItem) : base(sourceItem) { }

            public override void OnDeckShuffled(ItemManager itemManager, PlayerController player, DeckShuffledEvent evt)
            {
                if (HandManager.Instance == null) return;

                HandManager.Instance.FireWaitingCards();
            }
        }
    }

    public class DeckShuffleCollectPickupsItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            public Runtime(ItemDataSO sourceItem) : base(sourceItem) { }

            public override void OnDeckShuffled(ItemManager itemManager, PlayerController player, DeckShuffledEvent evt)
            {
                if (PoolManager.Instance == null || player == null) return;

                List<GameObject> activeObjects = PoolManager.Instance.GetActiveObjectsSnapshot();
                for (int i = 0; i < activeObjects.Count; i++)
                {
                    GameObject activeObject = activeObjects[i];
                    if (activeObject == null || !activeObject.activeInHierarchy) continue;

                    IPickupCollectible pickup = activeObject.GetComponent<IPickupCollectible>();
                    pickup?.CollectForPlayer(player);
                }
            }
        }
    }

    public class FruitDropCandyChanceItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Range(0f, 1f)] public float chance = 0.05f;
        [Min(1)] public int maxHealthBonus = 1;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly FruitDropCandyChanceItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, FruitDropCandyChanceItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnFruitPickupSpawned(ItemManager itemManager, FruitPickup fruitPickup)
            {
                if (fruitPickup == null || fruitPickup.IsCandy || Random.value > effectData.chance) return;

                fruitPickup.ConfigureAsCandy(effectData.maxHealthBonus);
            }
        }
    }

    public class CardAddedPermanentStatItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        public ItemStatModifier modifier;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly CardAddedPermanentStatItemEffectSO effectData;

            public Runtime(ItemDataSO sourceItem, CardAddedPermanentStatItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnCardAddedToMasterDeck(ItemManager itemManager, PlayerController player, CardAddedToMasterDeckEvent evt)
            {
                if (itemManager == null || player == null || evt.card == null) return;

                itemManager.ApplyPermanentStatModifier(player, effectData.modifier);
                EventBus.Publish(new PlayerStatsChangedEvent());
            }
        }
    }

    public class DeathReviveOnceItemEffectSO : RuntimeConfiguredItemEffectSO
    {
        [Range(0f, 1f)] public float maxHealthPortion = 0.4f;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new Runtime(sourceItem, this);
        }

        private sealed class Runtime : ItemEffectRuntime
        {
            private readonly DeathReviveOnceItemEffectSO effectData;
            private bool expired;

            public Runtime(ItemDataSO sourceItem, DeathReviveOnceItemEffectSO effectData) : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override bool IsExpired => expired;

            public override bool TryPreventPlayerDeath(ItemManager itemManager, PlayerController player)
            {
                if (player == null || expired) return false;

                int reviveHealth = Mathf.Max(1, Mathf.RoundToInt(player.MaxHealthUnits * effectData.maxHealthPortion));
                player.ReviveWithHealth(reviveHealth);
                expired = true;
                return true;
            }
        }
    }

    public static class ItemEffectCounting
    {
        public static int CountOwnedItems(IReadOnlyList<OwnedItemStack> ownedItems, string itemID)
        {
            if (ownedItems == null || string.IsNullOrEmpty(itemID)) return 0;

            int count = 0;
            for (int i = 0; i < ownedItems.Count; i++)
            {
                OwnedItemStack stack = ownedItems[i];
                if (stack != null && stack.itemData != null && stack.itemData.itemID == itemID)
                {
                    count += Mathf.Max(0, stack.count);
                }
            }

            return count;
        }
    }
}
