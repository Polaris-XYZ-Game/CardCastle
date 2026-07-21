using UnityEngine;

[RequireComponent(typeof(PoolItem), typeof(Collider2D))]
public class CoinPickup : MonoBehaviour, IPickupCollectible
{
    public int coinValue = 1;
    [SerializeField] private float attractSpeed = 10f;
    [SerializeField] private float collectDistance = 0.15f;

    private Vector3 baseScale;
    private bool hasCachedBaseScale = false;
    private bool isAttracting = false;

    private void Awake()
    {
        CacheBaseScale();
    }

    private void OnEnable()
    {
        CacheBaseScale();
        isAttracting = false;
        EventBus.Subscribe<WaveEndedEvent>(OnWaveEnded);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<WaveEndedEvent>(OnWaveEnded);
    }

    private void OnWaveEnded(WaveEndedEvent evt)
    {
        PoolManager.Instance.Despawn(this.gameObject);
    }

    private void Update()
    {
        PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
        if (player == null || player.IsDead) return;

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
                CollectForPlayer(player);
            }
        }
    }

    public void Configure(int value, float minScale, float maxScale, int maxValueForScale)
    {
        CacheBaseScale();

        coinValue = Mathf.Max(1, value);

        float normalized = maxValueForScale <= 1
            ? 1f
            : Mathf.Clamp01((coinValue - 1f) / (maxValueForScale - 1f));
        float scaleMultiplier = Mathf.Lerp(minScale, maxScale, normalized);

        transform.localScale = baseScale * scaleMultiplier;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            CollectForPlayer(player);
        }
    }

    public void CollectForPlayer(PlayerController player)
    {
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.AddCoin(coinValue);
        }

        GameAudioManager.PlayCoinPickupSound();
        PoolManager.Instance.Despawn(this.gameObject);
    }

    private void CacheBaseScale()
    {
        if (hasCachedBaseScale) return;

        baseScale = transform.localScale;
        hasCachedBaseScale = true;
    }
}
