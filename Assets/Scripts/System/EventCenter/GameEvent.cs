using UnityEngine;

#region 玩家事件
public struct PlayerDamageEvent
{
    public float damage;
}

public struct PlayerDiedEvent { }

public struct PlayerCharacterResourceChangedEvent
{
    public PlayerController player;
    public CharacterMechanicType characterMechanic;
    public int currentValue;
    public int maxValue;
}

public struct PlayerBattleResourcesInitializedEvent
{
    public PlayerController player;
}
#endregion

#region 卡牌与牌库事件
public struct DeckShuffledEvent
{
    public int cardsShuffled;
}

public struct DeckEmptyEvent { }

public struct CardSlotDrawnEvent
{
    public int slotIndex;
    public CardDataSO newCard;
}

public struct CardSlotFiredEvent
{
    public int slotIndex;
    public CardDataSO card;
}

public struct CardAddedToMasterDeckEvent
{
    public CardDataSO card;
}

public struct MasterDeckChangedEvent { }
#endregion

#region 敌人与战斗反馈事件
public struct EnemyDiedEvent
{
    public int expReward;
    public int coinReward;
    public Vector2 deathPos;
    public EnemyType enemyType;
}

public struct EnemyDamagedEvent
{
    public EnemyBase enemy;
    public float damage;
    public Vector2 hitPos;
}

public struct EnemySpawnedEvent
{
    public int count;
}
#endregion

#region 成长与资源事件
public struct ExpChangedEvent
{
    public int currentExp;
    public int expToNextLevel;
}

public struct LevelUpEvent
{
    public int newLevel;
    public int currentActionPoints;
}

public struct CoinChangedEvent
{
    public int currentCoins;
}

public struct APChangedEvent
{
    public int currentAP;
}

public struct ItemInventoryChangedEvent
{
    public CardCastle.Entity.ItemDataSO changedItem;
    public int ownedCount;
}

public struct PlayerStatsChangedEvent { }
#endregion

#region 流程流转事件
public struct WaveStartedEvent
{
    public int waveIndex;
    public int waveNumber;
    public float waveDuration;
}

public struct WaveEndedEvent { }

public struct StartNextWaveRequestedEvent { }
#endregion
