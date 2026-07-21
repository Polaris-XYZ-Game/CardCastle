using System.Collections.Generic;
using UnityEngine;

public enum SwordAreaShape
{
    Line,
    Sector,
    Circle
}

[RequireComponent(typeof(PoolItem), typeof(Collider2D), typeof(Rigidbody2D))]
public class ArmMasterSwordEffect : MonoBehaviour
{
    private enum SwordEffectMode
    {
        Area,
        Orbit,
        Spirit,
        FlyingLine
    }

    private readonly HashSet<EnemyBase> hitEnemies = new HashSet<EnemyBase>();
    private readonly Dictionary<EnemyBase, float> hitCooldowns = new Dictionary<EnemyBase, float>();
    private readonly List<EnemyBase> enemyBuffer = new List<EnemyBase>();
    private readonly Collider2D[] overlapColliderBuffer = new Collider2D[64];
    private const float FlyingLineWarningWidth = 0.08f;
    private const float FlyingLineWarningFlashSpeed = 14f;
    private static Material warningLineMaterial;

    private enum SpiritState
    {
        Idle,
        Attacking,
        Returning
    }

    private SwordEffectMode mode;
    private SwordAreaShape areaShape;
    private PlayerController owner;
    private CardDataSO sourceCard;
    private Vector2 origin;
    private Vector2 direction = Vector2.right;
    private float additionalPhysicalScaling;
    private float previewDuration;
    private float activeDuration;
    private float elapsed;
    private float range;
    private float width;
    private float arcAngle;
    private float spinSpeed;
    private float hitInterval;
    private float nextHitTime;
    private float orbitAngle;
    private float searchRadius;
    private float flyingSpeed;
    private float flyingDistance;
    private float spiritMoveSpeed;
    private bool knockback;
    private bool areaDamageApplied;
    private bool initialized;
    private SpiritState spiritState;
    private EnemyBase spiritTarget;
    private GameObject warningLineObject;
    private LineRenderer warningLineRenderer;
    private Vector3 baseScale;
    private SpriteRenderer[] spriteRenderers;
    private Rigidbody2D rb;
    private Collider2D hitCollider;

    private void Awake()
    {
        baseScale = transform.localScale;
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        rb = GetComponent<Rigidbody2D>();
        hitCollider = GetComponent<Collider2D>();

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        if (hitCollider != null)
        {
            hitCollider.isTrigger = true;
        }
    }

    private void OnEnable()
    {
        elapsed = 0f;
        nextHitTime = 0f;
        areaDamageApplied = false;
        hitEnemies.Clear();
        hitCooldowns.Clear();
        SetVisualAlpha(1f);
    }

    public void InitializeArea(
        SwordAreaShape shape,
        PlayerController damageOwner,
        CardDataSO card,
        Vector2 areaOrigin,
        Vector2 areaDirection,
        float bonusPhysicalScaling,
        float previewSeconds,
        float activeSeconds,
        float areaRange,
        float areaWidth,
        float areaArcAngle,
        bool applyKnockback)
    {
        mode = SwordEffectMode.Area;
        areaShape = shape;
        owner = damageOwner;
        sourceCard = card;
        origin = areaOrigin;
        direction = NormalizeOrRight(areaDirection);
        additionalPhysicalScaling = Mathf.Max(0f, bonusPhysicalScaling);
        previewDuration = Mathf.Max(0f, previewSeconds);
        activeDuration = Mathf.Max(0.01f, activeSeconds);
        range = Mathf.Max(0.1f, areaRange);
        width = Mathf.Max(0.05f, areaWidth);
        arcAngle = Mathf.Clamp(areaArcAngle, 1f, 360f);
        knockback = applyKnockback;
        spiritTarget = null;
        initialized = true;

        ConfigureAreaVisual();
        SetVisualAlpha(previewDuration > 0f ? 0.38f : 1f);
    }

    public void InitializeOrbit(
        PlayerController damageOwner,
        CardDataSO card,
        float bonusPhysicalScaling,
        float duration,
        float radius,
        float hitRadius,
        float degreesPerSecond,
        int index,
        int count,
        float damageInterval,
        bool applyKnockback = false)
    {
        mode = SwordEffectMode.Orbit;
        owner = damageOwner;
        sourceCard = card;
        additionalPhysicalScaling = Mathf.Max(0f, bonusPhysicalScaling);
        activeDuration = Mathf.Max(0.1f, duration);
        range = Mathf.Max(0.1f, radius);
        width = Mathf.Max(0.05f, hitRadius);
        spinSpeed = degreesPerSecond;
        hitInterval = Mathf.Max(0.05f, damageInterval);
        orbitAngle = count > 0 ? 360f * index / count : 0f;
        knockback = applyKnockback;
        spiritTarget = null;
        initialized = true;

        transform.localScale = baseScale;
        SetVisualAlpha(1f);
        UpdateOrbitPosition(0f);
    }

