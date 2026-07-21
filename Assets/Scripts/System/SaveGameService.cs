using System;
using System.IO;
using CardCastle.Entity;
using CardCastle.UI.PrepPhase;
using UnityEngine;

public static class SaveGameService
{
    private const string SaveFileName = "save.json";
    private static bool continueRequested;

    private static string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);

    public static bool HasSave()
    {
        return File.Exists(SavePath);
    }

    public static void RequestContinueGame()
    {
        continueRequested = true;
    }

    public static bool ConsumeContinueRequest()
    {
        bool requested = continueRequested;
        continueRequested = false;
        return requested;
    }

    public static SaveGameData Load()
    {
        if (!HasSave()) return null;

        try
        {
            string json = File.ReadAllText(SavePath);
            return JsonUtility.FromJson<SaveGameData>(json);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveGameService] Failed to load save: {ex.Message}");
            return null;
        }
    }

    public static void DeleteSave()
    {
        continueRequested = false;
        if (!HasSave()) return;

        try
        {
            File.Delete(SavePath);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveGameService] Failed to delete save: {ex.Message}");
        }
    }

    public static void EnsureCheckpointWritten()
    {
        if (HasSave()) return;

        WaveManager waveManager = WaveManager.Instance;
        SaveCheckpointType checkpointType = waveManager != null && waveManager.IsWaveRunning
            ? SaveCheckpointType.BattleStart
            : SaveCheckpointType.PrepPhase;
        int waveIndex = waveManager != null ? waveManager.currentWaveIndex : 0;
        SaveCurrentCheckpoint(checkpointType, waveIndex);
    }

    public static bool SaveCurrentCheckpoint(SaveCheckpointType checkpointType, int waveIndex)
    {
        SaveGameData data = CaptureCurrentGame(checkpointType, waveIndex);
        if (data == null) return false;

        try
        {
            string directory = Path.GetDirectoryName(SavePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SavePath, json);
            Debug.Log($"[SaveGameService] Saved {checkpointType} checkpoint at wave {waveIndex + 1}.");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[SaveGameService] Failed to write save: {ex.Message}");
            return false;
        }
    }

    private static SaveGameData CaptureCurrentGame(SaveCheckpointType checkpointType, int waveIndex)
    {
        SaveGameData data = new SaveGameData
        {
            checkpointType = checkpointType,
            waveIndex = Mathf.Max(0, waveIndex)
        };

        if (LevelManager.Instance != null)
        {
            data.level = LevelManager.Instance.CaptureSaveData();
        }

        PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
        if (player != null)
        {
            data.player = player.CaptureSaveData();
        }

        if (DeckManager.Instance != null)
        {
            data.deck = DeckManager.Instance.CaptureSaveData();
        }

        if (ItemManager.Instance != null)
        {
            data.items = ItemManager.Instance.CaptureSaveData();
        }

        ShopUIManager shop = UnityEngine.Object.FindObjectOfType<ShopUIManager>(true);
        if (shop != null)
        {
            data.shop = shop.CaptureSaveData();
        }

        RumorBoardUIManager rumorBoard = UnityEngine.Object.FindObjectOfType<RumorBoardUIManager>(true);
        if (rumorBoard != null)
        {
            data.rumors = rumorBoard.CaptureSaveData();
        }

        return data;
    }
}

public static class SaveAssetResolver
{
    public static CardDataSO ResolveCard(string cardID)
    {
        if (string.IsNullOrEmpty(cardID)) return null;

        CardDataSO[] cards = Resources.LoadAll<CardDataSO>("Card");
        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] != null && cards[i].cardID == cardID)
            {
                return cards[i];
            }
        }

        return null;
    }

    public static ItemDataSO ResolveItem(string itemID)
    {
        if (string.IsNullOrEmpty(itemID)) return null;

        ItemDataSO[] resourceItems = Resources.LoadAll<ItemDataSO>("Items");
        for (int i = 0; i < resourceItems.Length; i++)
        {
            if (resourceItems[i] != null && resourceItems[i].itemID == itemID)
            {
                return resourceItems[i];
            }
        }

        return GeneralItemCatalog.CreateItemByID(itemID);
    }
}
