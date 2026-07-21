using UnityEngine;

namespace CardCastle.Entity
{
    [CreateAssetMenu(fileName = "NewTimedStatGrowthEffect", menuName = "CardCastle/Item Effects/Timed Stat Growth")]
    public class TimedStatGrowthItemEffectSO : ItemEffectSO
    {
        public TimedStatGrowthEffect effect;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new TimedStatGrowthItemEffectRuntime(sourceItem, this);
        }

        public override string GetEffectDescription()
        {
            return ItemEffectText.FormatTimedGrowth(effect);
        }

        private sealed class TimedStatGrowthItemEffectRuntime : ItemEffectRuntime
        {
            private readonly TimedStatGrowthItemEffectSO effectData;
            private float timer;
            private int appliedTicks;

            public TimedStatGrowthItemEffectRuntime(ItemDataSO sourceItem, TimedStatGrowthItemEffectSO effectData)
                : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void Tick(ItemManager itemManager, PlayerController player, float deltaTime)
            {
                if (itemManager == null || player == null || deltaTime <= 0f)
                {
                    return;
                }

                TimedStatGrowthEffect growthEffect = effectData.effect;
                if (growthEffect.tickInterval <= 0f || Mathf.Approximately(growthEffect.valuePerTick, 0f))
                {
                    return;
                }

                timer += deltaTime;
                float tickInterval = Mathf.Max(0.1f, growthEffect.tickInterval);
                bool changedAnyStat = false;

                while (timer >= tickInterval)
                {
                    timer -= tickInterval;
                    itemManager.ApplyStatModifier(player, ToModifier(growthEffect));
                    appliedTicks++;
                    changedAnyStat = true;
                }

                if (changedAnyStat)
                {
                    EventBus.Publish(new PlayerStatsChangedEvent());
                }
            }

            public override void OnPlayerDamaged(ItemManager itemManager, PlayerController player, PlayerDamageEvent evt)
            {
                if (itemManager == null || player == null || !effectData.effect.resetOnPlayerDamage)
                {
                    return;
                }

                for (int i = 0; i < appliedTicks; i++)
                {
                    itemManager.RemoveStatModifier(player, ToModifier(effectData.effect));
                }

                timer = 0f;
                appliedTicks = 0;
                EventBus.Publish(new PlayerStatsChangedEvent());
            }

            private ItemStatModifier ToModifier(TimedStatGrowthEffect growthEffect)
            {
                return new ItemStatModifier
                {
                    statType = growthEffect.statType,
                    modifierType = growthEffect.modifierType,
                    value = growthEffect.valuePerTick
                };
            }
        }
    }
}
