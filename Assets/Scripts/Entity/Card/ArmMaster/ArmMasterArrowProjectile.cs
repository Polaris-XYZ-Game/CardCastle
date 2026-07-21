using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PoolItem), typeof(Collider2D), typeof(Rigidbody2D))]
public class ArmMasterArrowProjectile : MonoBehaviour
{
    private enum ArrowProjectileMode
    {
        Linear,
        Impact
    }

    private readonly HashSet<EnemyBase> localHitEnemies = new HashSet<EnemyBase>();
    private readonly List<EnemyBase> radiusEnemyBuffer = new List<EnemyBase>();
    private const float ImpactRangeLineWidth = 0.08f;
    private const float ImpactRangeFlashSpeed = 9f;
    private const int ImpactRangeSegments = 72;
    private static Material rangeIndicatorMaterial;

    private ArrowProjectileMode mode;
    private Vector2 moveDirection = Vector2.up;
    private Vector2 impactPosition;
    private float speed;
    private float lifetime;
    private float livedTime;
    private int remainingPierce;
    private float impactRadius;
    private float additionalPhysicalScaling;
    private bool impactDealsDamage;
    private PlayerController owner;
    private CardDataSO sourceCard;
    private HashSet<EnemyBase> sharedHitEnemies;
    private GameObject impactRangeObject;
    private LineRenderer impactRangeRenderer;
    private Rigidbody2D rb;
    private Collider2D hitCollider;
    private bool isInitialized;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        hitCollider = GetComponent<Collider2D>();

        if (rb != null)
        {
            rb.gravityScale = 0f;
        }

