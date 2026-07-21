using UnityEngine;
using UnityEngine.Serialization;

public enum CharacterMechanicType
{
    None,
    ArmMaster
}

[CreateAssetMenu(fileName = "NewCharacter", menuName = "CardCastle/CharacterData")]
public class CharacterDataSO : ScriptableObject
{
    [Header("基础信息")]
    public string characterName;
    public string description;
    public GameObject playerPrefab;

    [Header("角色专属机制")]
    public CharacterMechanicType characterMechanic = CharacterMechanicType.None;
    public string exclusiveStatName;
    public Sprite exclusiveStatIcon;
    public Sprite exclusiveResourceIcon;
    public float exclusiveStatBaseValue = 0f;
    [TextArea]
    public string talentDescription;

    [Header("生存属性基础值")]
    public float maxHealth = 100f;
    public float healthRegen = 1f;
    public float defense = 5f;
    public float evasion = 0.05f;
    public float moveSpeed = 5f;

    [Header("战斗属性基础值")]
    public float physicalDamage = 0f;
    [FormerlySerializedAs("magicDamage")]
    public float elementalDamage = 0f;
    public float spiritDamage = 0f;
    [Tooltip("百分比伤害加成。0.2 表示最终伤害 +20%。")]
    public float damageBonus = 0f;
    public float flowRate = 1f;
    public float luck = 1f;

    [Header("次要属性基础值")]
    public float experienceGain = 0f;
    public float itemPrice = 0f;
    public float refreshPrice = 0f;
    public float pickupRange = 2f;
    public float enemyDamage = 0f;
    public float enemyHealth = 0f;
    public float enemySpeed = 0f;
    public float enemyCount = 0f;
    public float bossDamageBonus = 0f;
    public float fruitRecovery = 3f;
    public float mimicActivity = 0f;
}