    public void InitializeSpirit(
        PlayerController damageOwner,
        CardDataSO card,
        float bonusPhysicalScaling,
        float duration,
        float previewSeconds,
        float attackSearchRadius,
        float hitRadius,
        float damageInterval,
        float moveSpeed)
    {
        mode = SwordEffectMode.Spirit;
        owner = damageOwner;
        sourceCard = card;
        additionalPhysicalScaling = Mathf.Max(0f, bonusPhysicalScaling);
        activeDuration = Mathf.Max(0.1f, duration);
        previewDuration = Mathf.Max(0f, previewSeconds);
        searchRadius = Mathf.Max(0.1f, attackSearchRadius);
        width = Mathf.Max(0.05f, hitRadius);
        hitInterval = Mathf.Max(0.05f, damageInterval);
        spiritMoveSpeed = Mathf.Max(0.1f, moveSpeed);
        nextHitTime = previewDuration;
        knockback = false;
        spiritState = SpiritState.Idle;
        spiritTarget = null;
        initialized = true;

        transform.localScale = baseScale;
        transform.position = damageOwner != null ? damageOwner.transform.position + Vector3.up * 0.8f : transform.position;
        transform.up = Vector2.up;
        SetVisualAlpha(previewDuration > 0f ? 0.45f : 1f);
    }

    public void InitializeFlyingLine(
        PlayerController damageOwner,
        CardDataSO card,
        Vector2 startOrigin,
        Vector2 lineDirection,
        float bonusPhysicalScaling,
        float previewSeconds,
        float lineDistance,
        float hitRadius,
        float moveSpeed)
    {
        mode = SwordEffectMode.FlyingLine;
        owner = damageOwner;
        sourceCard = card;
        direction = NormalizeOrRight(lineDirection);
        additionalPhysicalScaling = Mathf.Max(0f, bonusPhysicalScaling);
        previewDuration = Mathf.Max(0f, previewSeconds);
        origin = ResolveFlyingStart(startOrigin, direction, lineDistance, out flyingDistance);
        activeDuration = flyingDistance / Mathf.Max(0.1f, moveSpeed);
        width = Mathf.Max(0.05f, hitRadius);
        flyingSpeed = Mathf.Max(0.1f, moveSpeed);
        knockback = false;
        spiritTarget = null;
        initialized = true;

        transform.localScale = baseScale;
        transform.position = origin;
        transform.up = direction;
        SetVisualAlpha(previewDuration > 0f ? 0.38f : 1f);
        CreateFlyingLineWarning(previewDuration > 0f);
    }

    private void Update()
    {
        if (!initialized) return;

        elapsed += Time.deltaTime;
        switch (mode)
        {
            case SwordEffectMode.Area:
                UpdateArea();
                break;
            case SwordEffectMode.Orbit:
                UpdateOrbit();
                break;
            case SwordEffectMode.Spirit:
                UpdateSpirit();
                break;
            case SwordEffectMode.FlyingLine:
                UpdateFlyingLine();
                break;
        }
    }

    private void UpdateArea()
    {
        if (!areaDamageApplied && elapsed >= previewDuration)
        {
            areaDamageApplied = true;
            SetVisualAlpha(1f);
            DamageArea();
        }

        if (areaShape == SwordAreaShape.Sector)
        {
            float swingProgress = Mathf.Clamp01((elapsed - previewDuration) / activeDuration);
            float angle = Mathf.Lerp(-arcAngle * 0.5f, arcAngle * 0.5f, swingProgress);
            Vector2 swingDirection = Rotate(direction, angle);
            transform.position = origin + swingDirection * (range * 0.35f);
            transform.up = swingDirection;
        }
        else if (areaShape == SwordAreaShape.Circle)
        {
            transform.Rotate(0f, 0f, 900f * Time.deltaTime);
        }
        else
        {
            float thrustProgress = Mathf.Clamp01((elapsed - previewDuration) / activeDuration);
            float thrust = Mathf.Sin(thrustProgress * Mathf.PI);
            transform.position = origin + direction * Mathf.Lerp(range * 0.25f, range * 0.55f, thrust);
            transform.localScale = baseScale;
            transform.up = direction;
        }

        if (elapsed >= previewDuration + activeDuration)
        {
            ReturnToPool();
        }
    }