        if (hitCollider != null)
        {
            hitCollider.isTrigger = true;
        }
    }

    private void OnEnable()
    {
        livedTime = 0f;
        localHitEnemies.Clear();
    }

    public void InitializeLinear(
        Vector2 direction,
        PlayerController damageOwner,
        CardDataSO card,
        float bonusPhysicalScaling,
        int pierceCount,
        float moveSpeed,
        float maxLifetime,
        HashSet<EnemyBase> sharedHits)
    {
        mode = ArrowProjectileMode.Linear;
        moveDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
        owner = damageOwner;
        sourceCard = card;
        additionalPhysicalScaling = Mathf.Max(0f, bonusPhysicalScaling);
        remainingPierce = Mathf.Max(1, pierceCount);
        speed = Mathf.Max(0.01f, moveSpeed);
        lifetime = Mathf.Max(0.1f, maxLifetime);
        impactRadius = 0f;
        sharedHitEnemies = sharedHits;
        livedTime = 0f;
        localHitEnemies.Clear();
        isInitialized = true;

        transform.up = moveDirection;
        if (rb != null)
        {
            rb.velocity = moveDirection * speed;
        }
    }

    public void InitializeImpact(
        Vector2 targetPosition,
        PlayerController damageOwner,
        CardDataSO card,
        float bonusPhysicalScaling,
        float radius,
        float moveSpeed,
        float maxLifetime,
        HashSet<EnemyBase> sharedHits,
        bool dealsDamage = true)
    {
        mode = ArrowProjectileMode.Impact;
        impactPosition = targetPosition;
        owner = damageOwner;
        sourceCard = card;
        additionalPhysicalScaling = Mathf.Max(0f, bonusPhysicalScaling);
        remainingPierce = 1;
        impactRadius = Mathf.Max(0.01f, radius);
        impactDealsDamage = dealsDamage;
        speed = Mathf.Max(0.01f, moveSpeed);
        lifetime = Mathf.Max(0.1f, maxLifetime);
        sharedHitEnemies = sharedHits;
        livedTime = 0f;
        localHitEnemies.Clear();
        isInitialized = true;
        CreateImpactRangeIndicator(dealsDamage && radius > 0.01f);

        moveDirection = (impactPosition - (Vector2)transform.position).normalized;
        if (moveDirection.sqrMagnitude <= 0.0001f)
        {
            moveDirection = Vector2.down;
        }

        transform.up = moveDirection;
        if (rb != null)
        {
            rb.velocity = moveDirection * speed;
        }
    }

    private void Update()
    {
        if (!isInitialized) return;

        livedTime += Time.deltaTime;
        if (livedTime >= lifetime)
        {
            ReturnToPool();
            return;
        }

        if (mode == ArrowProjectileMode.Impact)
        {
            UpdateImpactRangeIndicator();
            MoveTowardImpact();
            return;
        }

        if (rb == null)
        {
            transform.position += (Vector3)(moveDirection * speed * Time.deltaTime);
        }
        else
        {
            rb.velocity = moveDirection * speed;
        }
    }

    private void MoveTowardImpact()
    {
        Vector2 current = transform.position;
        Vector2 next = Vector2.MoveTowards(current, impactPosition, speed * Time.deltaTime);
        transform.position = next;

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
        }

        if ((next - impactPosition).sqrMagnitude > 0.001f) return;

        if (impactDealsDamage)
        {
            DamageEnemiesInRadius();
        }

        ClearImpactRangeIndicator();
        ReturnToPool();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isInitialized || mode != ArrowProjectileMode.Linear) return;

        EnemyBase enemy = other.GetComponent<EnemyBase>();
        if (enemy == null)
        {
            enemy = other.GetComponentInParent<EnemyBase>();
        }

        if (!CanDamageEnemy(enemy)) return;

        DamageEnemy(enemy);
        remainingPierce--;
        if (remainingPierce <= 0)
        {
            ReturnToPool();
        }
    }

    private void DamageEnemiesInRadius()
    {
        if (EnemyManager.Instance == null) return;

        float radiusSqr = impactRadius * impactRadius;
        radiusEnemyBuffer.Clear();
        radiusEnemyBuffer.AddRange(EnemyManager.Instance.GetAllEnemies());

        for (int i = 0; i < radiusEnemyBuffer.Count; i++)
        {
            EnemyBase enemy = radiusEnemyBuffer[i];
            if (!CanDamageEnemy(enemy)) continue;
            if (((Vector2)enemy.transform.position - impactPosition).sqrMagnitude > radiusSqr) continue;

            DamageEnemy(enemy);
        }

        radiusEnemyBuffer.Clear();
    }

    private bool CanDamageEnemy(EnemyBase enemy)
    {
        if (enemy == null || !enemy.gameObject.activeInHierarchy) return false;
        if (localHitEnemies.Contains(enemy)) return false;
        if (sharedHitEnemies != null && sharedHitEnemies.Contains(enemy)) return false;

        return true;
    }

    private void DamageEnemy(EnemyBase enemy)
    {
        localHitEnemies.Add(enemy);
        sharedHitEnemies?.Add(enemy);

        float damage = sourceCard != null
            ? sourceCard.CalculateDamage(owner, enemy, additionalPhysicalScaling)
            : 1f;
        enemy.TakeDamage(damage);
    }

    private void OnDisable()
    {
        ClearImpactRangeIndicator();

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
        }

        isInitialized = false;
        owner = null;
        sourceCard = null;
        sharedHitEnemies = null;
        impactDealsDamage = false;
        localHitEnemies.Clear();
        radiusEnemyBuffer.Clear();
    }

    private void CreateImpactRangeIndicator(bool visible)
    {
        ClearImpactRangeIndicator();
        if (!visible) return;

        impactRangeObject = new GameObject($"{name}_ImpactRange");
        impactRangeObject.transform.position = impactPosition;

        impactRangeRenderer = impactRangeObject.AddComponent<LineRenderer>();
        impactRangeRenderer.useWorldSpace = false;
        impactRangeRenderer.loop = true;
        impactRangeRenderer.positionCount = Mathf.Max(12, ImpactRangeSegments);
        impactRangeRenderer.widthMultiplier = ImpactRangeLineWidth;
        impactRangeRenderer.material = GetRangeIndicatorMaterial();
        impactRangeRenderer.sortingOrder = 20;

        int segmentCount = impactRangeRenderer.positionCount;
        for (int i = 0; i < segmentCount; i++)
        {
            float angle = i / (float)segmentCount * Mathf.PI * 2f;
            impactRangeRenderer.SetPosition(i, new Vector3(
                Mathf.Cos(angle) * impactRadius,
                Mathf.Sin(angle) * impactRadius,
                0f
            ));
        }

        UpdateImpactRangeIndicator();
    }

    private void UpdateImpactRangeIndicator()
    {
        if (impactRangeObject == null || impactRangeRenderer == null) return;

        impactRangeObject.transform.position = impactPosition;

        float flash = 0.35f + Mathf.Abs(Mathf.Sin(livedTime * ImpactRangeFlashSpeed)) * 0.65f;
        Color color = new Color(0.08f, 0.48f, 1f, flash);
        impactRangeRenderer.startColor = color;
        impactRangeRenderer.endColor = color;
    }

    private void ClearImpactRangeIndicator()
    {
        if (impactRangeObject == null) return;

        Destroy(impactRangeObject);
        impactRangeObject = null;
        impactRangeRenderer = null;
    }

    private static Material GetRangeIndicatorMaterial()
    {
        if (rangeIndicatorMaterial != null) return rangeIndicatorMaterial;

        Shader shader = Shader.Find("Sprites/Default");
        rangeIndicatorMaterial = shader != null ? new Material(shader) : null;
        return rangeIndicatorMaterial;
    }

    private void ReturnToPool()
    {
        isInitialized = false;

        if (PoolManager.Instance != null)
        {
            PoolManager.Instance.Despawn(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}
