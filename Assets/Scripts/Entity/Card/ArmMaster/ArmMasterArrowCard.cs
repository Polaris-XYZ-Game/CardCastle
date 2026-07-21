using System.Collections.Generic;
using UnityEngine;

public enum ArmMasterArrowPattern
{
    NearestSingle,
    RandomTargets,
    NearestVolley,
    RadialBurst,
    AreaRain,
    MeteorRain
}

[CreateAssetMenu(fileName = "ArmMasterArrowCard", menuName = "CardCastle/CardData/ArmMaster/Arrow")]
public class ArmMasterArrowCard : CardDataSO
{
    [Header("箭系行为")]
    public ArmMasterArrowPattern arrowPattern = ArmMasterArrowPattern.NearestSingle;
    [Min(1)] public int arrowCount = 1;
    [Min(1)] public int pierceCount = 1;
    [Min(0f)] public float searchRadius = 25f;
    [Min(0.01f)] public float arrowSpeed = 14f;
    [Min(0.1f)] public float arrowLifetime = 3f;
    [Min(0f)] public float volleySpreadAngle = 12f;
    [Min(0.1f)] public float areaRadius = 0.45f;
    [Min(0.1f)] public float rainVisualRadius = 2.2f;
    [Min(1)] public int rainVisualArrowCount = 8;
    [Min(0.1f)] public float impactFallHeight = 8f;
    [Min(0.01f)] public float impactSpeed = 18f;
    [Min(0f)] public float randomPositionMinDistance = 0.75f;
    public bool randomPositionsUseWholeMap = false;
    [Min(0.1f)] public float nearbyRandomRadius = 6f;
    public GameObject arrowPrefab;

    [Header("兵器强化")]
    [Min(0)] public int weaponCost = 0;
    [Min(0f)] public float weaponPhysicalScalingBonus = 0f;
    [Min(0)] public int weaponArrowCountBonus = 0;
    [Min(1f)] public float weaponAreaRadiusMultiplier = 1f;
    [Min(0)] public int weaponExtraRounds = 0;

    private readonly List<EnemyBase> enemyBuffer = new List<EnemyBase>();
    private readonly List<Vector2> positionBuffer = new List<Vector2>();

    private void OnValidate()
    {
        cardFamily = CardFamily.Arrow;
        arrowCount = Mathf.Max(1, arrowCount);
        pierceCount = Mathf.Max(1, pierceCount);
    }

    public override void PlayCard(PlayerController player, Vector2 targetWorldPos, Vector2 targetDir)
    {
        if (player == null) return;

        bool strengthened = weaponCost > 0 && player.TryConsumeWeapons(weaponCost);
        float bonusScaling = strengthened ? weaponPhysicalScalingBonus : 0f;
        int finalArrowCount = Mathf.Max(1, arrowCount + (strengthened ? weaponArrowCountBonus : 0));
        float finalAreaRadius = areaRadius * (strengthened ? weaponAreaRadiusMultiplier : 1f);
        int rounds = 1 + (strengthened ? weaponExtraRounds : 0);
        Vector2 fallbackDirection = ResolveFallbackDirection(player, targetDir);

        for (int round = 0; round < rounds; round++)
        {
            FirePattern(player, finalArrowCount, finalAreaRadius, bonusScaling, fallbackDirection);
        }
    }

    public override string GetDynamicDescription(PlayerController player)
    {
        return string.IsNullOrEmpty(cardName)
            ? base.GetDynamicDescription(player)
            : cardDescription;
    }

    private void FirePattern(
        PlayerController player,
        int finalArrowCount,
        float finalAreaRadius,
        float bonusScaling,
        Vector2 fallbackDirection)
    {
        HashSet<EnemyBase> sharedHitEnemies = new HashSet<EnemyBase>();
        Vector2 playerPos = player.transform.position;

        switch (arrowPattern)
        {
            case ArmMasterArrowPattern.RandomTargets:
                FireAtRandomTargets(player, playerPos, finalArrowCount, bonusScaling, sharedHitEnemies, fallbackDirection);
                break;
            case ArmMasterArrowPattern.NearestVolley:
                FireVolleyAtNearest(player, playerPos, finalArrowCount, bonusScaling, null, fallbackDirection);
                break;
            case ArmMasterArrowPattern.RadialBurst:
                FireRadialBurst(player, playerPos, finalArrowCount, bonusScaling, null);
                break;
            case ArmMasterArrowPattern.AreaRain:
                FireAreaRain(player, playerPos, finalAreaRadius, bonusScaling, sharedHitEnemies);
                break;
            case ArmMasterArrowPattern.MeteorRain:
                FireMeteorRain(player, playerPos, finalArrowCount, finalAreaRadius, bonusScaling, sharedHitEnemies);
                break;
            case ArmMasterArrowPattern.NearestSingle:
            default:
                FireAtNearest(player, playerPos, bonusScaling, null, fallbackDirection);
                break;
        }
    }

