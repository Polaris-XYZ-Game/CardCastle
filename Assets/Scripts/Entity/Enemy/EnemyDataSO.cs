using UnityEngine;

public enum EnemyType
{
    Normal,
    Boss,
    Mimic
}

[CreateAssetMenu(fileName = "NewEnemy", menuName = "CardCastle/EnemyData")]
public class EnemyDataSO : ScriptableObject
{
    [Header("基础信息")]
    public string enemyName;
    public EnemyType enemyType = EnemyType.Normal;

    [Header("战斗属性")]
    public float maxHealth = 20f;
    public float moveSpeed = 3f;
    public float damage = 5f;
    public float attackCooldown = 0.5f; // 多久能对玩家造成一次伤害（防止一秒扣60次血）

    [Header("掉落奖励")]
    public int expReward = 1;
    public int coinReward = 0;
}
