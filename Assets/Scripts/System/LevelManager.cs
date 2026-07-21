using UnityEngine;
using CardCastle.Entity;

public class LevelManager : EagerSingleton<LevelManager>
{
    [Header("等级与资产信息 (Debug观察)")]
    public int currentLevel = 1;
    public int currentExp = 0;
    public int actionPoints = 0;
    public int currentCoins = 0;

    [Header("升级曲线配置")]
    public int baseExpRequired = 10;
    public float expMultiplier = 1.2f;

    public int CurrentExpToNextLevel => GetExpToNextLevel();

    [Header("掉落物预制体")]
    public GameObject coinPrefab;
    public GameObject fruitPrefab;

    [Header("金币掉落表现")]
    public float minCoinScale = 0.8f;
    public float maxCoinScale = 1.6f;
    public int coinValueForMaxScale = 20;

    [Header("金币掉落规则")]
    [Range(0f, 1f)] public float baseCoinDropChance = 0.35f;
    [Tooltip("每层对金币价值的额外乘算增益，例如 0.08 表示每层 +8%。")]
    public float coinValuePerLayerBonus = 0.08f;
    [Range(0f, 1f)] public float maxLuckCoinDropBonus = 0.65f;
    [Tooltip("幸运收益衰减系数，越大表示越早进入边际递减。")]
    public float luckDiminishingScale = 4.0f;

    [Header("水果掉落规则")]
    [Range(0f, 1f)] public float fruitDropChance = 0.1f;

    protected override void Awake()
    {
        base.Awake();
    }

    public LevelSaveData CaptureSaveData()
    {
        return new LevelSaveData
        {
            currentLevel = currentLevel,
            currentExp = currentExp,
            actionPoints = actionPoints,
            currentCoins = currentCoins
        };
    }

    public void RestoreSaveData(LevelSaveData data)
    {
        if (data == null) return;

        currentLevel = Mathf.Max(1, data.currentLevel);
        currentExp = Mathf.Max(0, data.currentExp);
        actionPoints = Mathf.Max(0, data.actionPoints);
        currentCoins = Mathf.Max(0, data.currentCoins);

        EventBus.Publish(new ExpChangedEvent
        {
            currentExp = currentExp,
            expToNextLevel = GetExpToNextLevel()
        });
        EventBus.Publish(new APChangedEvent { currentAP = actionPoints });
        EventBus.Publish(new CoinChangedEvent { currentCoins = currentCoins });
    }

    private void OnEnable()
    {
        EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
    }

    private void OnEnemyDied(EnemyDiedEvent evt)
    {
        if (evt.expReward > 0)
        {
            AddExp(CalculateExpReward(evt.expReward));
        }

        int coinValue = CalculateCoinValue(evt.coinReward);
        if (coinValue > 0 && ShouldDropCoin() && coinPrefab != null)
        {
            Vector2 randomOffset = Random.insideUnitCircle * 0.35f;
            Vector2 dropPos = MapBounds.ClampToMap(evt.deathPos + randomOffset);
            GameObject coinObj = PoolManager.Instance.Spawn(coinPrefab, dropPos, Quaternion.identity);
            CoinPickup coinPickup = coinObj != null ? coinObj.GetComponent<CoinPickup>() : null;

            if (coinPickup != null)
            {
                coinPickup.Configure(coinValue, minCoinScale, maxCoinScale, coinValueForMaxScale);
            }
        }

        TryDropFruit(evt.deathPos);
    }

    private void AddExp(int amount)
    {
        currentExp += amount;

        int expNeeded = GetExpToNextLevel();
        while (currentExp >= expNeeded)
        {
            currentExp -= expNeeded;
            LevelUp();
            expNeeded = GetExpToNextLevel();
        }

        EventBus.Publish(new ExpChangedEvent
        {
            currentExp = currentExp,
            expToNextLevel = expNeeded
        });
    }

    private void LevelUp()
    {
        currentLevel++;
        actionPoints++;

        Debug.Log($"升级了！当前等级: {currentLevel}, AP: {actionPoints}");

        EventBus.Publish(new LevelUpEvent
        {
            newLevel = currentLevel,
            currentActionPoints = actionPoints
        });

        EventBus.Publish(new APChangedEvent { currentAP = actionPoints });
    }

    private int GetExpToNextLevel()
    {
        return Mathf.RoundToInt(baseExpRequired * Mathf.Pow(expMultiplier, currentLevel - 1));
    }

    public void AddCoin(int amount)
    {
        currentCoins += amount;
        EventBus.Publish(new CoinChangedEvent { currentCoins = currentCoins });
    }

    public bool TryConsumeCoin(int amount)
    {
        if (currentCoins >= amount)
        {
            currentCoins -= amount;
            EventBus.Publish(new CoinChangedEvent { currentCoins = currentCoins });
            return true;
        }
        return false;
    }

    public bool TryConsumeAP(int amount)
    {
        if (actionPoints >= amount)
        {
            actionPoints -= amount;
            EventBus.Publish(new APChangedEvent { currentAP = actionPoints });
            return true;
        }
        return false;
    }