    private void FireAtNearest(
        PlayerController player,
        Vector2 playerPos,
        float bonusScaling,
        HashSet<EnemyBase> sharedHitEnemies,
        Vector2 fallbackDirection)
    {
        EnemyBase target = FindNearestEnemy(playerPos, null);
        Vector2 direction = target != null
            ? ((Vector2)target.transform.position - playerPos).normalized
            : fallbackDirection;

        FireLinearArrow(player, playerPos, direction, bonusScaling, sharedHitEnemies);
    }

    private void FireAtRandomTargets(
        PlayerController player,
        Vector2 playerPos,
        int finalArrowCount,
        float bonusScaling,
        HashSet<EnemyBase> sharedHitEnemies,
        Vector2 fallbackDirection)
    {
        CollectEnemiesInRange(playerPos, enemyBuffer);
        Shuffle(enemyBuffer);

        int count = Mathf.Min(finalArrowCount, enemyBuffer.Count);
        if (count <= 0)
        {
            FireRadialBurst(player, playerPos, finalArrowCount, bonusScaling, null);
            return;
        }

        for (int i = 0; i < count; i++)
        {
            EnemyBase target = enemyBuffer[i];
            if (target == null) continue;

            Vector2 direction = ((Vector2)target.transform.position - playerPos).normalized;
            FireLinearArrow(player, playerPos, direction, bonusScaling, sharedHitEnemies);
        }
    }

    private void FireVolleyAtNearest(
        PlayerController player,
        Vector2 playerPos,
        int finalArrowCount,
        float bonusScaling,
        HashSet<EnemyBase> sharedHitEnemies,
        Vector2 fallbackDirection)
    {
        EnemyBase target = FindNearestEnemy(playerPos, null);
        Vector2 baseDirection = target != null
            ? ((Vector2)target.transform.position - playerPos).normalized
            : fallbackDirection;
        for (int i = 0; i < finalArrowCount; i++)
        {
            FireLinearArrow(player, playerPos, Rotate(baseDirection, GetCenteredAngle(i, finalArrowCount)), bonusScaling, sharedHitEnemies);
        }
    }

    private void FireRadialBurst(
        PlayerController player,
        Vector2 playerPos,
        int finalArrowCount,
        float bonusScaling,
        HashSet<EnemyBase> sharedHitEnemies)
    {
        float step = 360f / Mathf.Max(1, finalArrowCount);
        float startAngle = Random.Range(0f, step);
        for (int i = 0; i < finalArrowCount; i++)
        {
            float angle = startAngle + step * i;
            Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            FireLinearArrow(player, playerPos, direction, bonusScaling, sharedHitEnemies);
        }
    }

    private void FireAreaRain(
        PlayerController player,
        Vector2 playerPos,
        float finalAreaRadius,
        float bonusScaling,
        HashSet<EnemyBase> sharedHitEnemies)
    {
        Vector2 center = PickRandomEnemyPosition(playerPos);
        int visuals = Mathf.Max(1, rainVisualArrowCount);
        SpawnImpactArrow(player, center, finalAreaRadius, bonusScaling, sharedHitEnemies, true);

        for (int i = 1; i < visuals; i++)
        {
            Vector2 impactPos = center + Random.insideUnitCircle * Mathf.Max(0.1f, finalAreaRadius);
            impactPos = MapBounds.ClampToMap(impactPos);
            SpawnImpactArrow(player, impactPos, 0f, bonusScaling, sharedHitEnemies, false);
        }
    }

    private void FireMeteorRain(
        PlayerController player,
        Vector2 playerPos,
        int finalArrowCount,
        float finalAreaRadius,
        float bonusScaling,
        HashSet<EnemyBase> sharedHitEnemies)
    {
        PickUniqueRandomPositions(playerPos, finalArrowCount, positionBuffer);
        for (int i = 0; i < positionBuffer.Count; i++)
        {
            SpawnImpactArrow(player, positionBuffer[i], finalAreaRadius, bonusScaling, sharedHitEnemies, true);
        }
    }

    private void FireLinearArrow(
        PlayerController player,
        Vector2 origin,
        Vector2 direction,
        float bonusScaling,
        HashSet<EnemyBase> sharedHitEnemies)
    {
        ArmMasterArrowProjectile projectile = SpawnProjectile(origin, Quaternion.FromToRotation(Vector3.up, direction));
        if (projectile == null) return;

        projectile.InitializeLinear(
            direction,
            player,
            this,
            bonusScaling,
            pierceCount,
            arrowSpeed,
            arrowLifetime,
            sharedHitEnemies);
    }

    private void SpawnImpactArrow(
        PlayerController player,
        Vector2 impactPos,
        float radius,
        float bonusScaling,
        HashSet<EnemyBase> sharedHitEnemies,
        bool dealsDamage)
    {
        Vector2 start = impactPos + Vector2.up * impactFallHeight;
        ArmMasterArrowProjectile projectile = SpawnProjectile(start, Quaternion.FromToRotation(Vector3.up, Vector2.down));
        if (projectile == null) return;

        projectile.InitializeImpact(
            impactPos,
            player,
            this,
            bonusScaling,
            radius,
            impactSpeed,
            arrowLifetime,
            sharedHitEnemies,
            dealsDamage);
    }

