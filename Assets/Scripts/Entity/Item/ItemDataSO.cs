using System.Collections.Generic;
using UnityEngine;

namespace CardCastle.Entity
{
    public enum ItemSourceType
    {
        Shop,
        Event,
        Boss
    }

    public enum ItemRarity
    {
        Common,
        Rare,
        Epic,
        Legendary
    }

    public enum PlayerStatType
    {
        MaxHealth = 0,
        HealthRegen = 1,
        Defense = 2,
        Evasion = 3,
        MoveSpeed = 4,
        PhysicalDamage = 10,
        ElementalDamage = 11,
        DamageBonus = 12,
        FlowRate = 13,
        Luck = 14,
        ExperienceGain = 20,
        ItemPrice = 21,
        RefreshPrice = 22,
        PickupRange = 23,
        EnemyDamage = 24,
        EnemyHealth = 25,
        EnemySpeed = 26,
        EnemyCount = 27,
        BossDamageBonus = 28,
        FruitRecovery = 29,
        ExclusiveStat = 30,
    }

    public enum StatModifierType
    {
        Flat,
        Percent
    }

    [System.Serializable]
    public struct ItemStatModifier
    {
        public PlayerStatType statType;
        public StatModifierType modifierType;
        public float value;
    }

    [System.Serializable]
    public struct TimedStatGrowthEffect
    {
        public PlayerStatType statType;
        public StatModifierType modifierType;
        public float valuePerTick;
        [Min(0.1f)] public float tickInterval;
        public bool resetOnPlayerDamage;
    }

    [CreateAssetMenu(fileName = "NewItemData", menuName = "CardCastle/ItemData")]
    public class ItemDataSO : ScriptableObject
    {
        [Header("Basic Info")]
        public string itemID;
        public string itemName;
        [TextArea]
        public string description;
        public Sprite icon;

        [Header("Acquisition")]
        public ItemSourceType sourceType = ItemSourceType.Shop;
        public CharacterMechanicType requiredCharacterMechanic = CharacterMechanicType.None;
        public ItemRarity rarity = ItemRarity.Common;

        [Header("Shop Settings")]
        public int cost;
        public bool isUnique = false;
        [Min(0f)] public float shopWeight = 1f;
        [Tooltip("When enabled, this item can only be owned up to maxStack. Unique items are always limited to 1.")]
        public bool hasPurchaseLimit = false;
        [Min(1)] public int maxStack = 1;

        [Header("Simple Stat Modifiers")]
        public List<ItemStatModifier> statModifiers = new List<ItemStatModifier>();

        [Header("Special Effects")]
        public List<ItemEffectSO> effects = new List<ItemEffectSO>();

        public bool HasOwnedCountLimit => isUnique || hasPurchaseLimit;

        public int MaxOwnedCount
        {
            get
            {
                if (isUnique)
                {
                    return 1;
                }

                return hasPurchaseLimit ? Mathf.Max(1, maxStack) : 0;
            }
        }

        public bool ShouldShowPurchaseLimitInShop => hasPurchaseLimit && MaxOwnedCount > 0;
    }
}
