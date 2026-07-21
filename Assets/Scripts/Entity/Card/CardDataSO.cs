using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public enum CardRarity
{
    Common,
    Rare,
    Legendary
}

public enum TargetType
{
    Self,
    Directional,
    RandomPosition,
    NearestEnemy,
    None
}

public enum CardFamily
{
    None,
    Sword,
    Arrow
}

public abstract class CardDataSO : ScriptableObject
{
    [Header("基础信息")]
    public string cardID;
    public string cardName;
    public Sprite cardIcon;
    public CardRarity rarity = CardRarity.Common;
    public CardFamily cardFamily = CardFamily.None;
    [TextArea(3, 10)]
    public string cardDescription;

    [Header("升级配置")]
    public int cardLevel = 1;
    public CardDataSO upgradedCard;

    [Header("卡牌流转配置")]
    [Tooltip("卡牌被抽入槽位后，等待多久会自动释放。")]
    public float autoReleaseDelay = 1.5f;
    public TargetType targetType;
    [Tooltip("打出后是否进入消耗堆，不参与后续洗牌。用于诅咒卡等一次性卡。")]
    public bool isSingleUse = false;

    [Header("伤害配置")]
    public float baseDamage = 0f;
    [Tooltip("1.0 表示 100% 物理伤害。")]
    public float physicalScaling = 0f;
    [Tooltip("1.0 表示 100% 元素伤害。")]
    [FormerlySerializedAs("magicScaling")]
    public float elementalScaling = 0f;
    [Tooltip("1.0 表示 100% 灵体伤害。")]
    public float spiritScaling = 0f;

    public abstract void PlayCard(PlayerController player, Vector2 targetWorldPos, Vector2 targetDir);

    public virtual string GetDynamicDescription(PlayerController player)
    {
        return "基础卡牌描述";
    }

    public string BuildAutoReleaseDelayText()
    {
        return $"{autoReleaseDelay:0.##}";
    }

    public float CalculateDamage(PlayerController player, float contextMultiplier = 1f)
    {
        float damage = CalculateRawDamage(player, contextMultiplier);
        return CardCastle.Entity.ItemManager.Instance != null
            ? CardCastle.Entity.ItemManager.Instance.ModifyCardDamage(player, this, null, damage)
            : damage;
    }

    public float CalculateDamage(PlayerController player, EnemyBase targetEnemy)
    {
        float damage = CalculateRawDamage(player, GetTargetContextMultiplier(player, targetEnemy), 0f, 0f);
        return CardCastle.Entity.ItemManager.Instance != null
            ? CardCastle.Entity.ItemManager.Instance.ModifyCardDamage(player, this, targetEnemy, damage)
            : damage;
    }

    public float CalculateDamage(
        PlayerController player,
        EnemyBase targetEnemy,
        float additionalPhysicalScaling,
        float additionalElementalScaling = 0f)
    {
        float damage = CalculateRawDamage(
            player,
            GetTargetContextMultiplier(player, targetEnemy),
            additionalPhysicalScaling,
            additionalElementalScaling);
        return CardCastle.Entity.ItemManager.Instance != null
            ? CardCastle.Entity.ItemManager.Instance.ModifyCardDamage(player, this, targetEnemy, damage)
            : damage;
    }

    private float CalculateRawDamage(PlayerController player, float contextMultiplier)
    {
        return CalculateRawDamage(player, contextMultiplier, 0f, 0f);
    }

    private float CalculateRawDamage(
        PlayerController player,
        float contextMultiplier,
        float additionalPhysicalScaling,
        float additionalElementalScaling)
    {
        float effectivePhysicalScaling = physicalScaling;
        float effectiveElementalScaling = elementalScaling;
        if (CardCastle.Entity.ItemManager.Instance != null)
        {
            CardCastle.Entity.ItemManager.Instance.ModifyCardDamageScaling(
                player,
                this,
                ref effectivePhysicalScaling,
                ref effectiveElementalScaling);
        }

        effectivePhysicalScaling += Mathf.Max(0f, additionalPhysicalScaling);
        effectiveElementalScaling += Mathf.Max(0f, additionalElementalScaling);

        float damage = baseDamage;
        if (player != null)
        {
            damage += PlayerStatFormulas.GetStatValue(player.PhysicalDamage) * effectivePhysicalScaling;
            damage += PlayerStatFormulas.GetStatValue(player.ElementalDamage) * effectiveElementalScaling;
            damage *= PlayerStatFormulas.CalculateDamageMultiplier(PlayerStatFormulas.GetStatValue(player.DamageBonus));
        }

        return Mathf.Max(1f, damage * Mathf.Max(0f, contextMultiplier));
    }

    public string BuildDamageSummary()
    {
        System.Text.StringBuilder builder = new System.Text.StringBuilder();
        if (baseDamage > 0f)
        {
            builder.Append($"{baseDamage:0.#} 基础");
        }

        AppendScaling(builder, physicalScaling, "物理");
        AppendScaling(builder, elementalScaling, "元素");

        return builder.Length > 0 ? builder.ToString() : "无伤害";
    }

    private static void AppendScaling(System.Text.StringBuilder builder, float scaling, string label)
    {
        if (Mathf.Approximately(scaling, 0f)) return;

        if (builder.Length > 0)
        {
            builder.Append(" + ");
        }

        builder.Append($"{scaling * 100f:0.#}% {label}");
    }

    private static float GetTargetContextMultiplier(PlayerController player, EnemyBase targetEnemy)
    {
        if (player == null || targetEnemy == null || targetEnemy.enemyData == null)
        {
            return 1f;
        }

        if (targetEnemy.enemyData.enemyType != EnemyType.Boss)
        {
            return 1f;
        }

        return Mathf.Max(0f, 1f + PlayerStatFormulas.GetStatValue(player.BossDamageBonus) / 100f);
    }
}
