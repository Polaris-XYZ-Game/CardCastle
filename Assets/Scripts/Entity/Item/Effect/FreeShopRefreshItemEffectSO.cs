using UnityEngine;

namespace CardCastle.Entity
{
    [CreateAssetMenu(fileName = "NewFreeShopRefreshEffect", menuName = "CardCastle/Item Effects/Free Shop Refresh")]
    public class FreeShopRefreshItemEffectSO : ItemEffectSO
    {
        [Min(1)] public int paidRefreshesPerFreeRefresh = 3;

        public override ItemEffectRuntime CreateRuntime(ItemDataSO sourceItem)
        {
            return new FreeShopRefreshItemEffectRuntime(sourceItem, this);
        }

        public override string GetEffectDescription()
        {
            return $"每刷新商店 {Mathf.Max(1, paidRefreshesPerFreeRefresh)} 次，获得 1 次免费刷新";
        }

        private sealed class FreeShopRefreshItemEffectRuntime : ItemEffectRuntime, IFreeShopRefreshEffect
        {
            private readonly FreeShopRefreshItemEffectSO effectData;
            private int paidRefreshProgress;
            private int freeRefreshCharges;

            public int FreeShopRefreshCharges => freeRefreshCharges;

            public FreeShopRefreshItemEffectRuntime(ItemDataSO sourceItem, FreeShopRefreshItemEffectSO effectData)
                : base(sourceItem)
            {
                this.effectData = effectData;
            }

            public override void OnPaidShopRefresh(ItemManager itemManager)
            {
                int requiredRefreshes = Mathf.Max(1, effectData.paidRefreshesPerFreeRefresh);
                paidRefreshProgress++;

                if (paidRefreshProgress >= requiredRefreshes)
                {
                    paidRefreshProgress = 0;
                    freeRefreshCharges++;
                }

                EventBus.Publish(new PlayerStatsChangedEvent());
            }

            public bool TryConsumeFreeShopRefresh(ItemManager itemManager)
            {
                if (freeRefreshCharges <= 0)
                {
                    return false;
                }

                freeRefreshCharges--;
                EventBus.Publish(new PlayerStatsChangedEvent());
                return true;
            }
        }
    }
}