    private bool ShouldDropCoin()
    {
        float luck = GetPlayerLuck();
        float finalChance = LuckFormula.ApplyLuckToChance(
            baseCoinDropChance,
            luck,
            maxLuckCoinDropBonus,
            luckDiminishingScale
        );

        return Random.value <= finalChance;
    }

    private void TryDropFruit(Vector2 deathPos)
    {
        if (fruitPrefab == null || Random.value > fruitDropChance) return;

        Vector2 randomOffset = Random.insideUnitCircle * 0.35f;
        Vector2 dropPos = MapBounds.ClampToMap(deathPos + randomOffset);
        GameObject fruitObj = PoolManager.Instance.Spawn(fruitPrefab, dropPos, Quaternion.identity);
        FruitPickup fruitPickup = fruitObj != null ? fruitObj.GetComponent<FruitPickup>() : null;
        if (fruitPickup != null && ItemManager.Instance != null)
        {
            ItemManager.Instance.NotifyFruitPickupSpawned(fruitPickup);
        }
    }

    private int CalculateCoinValue(int baseCoinValue)
    {
        if (baseCoinValue <= 0) return 0;

        int currentLayer = GetCurrentLayer();
        float layerMultiplier = 1f + Mathf.Max(0, currentLayer - 1) * coinValuePerLayerBonus;
        float difficultyMultiplier = GetDifficultyCoinMultiplier();

        return Mathf.Max(1, Mathf.RoundToInt(baseCoinValue * layerMultiplier * difficultyMultiplier));
    }

    private int GetCurrentLayer()
    {
        return WaveManager.Instance != null ? WaveManager.Instance.currentWaveIndex + 1 : 1;
    }

    private float GetDifficultyCoinMultiplier()
    {
        return 1f;
    }

    private float GetPlayerLuck()
    {
        PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
        return PlayerStatFormulas.GetStatValue(player != null ? player.Luck : null);
    }

    private int CalculateExpReward(int baseExpReward)
    {
        PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
        float expBonus = PlayerStatFormulas.GetStatValue(player != null ? player.ExperienceGain : null);
        return Mathf.Max(0, Mathf.RoundToInt(baseExpReward * Mathf.Max(0f, PlayerStatFormulas.GetPercentMultiplier(expBonus))));
    }
}

public static class LuckFormula
{
    public static float EvaluateDiminishingLuckFactor(float luck, float diminishingScale = 4f)
    {
        return PlayerStatFormulas.CalculateLuckEfficiency(luck);
    }

    public static float ApplyLuckToChance(float baseChance, float luck, float maxBonusPortion = 0.65f, float diminishingScale = 4f)
    {
        float clampedBaseChance = Mathf.Clamp01(baseChance);
        float diminishingFactor = EvaluateDiminishingLuckFactor(luck, diminishingScale);
        float boundedBonus = (1f - clampedBaseChance) * Mathf.Clamp01(maxBonusPortion) * diminishingFactor;
        return Mathf.Clamp01(clampedBaseChance + boundedBonus);
    }

    public static float ApplyLuckToWeight(float baseWeight, float luck, float maxMultiplierBonus = 0.6f, float diminishingScale = 4f)
    {
        float safeBaseWeight = Mathf.Max(0f, baseWeight);
        float diminishingFactor = EvaluateDiminishingLuckFactor(luck, diminishingScale);
        float multiplier = 1f + Mathf.Max(0f, maxMultiplierBonus) * diminishingFactor;
        return safeBaseWeight * multiplier;
    }

    public static float ApplyLuckToItemRarityWeight(float baseWeight, ItemRarity rarity, float luck)
    {
        return Mathf.Max(0f, baseWeight) * GetRarityWeightMultiplier(rarity, luck);
    }

    public static float ApplyLuckToCardRarityWeight(float baseWeight, CardRarity rarity, float luck)
    {
        return Mathf.Max(0f, baseWeight) * GetRarityWeightMultiplier(rarity, luck);
    }

    private static float GetRarityWeightMultiplier(ItemRarity rarity, float luck)
    {
        float luckEfficiency = PlayerStatFormulas.CalculateLuckEfficiency(luck);
        switch (rarity)
        {
            case ItemRarity.Common:
                return Mathf.Max(0f, 1f - 0.35f * luckEfficiency);
            case ItemRarity.Rare:
                return Mathf.Max(0f, 1f + 0.30f * luckEfficiency);
            case ItemRarity.Epic:
                return Mathf.Max(0f, 1f + luckEfficiency);
            case ItemRarity.Legendary:
                return Mathf.Max(0f, 1f + 2.50f * luckEfficiency);
            default:
                return 1f;
        }
    }

    private static float GetRarityWeightMultiplier(CardRarity rarity, float luck)
    {
        float luckEfficiency = PlayerStatFormulas.CalculateLuckEfficiency(luck);
        switch (rarity)
        {
            case CardRarity.Common:
                return Mathf.Max(0f, 1f - 0.35f * luckEfficiency);
            case CardRarity.Rare:
                return Mathf.Max(0f, 1f + 0.30f * luckEfficiency);
            case CardRarity.Legendary:
                return Mathf.Max(0f, 1f + 2.50f * luckEfficiency);
            default:
                return 1f;
        }
    }
}
