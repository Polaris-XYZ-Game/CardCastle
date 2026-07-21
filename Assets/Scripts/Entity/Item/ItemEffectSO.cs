using UnityEngine;

namespace CardCastle.Entity
{
    public sealed class ShopOfferPriceContext
    {
        public ItemDataSO itemData;
        public int cost;
        public bool isLocked;

        public void MultiplyCost(float multiplier)
        {
            if (cost <= 0)
            {
                return;
            }

            cost = Mathf.Max(1, Mathf.RoundToInt(cost * Mathf.Max(0f, multiplier)));
        }
    }

    public sealed class CardDamageContext
    {
        public CardDataSO cardData;
        public EnemyBase targetEnemy;
        public float damage;

        public void AddDamage(float amount)
        {
            damage += Mathf.Max(0f, amount);
        }

        public void MultiplyDamage(float multiplier)
        {
            damage *= Mathf.Max(0f, multiplier);
        }
    }

    public sealed class CardDamageScalingContext
    {
        public CardDataSO cardData;
        public float physicalScaling;
        public float elementalScaling;
    }

    public abstract class ItemEffectSO : ScriptableObject
    {
        public abstract ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem);

        public virtual string GetEffectDescription()
        {
            return string.Empty;
        }
    }

    public abstract class ItemEffectRuntime
    {
        protected readonly ItemDataSO sourceItem;

        protected ItemEffectRuntime(ItemDataSO sourceItem)
        {
            this.sourceItem = sourceItem;
        }

        public bool HasSourceItem(ItemDataSO itemData)
        {
            if (sourceItem == itemData)
            {
                return true;
            }

            return sourceItem != null
                && itemData != null
                && !string.IsNullOrEmpty(sourceItem.itemID)
                && sourceItem.itemID == itemData.itemID;
        }

        public virtual void OnAcquire(ItemManager itemManager, PlayerController player) { }
        public virtual void OnRemove(ItemManager itemManager, PlayerController player) { }
        public virtual void Tick(ItemManager itemManager, PlayerController player, float deltaTime) { }
        public virtual void OnPlayerDamaged(ItemManager itemManager, PlayerController player, PlayerDamageEvent evt) { }
        public virtual void OnPaidShopRefresh(ItemManager itemManager) { }
        public virtual void OnManualShopRefresh(ItemManager itemManager) { }
        public virtual bool CanOfferShopItem(ItemManager itemManager, ItemDataSO itemData) { return true; }
        public virtual void OnShopRefreshCompleted(ItemManager itemManager, System.Collections.Generic.IList<ShopOfferPriceContext> offers) { }
        public virtual void OnPrepPhaseShopEntered(ItemManager itemManager, System.Collections.Generic.IList<ShopOfferPriceContext> offers) { }
        public virtual void OnShopItemPurchased(ItemManager itemManager, ItemDataSO purchasedItem, int actualCost) { }
        public virtual void OnItemInventoryChanged(ItemManager itemManager, ItemInventoryChangedEvent evt) { }
        public virtual void OnWaveStarted(ItemManager itemManager, PlayerController player, WaveStartedEvent evt) { }
        public virtual void OnBattleResourcesInitialized(ItemManager itemManager, PlayerController player, PlayerBattleResourcesInitializedEvent evt) { }
        public virtual void OnWaveEnded(ItemManager itemManager, PlayerController player, WaveEndedEvent evt) { }
        public virtual void OnLevelUp(ItemManager itemManager, PlayerController player, LevelUpEvent evt) { }
        public virtual void OnEnemyDied(ItemManager itemManager, PlayerController player, EnemyDiedEvent evt) { }
        public virtual void OnCardSlotFired(ItemManager itemManager, PlayerController player, CardSlotFiredEvent evt) { }
        public virtual void OnCardAddedToMasterDeck(ItemManager itemManager, PlayerController player, CardAddedToMasterDeckEvent evt) { }
        public virtual void OnDeckShuffled(ItemManager itemManager, PlayerController player, DeckShuffledEvent evt) { }
        public virtual void OnFruitPickupSpawned(ItemManager itemManager, FruitPickup fruitPickup) { }
        public virtual void ModifyCardDamageScaling(ItemManager itemManager, PlayerController player, CardDamageScalingContext context) { }
        public virtual void ModifyCardDamage(ItemManager itemManager, PlayerController player, CardDamageContext context) { }
        public virtual bool TryPreventPlayerDeath(ItemManager itemManager, PlayerController player) { return false; }
        public virtual bool IsExpired => false;
    }

    public interface IFreeShopRefreshEffect
    {
        int FreeShopRefreshCharges { get; }
        bool TryConsumeFreeShopRefresh(ItemManager itemManager);
    }

    public interface IEvasionCapBonusEffect
    {
        float EvasionCapBonusPercentPoints { get; }
    }
}
