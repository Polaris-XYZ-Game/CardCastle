using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class DeckManager : EagerSingleton<DeckManager>
{
    [Header("Master Deck")]
    [FormerlySerializedAs("masterReserveDeck")]
    public List<CardDataSO> masterDeck = new List<CardDataSO>();

    [Header("Recruit Pool")]
    [FormerlySerializedAs("reserveRecruitPool")]
    public List<CardDataSO> recruitPool = new List<CardDataSO>();

    private readonly List<CardDataSO> drawPile = new List<CardDataSO>();
    private readonly List<CardDataSO> discardPile = new List<CardDataSO>();
    private readonly List<CardDataSO> exhaustPile = new List<CardDataSO>();

    public int DrawPileCount => drawPile.Count;
    public int DiscardPileCount => discardPile.Count;
    public int ExhaustPileCount => exhaustPile.Count;

    public void InitializeBattleDeck()
    {
        if (masterDeck.Count == 0)
        {
            Debug.LogWarning("[DeckManager] Card deck is empty.");
        }

        drawPile.Clear();
        discardPile.Clear();
        exhaustPile.Clear();

        drawPile.AddRange(masterDeck);
        drawPile.Shuffle();

        Debug.Log($"[DeckManager] Battle deck initialized. Cards={drawPile.Count}");
    }

    public DeckSaveData CaptureSaveData()
    {
        DeckSaveData data = new DeckSaveData();
        for (int i = 0; i < masterDeck.Count; i++)
        {
            CardDataSO card = masterDeck[i];
            if (card == null || string.IsNullOrEmpty(card.cardID)) continue;

            data.masterDeckCardIDs.Add(card.cardID);
        }

        return data;
    }

    public void RestoreSaveData(DeckSaveData data)
    {
        if (data == null) return;

        masterDeck.Clear();
        drawPile.Clear();
        discardPile.Clear();
        exhaustPile.Clear();

        for (int i = 0; i < data.masterDeckCardIDs.Count; i++)
        {
            CardDataSO card = SaveAssetResolver.ResolveCard(data.masterDeckCardIDs[i]);
            if (card != null)
            {
                masterDeck.Add(card);
            }
            else
            {
                Debug.LogWarning($"[DeckManager] Could not resolve saved card ID: {data.masterDeckCardIDs[i]}");
            }
        }

        PublishDeckChanged();
    }

    public CardDataSO DrawCard()
    {
        if (drawPile.Count == 0)
        {
            if (discardPile.Count > 0)
            {
                ShuffleDiscardIntoDraw();
            }
            else
            {
                Debug.LogWarning("[DeckManager] Draw pile and discard pile are both empty.");
                EventBus.Publish(new DeckEmptyEvent());
                return null;
            }
        }

        int topIndex = drawPile.Count - 1;
        CardDataSO drawnCard = drawPile[topIndex];
        drawPile.RemoveAt(topIndex);
        return drawnCard;
    }

    public void MoveCardToDiscard(CardDataSO card)
    {
        if (card != null)
        {
            discardPile.Add(card);
        }
    }

    public void MoveCardToExhaust(CardDataSO card)
    {
        if (card == null) return;

        exhaustPile.Add(card);
        Debug.Log($"[DeckManager] Exhausted card: {card.cardName}");
    }

    public void AddCardToMasterDeck(CardDataSO newCard)
    {
        if (newCard == null) return;

        masterDeck.Add(newCard);
        Debug.Log($"[DeckManager] Added card: {newCard.cardName}");
        EventBus.Publish(new CardAddedToMasterDeckEvent { card = newCard });
        PublishDeckChanged();
    }

    public void RemoveCardFromMasterDeck(CardDataSO cardToRemove)
    {
        if (cardToRemove == null) return;

        if (!masterDeck.Remove(cardToRemove))
        {
            return;
        }

        PublishDeckChanged();
    }

    public void UpgradeCardInMasterDeck(CardDataSO oldCard)
    {
        if (oldCard == null || oldCard.upgradedCard == null) return;

        int index = masterDeck.IndexOf(oldCard);
        if (index < 0)
        {
            return;
        }

        masterDeck[index] = oldCard.upgradedCard;
        Debug.Log($"[DeckManager] Upgraded card: {oldCard.cardName} -> {oldCard.upgradedCard.cardName}");
        PublishDeckChanged();
    }

    public List<CardDataSO> GetMasterDeck()
    {
        return masterDeck;
    }

    public CardDataSO GetCardAt(int index)
    {
        return index >= 0 && index < masterDeck.Count ? masterDeck[index] : null;
    }

    public bool CanUpgradeCardAtIndex(int index)
    {
        CardDataSO card = GetCardAt(index);
        return card != null && card.upgradedCard != null;
    }

    public bool UpgradeCardAtIndex(int index)
    {
        if (index < 0 || index >= masterDeck.Count) return false;

        CardDataSO oldCard = masterDeck[index];
        if (oldCard == null || oldCard.upgradedCard == null) return false;

        masterDeck[index] = oldCard.upgradedCard;
        Debug.Log($"[DeckManager] Upgraded card: {oldCard.cardName} -> {oldCard.upgradedCard.cardName}");
        PublishDeckChanged();
        return true;
    }

    public bool RemoveCardAtIndex(int index)
    {
        if (index < 0 || index >= masterDeck.Count) return false;

        CardDataSO removedCard = masterDeck[index];
        masterDeck.RemoveAt(index);

        Debug.Log($"[DeckManager] Removed card: {removedCard.cardName}");
        PublishDeckChanged();
        return true;
    }

    public List<CardDataSO> GenerateRecruitOptions(int count)
    {
        List<CardDataSO> sourcePool = new List<CardDataSO>();
        List<float> weights = new List<float>();
        float totalWeight = 0f;
        float playerLuck = GetPlayerLuck();

        for (int i = 0; i < recruitPool.Count; i++)
        {
            CardDataSO card = recruitPool[i];
            if (card == null) continue;

            float weight = LuckFormula.ApplyLuckToCardRarityWeight(1f, card.rarity, playerLuck);
            if (weight <= 0f) continue;

            sourcePool.Add(card);
            weights.Add(weight);
            totalWeight += weight;
        }

        if (sourcePool.Count == 0)
        {
            Debug.LogWarning("[DeckManager] Recruit pool is empty.");
            return new List<CardDataSO>();
        }

        List<CardDataSO> result = new List<CardDataSO>();
        for (int i = 0; i < count; i++)
        {
            result.Add(PickWeightedCard(sourcePool, weights, totalWeight));
        }

        return result;
    }

    private static CardDataSO PickWeightedCard(List<CardDataSO> cards, List<float> weights, float totalWeight)
    {
        float roll = Random.Range(0f, totalWeight);
        float current = 0f;

        for (int i = 0; i < cards.Count; i++)
        {
            current += weights[i];
            if (roll <= current)
            {
                return cards[i];
            }
        }

        return cards[cards.Count - 1];
    }

    private static float GetPlayerLuck()
    {
        PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
        return PlayerStatFormulas.GetStatValue(player != null ? player.Luck : null);
    }

    private void ShuffleDiscardIntoDraw()
    {
        drawPile.AddRange(discardPile);
        int shuffledCount = discardPile.Count;
        discardPile.Clear();
        drawPile.Shuffle();

        Debug.Log($"[DeckManager] Shuffled {shuffledCount} cards back into the draw pile.");
        EventBus.Publish(new DeckShuffledEvent { cardsShuffled = shuffledCount });
    }

    private void PublishDeckChanged()
    {
        EventBus.Publish(new MasterDeckChangedEvent());
    }
}