    private ArmMasterArrowProjectile SpawnProjectile(Vector2 position, Quaternion rotation)
    {
        if (arrowPrefab == null)
        {
            Debug.LogWarning($"[ArmMasterArrowCard] {cardName} 未配置 arrowPrefab。");
            return null;
        }

        GameObject arrowObject = PoolManager.Instance != null
            ? PoolManager.Instance.Spawn(arrowPrefab, position, rotation)
            : Instantiate(arrowPrefab, position, rotation);
        if (arrowObject == null) return null;

        ArmMasterArrowProjectile projectile = arrowObject.GetComponent<ArmMasterArrowProjectile>();
        if (projectile != null) return projectile;

        Debug.LogWarning($"[ArmMasterArrowCard] {arrowPrefab.name} 缺少 ArmMasterArrowProjectile 组件。");
        if (PoolManager.Instance != null)
        {
            PoolManager.Instance.Despawn(arrowObject);
        }
        else
        {
            Destroy(arrowObject);
        }

        return null;
    }

    private static Vector2 ResolveFallbackDirection(PlayerController player, Vector2 targetDir)
    {
        if (targetDir.sqrMagnitude > 0.0001f)
        {
            return targetDir.normalized;
        }

        if (player != null && player.MoveInput.sqrMagnitude > 0.0001f)
        {
            return player.MoveInput.normalized;
        }

        return Vector2.right;
    }

    private EnemyBase FindNearestEnemy(Vector2 origin, HashSet<EnemyBase> excluded)
    {
        EnemyBase nearest = null;
        float nearestDistance = searchRadius * searchRadius;

        if (EnemyManager.Instance == null) return null;

        foreach (EnemyBase enemy in EnemyManager.Instance.GetAllEnemies())
        {
            if (!IsValidEnemy(enemy) || excluded != null && excluded.Contains(enemy)) continue;

            float distance = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
            if (distance > nearestDistance) continue;

            nearestDistance = distance;
            nearest = enemy;
        }

        return nearest;
    }

    private void CollectEnemiesInRange(Vector2 origin, List<EnemyBase> results)
    {
        results.Clear();
        if (EnemyManager.Instance == null) return;

        float maxDistance = searchRadius * searchRadius;
        foreach (EnemyBase enemy in EnemyManager.Instance.GetAllEnemies())
        {
            if (!IsValidEnemy(enemy)) continue;
            if (((Vector2)enemy.transform.position - origin).sqrMagnitude > maxDistance) continue;

            results.Add(enemy);
        }
    }

    private static bool IsValidEnemy(EnemyBase enemy)
    {
        return enemy != null && enemy.gameObject.activeInHierarchy;
    }

    private Vector2 PickNearbyPosition(Vector2 origin)
    {
        Vector2 offset = Random.insideUnitCircle * Mathf.Max(0.1f, nearbyRandomRadius);
        return MapBounds.ClampToMap(origin + offset);
    }

    private Vector2 PickRandomEnemyPosition(Vector2 origin)
    {
        CollectEnemiesInRange(origin, enemyBuffer);
        if (enemyBuffer.Count <= 0)
        {
            return PickNearbyPosition(origin);
        }

        EnemyBase target = enemyBuffer[Random.Range(0, enemyBuffer.Count)];
        return target != null
            ? MapBounds.ClampToMap(target.transform.position)
            : PickNearbyPosition(origin);
    }

    private void PickUniqueRandomPositions(Vector2 origin, int count, List<Vector2> results)
    {
        results.Clear();

        int attempts = 0;
        int maxAttempts = Mathf.Max(20, count * 12);
        while (results.Count < count && attempts < maxAttempts)
        {
            attempts++;
            Vector2 candidate = randomPositionsUseWholeMap
                ? PickMapPosition(origin)
                : PickNearbyPosition(origin);

            if (IsFarEnough(candidate, results))
            {
                results.Add(candidate);
            }
        }
    }

    private Vector2 PickMapPosition(Vector2 fallbackOrigin)
    {
        return MapBounds.TryGetRandomMapPosition(out Vector2 position)
            ? position
            : fallbackOrigin + Random.insideUnitCircle * Mathf.Max(0.1f, nearbyRandomRadius);
    }

    private bool IsFarEnough(Vector2 candidate, List<Vector2> existing)
    {
        float minDistanceSqr = randomPositionMinDistance * randomPositionMinDistance;
        for (int i = 0; i < existing.Count; i++)
        {
            if ((candidate - existing[i]).sqrMagnitude < minDistanceSqr)
            {
                return false;
            }
        }

        return true;
    }

    private float GetCenteredAngle(int index, int count)
    {
        if (count <= 1) return 0f;

        float centeredIndex = index - (count - 1) * 0.5f;
        return centeredIndex * volleySpreadAngle;
    }

    private static Vector2 Rotate(Vector2 direction, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        return new Vector2(
            direction.x * cos - direction.y * sin,
            direction.x * sin + direction.y * cos
        ).normalized;
    }

    private static void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