    private void UpdateOrbit()
    {
        if (owner == null)
        {
            ReturnToPool();
            return;
        }

        UpdateOrbitPosition(Time.deltaTime);
        DamageEnemiesTouchingSword(knockback);
        DamageEnemiesNear(transform.position, width, true, knockback);

        if (elapsed >= activeDuration)
        {
            ReturnToPool();
        }
    }

    private void UpdateSpirit()
    {
        if (owner == null)
        {
            ReturnToPool();
            return;
        }

        Vector2 homePosition = GetSpiritHomePosition();
        if (elapsed < previewDuration)
        {
            transform.position = homePosition;
            return;
        }

        SetVisualAlpha(1f);
        switch (spiritState)
        {
            case SpiritState.Attacking:
                UpdateSpiritAttack();
                break;
            case SpiritState.Returning:
                MoveSpiritToward(homePosition);
                if (((Vector2)transform.position - homePosition).sqrMagnitude <= 0.01f)
                {
                    spiritState = SpiritState.Idle;
                    spiritTarget = null;
                }
                break;
            case SpiritState.Idle:
            default:
                MoveSpiritToward(homePosition);
                if (elapsed >= nextHitTime)
                {
                    spiritTarget = FindNearestEnemy(owner.transform.position, searchRadius);
                    if (spiritTarget != null)
                    {
                        spiritState = SpiritState.Attacking;
                    }
                }
                break;
        }

        if (elapsed >= previewDuration + activeDuration)
        {
            ReturnToPool();
        }
    }

    private void UpdateFlyingLine()
    {
        if (elapsed < previewDuration)
        {
            UpdateFlyingLineWarning();
            return;
        }

        ClearFlyingLineWarning();
        SetVisualAlpha(1f);
        float travelTime = elapsed - previewDuration;
        transform.position = origin + direction * (travelTime * flyingSpeed);
        transform.up = direction;
        DamageEnemiesNear(transform.position, width, false);

        if (travelTime >= activeDuration)
        {
            ReturnToPool();
        }
    }

    private void ConfigureAreaVisual()
    {
        switch (areaShape)
        {
            case SwordAreaShape.Circle:
                transform.position = origin;
                transform.localScale = baseScale * Mathf.Max(0.7f, range / 1.6f);
                transform.up = Vector2.up;
                break;
            case SwordAreaShape.Sector:
                transform.position = origin + direction * (range * 0.35f);
                transform.localScale = baseScale * Mathf.Max(0.75f, range / 2.2f);
                transform.up = Rotate(direction, -arcAngle * 0.5f);
                break;
            case SwordAreaShape.Line:
            default:
                transform.position = origin + direction * (range * 0.25f);
                transform.localScale = baseScale;
                transform.up = direction;
                break;
        }
    }

    private void UpdateOrbitPosition(float deltaTime)
    {
        orbitAngle += spinSpeed * deltaTime;
        Vector2 offset = new Vector2(
            Mathf.Cos(orbitAngle * Mathf.Deg2Rad),
            Mathf.Sin(orbitAngle * Mathf.Deg2Rad)
        ) * range;

        transform.position = (Vector2)owner.transform.position + offset;
        transform.up = offset.sqrMagnitude > 0.0001f ? offset.normalized : Vector2.up;
    }

    private void DamageArea()
    {
        if (EnemyManager.Instance == null) return;

        enemyBuffer.Clear();
        enemyBuffer.AddRange(EnemyManager.Instance.GetAllEnemies());
        for (int i = 0; i < enemyBuffer.Count; i++)
        {
            EnemyBase enemy = enemyBuffer[i];
            if (!CanDamageEnemy(enemy)) continue;
            Vector2 enemyPos = enemy.transform.position;
            if (!IsInsideArea(enemyPos)) continue;

            DamageEnemy(enemy, origin, knockback);
        }

        enemyBuffer.Clear();
    }

    private bool IsInsideArea(Vector2 position)
    {
        Vector2 offset = position - origin;
        switch (areaShape)
        {
            case SwordAreaShape.Circle:
                return offset.sqrMagnitude <= range * range;
            case SwordAreaShape.Sector:
                if (offset.sqrMagnitude > range * range) return false;
                if (offset.sqrMagnitude <= 0.0001f) return true;
                return Vector2.Angle(direction, offset) <= arcAngle * 0.5f;
            case SwordAreaShape.Line:
            default:
                float forward = Vector2.Dot(offset, direction);
                if (forward < 0f || forward > range) return false;
                float side = Mathf.Abs(offset.x * direction.y - offset.y * direction.x);
                return side <= width * 0.5f;
        }
    }

