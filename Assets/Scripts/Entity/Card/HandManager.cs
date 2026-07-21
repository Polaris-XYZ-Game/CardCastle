using UnityEngine;
using UnityEngine.Serialization;

[System.Serializable]
public class HandCardSlot
{
    public CardDataSO cardData;
    public bool isEmpty = true;
    public float drawTimer = 0f;
    public float releaseTimer = 0f;
    public bool isWaitingToFire = false;
}

public class HandManager : EagerSingleton<HandManager>
{
    [Header("Card Slots")]
    [FormerlySerializedAs("reserveSlotCount")]
    public int cardSlotCount = 4;

    [Tooltip("Draw cooldown at 100% flow rate.")]
    public float baseDrawCooldown = 2.0f;

    [Header("Runtime Debug")]
    [FormerlySerializedAs("reserveSlots")]
    public HandCardSlot[] cardSlots;

    private PlayerController player;

    protected override void Awake()
    {
        base.Awake();
        InitSlots();
    }

    private void Start()
    {
        player = PlayerManager.Instance.player;
    }

    public void InitializeHand()
    {
        for (int i = 0; i < cardSlotCount; i++)
        {
            ResetCardSlot(cardSlots[i]);
        }

        Debug.Log($"[HandManager] Hand initialized. CardSlots={cardSlotCount}");
    }

    private void Update()
    {
        if (player == null || player.currentHealth <= 0) return;
        if (WaveManager.Instance == null || !WaveManager.Instance.IsWaveRunning) return;

        ProcessCardSlots();
    }

    private void InitSlots()
    {
        cardSlots = new HandCardSlot[cardSlotCount];
        for (int i = 0; i < cardSlotCount; i++)
        {
            cardSlots[i] = new HandCardSlot();
        }
    }

    private void ProcessCardSlots()
    {
        float drawCooldown = PlayerStatFormulas.CalculateDrawCooldown(
            baseDrawCooldown,
            PlayerStatFormulas.GetStatValue(player.FlowRate)
        );

        for (int i = 0; i < cardSlotCount; i++)
        {
            HandCardSlot slot = cardSlots[i];

            if (slot.isEmpty && !slot.isWaitingToFire)
            {
                slot.drawTimer += Time.deltaTime;
                if (slot.drawTimer >= drawCooldown)
                {
                    DrawCardForSlot(i);
                }
            }
            else if (slot.isWaitingToFire)
            {
                if (slot.cardData == null)
                {
                    ResetCardSlot(slot);
                    continue;
                }

                slot.releaseTimer += Time.deltaTime;
                if (slot.releaseTimer >= slot.cardData.autoReleaseDelay)
                {
                    AutoFireCardSlot(i);
                }
            }
        }
    }

    private void DrawCardForSlot(int index)
    {
        CardDataSO card = DeckManager.Instance.DrawCard();
        if (card != null)
        {
            HandCardSlot slot = cardSlots[index];
            slot.cardData = card;
            slot.isEmpty = false;
            slot.isWaitingToFire = true;
            slot.drawTimer = 0f;
            slot.releaseTimer = 0f;

            EventBus.Publish(new CardSlotDrawnEvent { slotIndex = index, newCard = card });
        }
        else
        {
            cardSlots[index].drawTimer = baseDrawCooldown;
        }
    }

    private void AutoFireCardSlot(int index)
    {
        HandCardSlot slot = cardSlots[index];
        CardDataSO card = slot.cardData;
        if (card == null)
        {
            ResetCardSlot(slot);
            return;
        }

        ResolveCardTarget(card, out Vector2 targetPos, out Vector2 targetDir);
        card.PlayCard(player, targetPos, targetDir);

        if (card.isSingleUse)
        {
            DeckManager.Instance.MoveCardToExhaust(card);
        }
        else
        {
            DeckManager.Instance.MoveCardToDiscard(card);
        }

        ResetCardSlot(slot);
        EventBus.Publish(new CardSlotFiredEvent { slotIndex = index, card = card });
    }

    public float GetCardSlotProgress(int index)
    {
        if (index < 0 || index >= cardSlotCount) return 0f;

        HandCardSlot slot = cardSlots[index];
        if (slot.isWaitingToFire && slot.cardData != null)
        {
            return Mathf.Clamp01(slot.releaseTimer / Mathf.Max(0.01f, slot.cardData.autoReleaseDelay));
        }

        float drawCooldown = player != null
            ? PlayerStatFormulas.CalculateDrawCooldown(baseDrawCooldown, PlayerStatFormulas.GetStatValue(player.FlowRate))
            : baseDrawCooldown;
        return Mathf.Clamp01(slot.drawTimer / Mathf.Max(0.01f, drawCooldown));
    }

    public int FireWaitingCards()
    {
        if (player == null || player.currentHealth <= 0) return 0;
        if (cardSlots == null) return 0;

        int firedCount = 0;
        for (int i = 0; i < cardSlots.Length; i++)
        {
            HandCardSlot slot = cardSlots[i];
            if (slot == null || !slot.isWaitingToFire || slot.cardData == null)
            {
                continue;
            }

            AutoFireCardSlot(i);
            firedCount++;
        }

        return firedCount;
    }

    private void ResolveCardTarget(CardDataSO card, out Vector2 targetPos, out Vector2 targetDir)
    {
        targetPos = player.transform.position;
        targetDir = player.transform.right;

        switch (card.targetType)
        {
            case TargetType.Directional:
                return;
            case TargetType.NearestEnemy:
                targetPos = FindNearestEnemyPos();
                if (targetPos != (Vector2)player.transform.position)
                {
                    targetDir = (targetPos - (Vector2)player.transform.position).normalized;
                }
                return;
            case TargetType.RandomPosition:
                float angle = Random.Range(0f, Mathf.PI * 2f);
                targetDir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                targetPos = MapBounds.ClampToMap((Vector2)player.transform.position + targetDir * 5f);
                return;
            case TargetType.Self:
            case TargetType.None:
            default:
                return;
        }
    }

    private Vector2 FindNearestEnemyPos()
    {
        Vector2 playerPos = player.transform.position;
        Vector2 nearest = playerPos;
        float nearestDist = float.MaxValue;

        if (EnemyManager.Instance != null)
        {
            foreach (EnemyBase enemy in EnemyManager.Instance.GetAllEnemies())
            {
                if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;

                float dist = ((Vector2)enemy.transform.position - playerPos).sqrMagnitude;
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = enemy.transform.position;
                }
            }
        }

        return nearest;
    }

    private static void ResetCardSlot(HandCardSlot slot)
    {
        slot.cardData = null;
        slot.isEmpty = true;
        slot.drawTimer = 0f;
        slot.releaseTimer = 0f;
        slot.isWaitingToFire = false;
    }
}
