using UnityEngine;

namespace CardCastle.Entity
{
    public static class ItemEffectText
    {
        public static string FormatModifier(ItemStatModifier modifier)
        {
            string sign = modifier.value >= 0f ? "+" : string.Empty;
            if (modifier.modifierType == StatModifierType.Percent)
            {
                return $"{GetStatLabel(modifier.statType)} {sign}{modifier.value * 100f:0.#}%";
            }

            return $"{GetStatLabel(modifier.statType)} {sign}{modifier.value:0.#}";
        }

        public static string FormatTimedGrowth(TimedStatGrowthEffect effect)
        {
            string sign = effect.valuePerTick >= 0f ? "+" : string.Empty;
            string valueText = effect.modifierType == StatModifierType.Percent
                ? $"{sign}{effect.valuePerTick * 100f:0.#}%"
                : $"{sign}{effect.valuePerTick:0.#}";
            string resetText = effect.resetOnPlayerDamage ? "，受伤重置" : string.Empty;

            return $"每 {Mathf.Max(0.1f, effect.tickInterval):0.#} 秒 {GetStatLabel(effect.statType)} {valueText}{resetText}";
        }

        public static string GetStatLabel(PlayerStatType statType)
        {
            switch (statType)
            {
                case PlayerStatType.MaxHealth:
                    return "最大生命";
                case PlayerStatType.HealthRegen:
                    return "生命回复";
                case PlayerStatType.Defense:
                    return "防御";
                case PlayerStatType.Evasion:
                    return "闪避";
                case PlayerStatType.MoveSpeed:
                    return "移速";
                case PlayerStatType.PhysicalDamage:
                    return "物理伤害";
                case PlayerStatType.ElementalDamage:
                    return "元素伤害";
                case PlayerStatType.DamageBonus:
                    return "伤害加成";
                case PlayerStatType.FlowRate:
                    return "流速";
                case PlayerStatType.Luck:
                    return "幸运";
                case PlayerStatType.ExperienceGain:
                    return "经验获取";
                case PlayerStatType.ItemPrice:
                    return "道具优惠";
                case PlayerStatType.RefreshPrice:
                    return "刷新优惠";
                case PlayerStatType.PickupRange:
                    return "拾取范围";
                case PlayerStatType.EnemyDamage:
                    return "敌人伤害";
                case PlayerStatType.EnemyHealth:
                    return "敌人血量";
                case PlayerStatType.EnemySpeed:
                    return "敌人速度";
                case PlayerStatType.EnemyCount:
                    return "敌人数量";
                case PlayerStatType.BossDamageBonus:
                    return "对BOSS伤害";
                case PlayerStatType.FruitRecovery:
                    return "水果回复";
                case PlayerStatType.ExclusiveStat:
                    return "铸造";
                default:
                    return statType.ToString();
            }
        }
    }
}