    private void DamageEnemiesNear(Vector2 center, float radius, bool useCooldown, bool applyKnockback = false)
    {
        if (EnemyManager.Instance == null) return;

        enemyBuffer.Clear();
        enemyBuffer.AddRange(EnemyManager.Instance.GetAllEnemies());
        float radiusSqr = radius * radius;
        for (int i = 0; i < enemyBuffer.Count; i++)
        {
            EnemyBase enemy = enemyBuffer[i];
            if (!CanDamageEnemy(enemy)) continue;
            if (((Vector2)enemy.transform.position - center).sqrMagnitude > radiusSqr) continue;
            if (useCooldown && IsCoolingDown(enemy)) continue;

            DamageEnemy(enemy, center, applyKnockback);
            if (useCooldown)
            {
                hitCooldowns[enemy] = elapsed + hitInterval;
            }
        }

        enemyBuffer.Clear();
    }

    private void DamageEnemiesTouchingSword(bool applyKnockback)
    {
        if (hitCollider == null || !hitCollider.enabled) return;

        Physics2D.SyncTransforms();
        ContactFilter2D filter = new ContactFilter2D();
        filter.NoFilter();
        int count = hitCollider.OverlapCollider(filter, overlapColliderBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D other = overlapColliderBuffer[i];
            overlapColliderBuffer[i] = null;
            if (other == null || other == hitCollider) continue;

            EnemyBase enemy = other.GetComponent<EnemyBase>();
            if (enemy == null)
            {
                enemy = other.GetComponentInParent<EnemyBase>();
            }

            if (!CanDamageEnemy(enemy)) continue;
            if (IsCoolingDown(enemy)) continue;

            DamageEnemy(enemy, transform.position, applyKnockback);
            hitCooldowns[enemy] = elapsed + hitInterval;
        }
    }

    private bool CanDamageEnemy(EnemyBase enemy)
    {
        return enemy != null && enemy.gameObject.activeInHierarchy && !hitEnemies.Contains(enemy);
    }

    private bool IsCoolingDown(EnemyBase enemy)
    {
        return hitCooldowns.TryGetValue(enemy, out float readyTime) && elapsed < readyTime;
    }

    private void DamageEnemy(EnemyBase enemy, Vector2 knockbackOrigin, bool applyKnockback)
    {
        if (!CanDamageEnemy(enemy)) return;

        if (mode == SwordEffectMode.Area || mode == SwordEffectMode.FlyingLine)
        {
            hitEnemies.Add(enemy);
        }

        float damage = sourceCard != null
            ? sourceCard.CalculateDamage(owner, enemy, additionalPhysicalScaling)
            : 1f;
        enemy.TakeDamage(damage);

        if (applyKnockback)
        {
            ApplyKnockback(enemy, knockbackOrigin);
        }
    }

    private void ApplyKnockback(EnemyBase enemy, Vector2 fromPosition)
    {
        Vector2 offset = (Vector2)enemy.transform.position - fromPosition;
        if (offset.sqrMagnitude <= 0.0001f)
        {
            offset = direction;
        }

        enemy.transform.position = MapBounds.ClampToMap((Vector2)enemy.transform.position + offset.normalized * 0.65f);
    }

    private EnemyBase FindNearestEnemy(Vector2 fromPosition, float maxDistance)
    {
        if (EnemyManager.Instance == null) return null;

        EnemyBase nearest = null;
        float nearestDistance = maxDistance * maxDistance;
        foreach (EnemyBase enemy in EnemyManager.Instance.GetAllEnemies())
        {
            if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;

            float distance = ((Vector2)enemy.transform.position - fromPosition).sqrMagnitude;
            if (distance > nearestDistance) continue;

            nearestDistance = distance;
            nearest = enemy;
        }

        return nearest;
    }

    private Vector2 ResolveFlyingStart(Vector2 lineCenter, Vector2 lineDirection, float fallbackDistance, out float distance)
    {
        if (!MapBounds.TryGetActiveBounds(out Rect bounds))
        {
            float fallbackHalf = Mathf.Max(1f, fallbackDistance);
            distance = fallbackHalf * 2f;
            return lineCenter - lineDirection * fallbackHalf;
        }

        float diagonal = Mathf.Sqrt(bounds.width * bounds.width + bounds.height * bounds.height);
        float halfDistance = Mathf.Max(fallbackDistance, diagonal + Vector2.Distance(lineCenter, bounds.center) + 2f);
        distance = halfDistance * 2f;
        return lineCenter - lineDirection * halfDistance;
    }

