using UnityEngine;
using CardCastle.Entity;

[RequireComponent(typeof(PoolItem), typeof(Collider2D))]
public class FruitPickup : MonoBehaviour, IPickupCollectible
{
    [SerializeField] private float attractSpeed = 10f;
    [SerializeField] private float collectDistance = 0.15f;
    [SerializeField] private Color candyTint = new Color(1f, 0.65f, 0.95f, 1f);

    private bool isAttracting = false;
    private bool isCandy = false;
    private int candyMaxHealthBonus = 1;
    private SpriteRenderer[] spriteRenderers;
    private Color[] baseColors;

    public bool IsCandy => isCandy;

    private void Awake()
    {
        CacheVisuals();
    }

    private void OnEnable()
    {
        CacheVisuals();
        ResetPickupMode();
        isAttracting = false;
        EventBus.Subscribe<WaveEndedEvent>(OnWaveEnded);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<WaveEndedEvent>(OnWaveEnded);
    }

    private void OnWaveEnded(WaveEndedEvent evt)
    {
        PoolManager.Instance.Despawn(gameObject);
    }

    private void Update()
    {
        PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
        if (player == null || player.IsDead) return;
        if (!isAttracting && player.IsFullHealth) return;

        float pickupRange = player.ActualPickupRange;
        Vector2 offset = (Vector2)player.transform.position - (Vector2)transform.position;
        if (!isAttracting && offset.sqrMagnitude <= pickupRange * pickupRange)
        {
            isAttracting = true;
        }

        if (isAttracting)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                player.transform.position,
                attractSpeed * Time.deltaTime
            );

            Vector2 remainingOffset = (Vector2)player.transform.position - (Vector2)transform.position;
            if (remainingOffset.sqrMagnitude <= collectDistance * collectDistance)
            {
                Collect(player);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
        if (player == null || player.IsDead) return;

        CollectForPlayer(player);
    }

    public void ConfigureAsCandy(int maxHealthBonus)
    {
        isCandy = true;
        candyMaxHealthBonus = Mathf.Max(1, maxHealthBonus);
        ApplyTint(candyTint);
    }

    public void CollectForPlayer(PlayerController player)
    {
        Collect(player);
    }

    private void Collect(PlayerController player)
    {
        if (isCandy)
        {
            if (ItemManager.Instance != null)
            {
                ItemManager.Instance.ApplyPermanentStatModifier(player, new ItemStatModifier
                {
                    statType = PlayerStatType.MaxHealth,
                    modifierType = StatModifierType.Flat,
                    value = candyMaxHealthBonus
                });
                EventBus.Publish(new PlayerStatsChangedEvent());
            }
        }
        else
        {
            player.Heal(player.FruitRecoveryAmount);
        }

        PoolManager.Instance.Despawn(gameObject);
    }

    private void ResetPickupMode()
    {
        isCandy = false;
        candyMaxHealthBonus = 1;
        RestoreBaseColors();
    }

    private void CacheVisuals()
    {
        if (spriteRenderers != null) return;

        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
        baseColors = new Color[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            baseColors[i] = spriteRenderers[i] != null ? spriteRenderers[i].color : Color.white;
        }
    }

    private void ApplyTint(Color color)
    {
        if (spriteRenderers == null) return;

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
            {
                spriteRenderers[i].color = color;
            }
        }
    }

    private void RestoreBaseColors()
    {
        if (spriteRenderers == null || baseColors == null) return;

        for (int i = 0; i < spriteRenderers.Length && i < baseColors.Length; i++)
        {
            if (spriteRenderers[i] != null)
            {
                spriteRenderers[i].color = baseColors[i];
            }
        }
    }
}
