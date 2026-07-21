using System.Collections;
using UnityEngine;

public class CardExecutor : EagerSingleton<CardExecutor>
{
    [Header("全局状态Buff")]
    public int nextCardPlayCount = 1;

    [Header("多重施法设置")]
    [Tooltip("如果一张卡牌被触发多次，每次触发之间的间隔时间")]
    public float multiCastInterval = 0.15f;

    private Camera mainCam;

    protected override void Awake()
    {
        base.Awake();
        mainCam = Camera.main;
    }

    public bool TryPlayCardFromSlot(CardDataSO cardData, PlayerController player)
    {
        int playCount = nextCardPlayCount;
        nextCardPlayCount = 1;

        Vector2 lockedMousePos = mainCam.ScreenToWorldPoint(Input.mousePosition);
        StartCoroutine(ExecuteCardRoutine(cardData, player, lockedMousePos, playCount));

        if (cardData.isSingleUse)
            DeckManager.Instance.MoveCardToExhaust(cardData);
        else
            DeckManager.Instance.MoveCardToDiscard(cardData);

        return true;
    }

    private IEnumerator ExecuteCardRoutine(CardDataSO cardData, PlayerController player, Vector2 targetPos, int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (player == null || player.currentHealth <= 0)
                yield break;

            Vector2 currentPos = player.transform.position;
            Vector2 currentDir = (targetPos - currentPos).normalized;
            cardData.PlayCard(player, targetPos, currentDir);

            if (i < count - 1)
            {
                yield return new WaitForSeconds(multiCastInterval);
            }
        }
    }
}