    private void UpdateSpiritAttack()
    {
        if (!CanDamageEnemy(spiritTarget))
        {
            spiritState = SpiritState.Returning;
            spiritTarget = null;
            return;
        }

        Vector2 targetPosition = spiritTarget.transform.position;
        MoveSpiritToward(targetPosition);
        if (((Vector2)transform.position - targetPosition).sqrMagnitude > width * width)
        {
            return;
        }

        DamageEnemy(spiritTarget, transform.position, false);
        nextHitTime = elapsed + hitInterval;
        spiritState = SpiritState.Returning;
    }

    private void MoveSpiritToward(Vector2 targetPosition)
    {
        Vector2 current = transform.position;
        Vector2 next = Vector2.MoveTowards(current, targetPosition, spiritMoveSpeed * Time.deltaTime);
        Vector2 toTarget = targetPosition - current;
        if (toTarget.sqrMagnitude > 0.0001f)
        {
            transform.up = toTarget.normalized;
        }

        transform.position = next;
    }

    private Vector2 GetSpiritHomePosition()
    {
        return owner != null ? (Vector2)owner.transform.position + Vector2.up * 0.8f : (Vector2)transform.position;
    }

    private void CreateFlyingLineWarning(bool visible)
    {
        ClearFlyingLineWarning();
        if (!visible) return;

        warningLineObject = new GameObject($"{name}_FlyingLineWarning");
        warningLineRenderer = warningLineObject.AddComponent<LineRenderer>();
        warningLineRenderer.useWorldSpace = true;
        warningLineRenderer.positionCount = 2;
        warningLineRenderer.widthMultiplier = FlyingLineWarningWidth;
        warningLineRenderer.material = GetWarningLineMaterial();
        warningLineRenderer.sortingOrder = 20;
        warningLineRenderer.SetPosition(0, origin);
        warningLineRenderer.SetPosition(1, origin + direction * flyingDistance);
        UpdateFlyingLineWarning();
    }

    private void UpdateFlyingLineWarning()
    {
        if (warningLineObject == null || warningLineRenderer == null) return;

        float flash = 0.35f + Mathf.Abs(Mathf.Sin(elapsed * FlyingLineWarningFlashSpeed)) * 0.65f;
        Color color = new Color(0.25f, 0.8f, 1f, flash);
        warningLineRenderer.startColor = color;
        warningLineRenderer.endColor = color;
        warningLineRenderer.SetPosition(0, origin);
        warningLineRenderer.SetPosition(1, origin + direction * flyingDistance);
    }

    private void ClearFlyingLineWarning()
    {
        if (warningLineObject == null) return;

        Destroy(warningLineObject);
        warningLineObject = null;
        warningLineRenderer = null;
    }

    private static Material GetWarningLineMaterial()
    {
        if (warningLineMaterial != null) return warningLineMaterial;

        Shader shader = Shader.Find("Sprites/Default");
        warningLineMaterial = shader != null ? new Material(shader) : null;
        return warningLineMaterial;
    }

    private void SetVisualAlpha(float alpha)
    {
        if (spriteRenderers == null) return;

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            SpriteRenderer renderer = spriteRenderers[i];
            if (renderer == null) continue;

            Color color = renderer.color;
            color.a = Mathf.Clamp01(alpha);
            renderer.color = color;
        }
    }

    private void OnDisable()
    {
        initialized = false;
        owner = null;
        sourceCard = null;
        spiritTarget = null;
        ClearFlyingLineWarning();
        hitEnemies.Clear();
        hitCooldowns.Clear();
        enemyBuffer.Clear();
        transform.localScale = baseScale;

        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }

    private void ReturnToPool()
    {
        initialized = false;

        if (PoolManager.Instance != null)
        {
            PoolManager.Instance.Despawn(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private static Vector2 NormalizeOrRight(Vector2 value)
    {
        return value.sqrMagnitude > 0.0001f ? value.normalized : Vector2.right;
    }

    private static Vector2 Rotate(Vector2 value, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        return new Vector2(
            value.x * cos - value.y * sin,
            value.x * sin + value.y * cos
        ).normalized;
    }
}
