using System;
using System.Collections.Generic;

public enum SaveCheckpointType
{
    BattleStart,
    PrepPhase
}

[Serializable]
public sealed class SaveGameData
{
    public int version = 1;
    public SaveCheckpointType checkpointType;
    public int waveIndex;
    public LevelSaveData level = new LevelSaveData();
    public PlayerSaveData player = new PlayerSaveData();
    public DeckSaveData deck = new DeckSaveData();
    public ItemInventorySaveData items = new ItemInventorySaveData();
    public ShopSaveData shop = new ShopSaveData();
    public RumorBoardSaveData rumors = new RumorBoardSaveData();
}

[Serializable]
public sealed class LevelSaveData
{
    public int currentLevel;
    public int currentExp;
    public int actionPoints;
    public int currentCoins;
}

[Serializable]
public sealed class PlayerSaveData
{
    public float currentHealth;
}

[Serializable]
public sealed class DeckSaveData
{
    public List<string> masterDeckCardIDs = new List<string>();
}

[Serializable]
public sealed class ItemInventorySaveData
{
    public List<ItemStackSaveData> ownedItems = new List<ItemStackSaveData>();
    public List<ItemStatModifierSaveData> effectPermanentModifiers = new List<ItemStatModifierSaveData>();
}

[Serializable]
public sealed class ItemStackSaveData
{
    public string itemID;
    public int count;
}

[Serializable]
public sealed class ItemStatModifierSaveData
{
    public int statType;
    public int modifierType;
    public float value;
}

[Serializable]
public sealed class ShopSaveData
{
    public int currentShopLayer;
    public int currentRefreshBaseCost;
    public int paidRefreshCount;
    public List<ShopOfferSaveData> offers = new List<ShopOfferSaveData>();
}

[Serializable]
public sealed class ShopOfferSaveData
{
    public string itemID;
    public int cost;
    public bool isLocked;
    public bool isSoldOut;
}

[Serializable]
public sealed class RumorBoardSaveData
{
    public List<RumorEventSaveData> activeEvents = new List<RumorEventSaveData>();
    public List<string> triggeredFixedEventIDs = new List<string>();
}

[Serializable]
public sealed class RumorEventSaveData
{
    public string eventID;
    public int remainingLayers;
}
