using UnityEngine;

public enum ArmMasterSwordPattern
{
    Stab,
    Slash,
    GuardSpin,
    Orbit,
    Spirit,
    FlyingLine
}

[CreateAssetMenu(fileName = "ArmMasterSwordCard", menuName = "CardCastle/CardData/ArmMaster/Sword")]
public class ArmMasterSwordCard : CardDataSO
{
    [Header("Sword Behavior")]
    public ArmMasterSwordPattern swordPattern = ArmMasterSwordPattern.Stab;
    public GameObject swordPrefab;
    [Min(0.1f)] public float searchRadius = 25f;
    [Min(0f)] public float previewDuration = 0.18f;
    [Min(0.01f)] public float activeDuration = 0.16f;
    [Min(0.1f)] public float range = 2.6f;
    [Min(0.05f)] public float width = 0.75f;
    [Range(1f, 360f)] public float arcAngle = 90f;
    [Min(1)] public int swordCount = 1;
    [Min(0.1f)] public float orbitRadius = 1.7f;
    [Min(0.1f)] public float orbitSpinSpeed = 240f;
    [Min(0.05f)] public float hitInterval = 0.35f;
    [Min(0.1f)] public float flyingSpeed = 18f;
    [Min(0.1f)] public float spiritAttackRange = 18f;

    [Header("Weapon Bonus")]
    [Min(0)] public int weaponCost = 0;
    [Min(0f)] public float weaponPhysicalScalingBonus = 0f;
    [Min(1f)] public float weaponRangeMultiplier = 1f;
    [Min(1f)] public float weaponSpinSpeedMultiplier = 1f;
    public bool weaponEnablesKnockback = false;

    private void OnValidate()
    {
        cardFamily = CardFamily.Sword;
        swordCount = Mathf.Max(1, swordCount);
    }

    public override void PlayCard(PlayerController player, Vector2 targetWorldPos, Vector2 targetDir)
    {
        if (player == null) return;

        bool strengthened = weaponCost > 0 && player.TryConsumeWeapons(weaponCost);
        float bonusScaling = strengthened ? weaponPhysicalScalingBonus : 0f;
        float finalRange = range * (strengthened ? weaponRangeMultiplier : 1f);
        float finalSpinSpeed = orbitSpinSpeed * (strengthened ? weaponSpinSpeedMultiplier : 1f);
        bool knockback = strengthened && weaponEnablesKnockback;
        Vector2 playerPos = player.transform.position;
        Vector2 direction = swordPattern == ArmMasterSwordPattern.Stab || swordPattern == ArmMasterSwordPattern.Slash
            ? ResolveNearestEnemyDirection(player, playerPos, targetDir)
            : ResolveFallbackDirection(player, targetDir);

        switch (swordPattern)
        {
            case ArmMasterSwordPattern.Slash:
                SpawnAreaEffect(player, playerPos, direction, SwordAreaShape.Sector, bonusScaling, finalRange, knockback);
                break;
            case ArmMasterSwordPattern.GuardSpin:
                SpawnGuardSpinEffect(player, bonusScaling, finalRange, finalSpinSpeed, knockback);
                break;
            case ArmMasterSwordPattern.Orbit:
                SpawnOrbitEffects(player, bonusScaling, finalRange, finalSpinSpeed);
                break;
            case ArmMasterSwordPattern.Spirit:
                SpawnSpiritEffect(player, bonusScaling);
                break;
            case ArmMasterSwordPattern.FlyingLine:
                SpawnFlyingLineEffect(player, playerPos, RandomDirection(), bonusScaling, finalRange);
                break;
            case ArmMasterSwordPattern.Stab:
            default:
                SpawnAreaEffect(player, playerPos, direction, SwordAreaShape.Line, bonusScaling, finalRange, knockback);
                break;
        }
    }

    public override string GetDynamicDescription(PlayerController player)
    {
        return string.IsNullOrEmpty(cardName)
            ? base.GetDynamicDescription(player)
            : cardDescription;
    }

    private void SpawnAreaEffect(
        PlayerController player,
        Vector2 origin,
        Vector2 direction,
        SwordAreaShape shape,
        float bonusScaling,
        float finalRange,
        bool knockback)
    {
        ArmMasterSwordEffect effect = SpawnEffect(origin, Quaternion.identity);
        if (effect == null) return;

        effect.InitializeArea(
            shape,
            player,
            this,
            origin,
            direction,
            bonusScaling,
            previewDuration,
            activeDuration,
            finalRange,
            width,
            arcAngle,
            knockback);
    }

    private void SpawnOrbitEffects(PlayerController player, float bonusScaling, float finalRange, float finalSpinSpeed)
    {
        int count = Mathf.Max(1, swordCount);
        for (int i = 0; i < count; i++)
        {
            ArmMasterSwordEffect effect = SpawnEffect(player.transform.position, Quaternion.identity);
            if (effect == null) continue;

            effect.InitializeOrbit(
                player,
                this,
                bonusScaling,
                activeDuration,
                finalRange,
                width,
                finalSpinSpeed,
                i,
                count,
                hitInterval);
        }
    }

    private void SpawnGuardSpinEffect(
        PlayerController player,
        float bonusScaling,
        float finalRange,
        float finalSpinSpeed,
        bool knockback)
    {
        ArmMasterSwordEffect effect = SpawnEffect(player.transform.position, Quaternion.identity);
        if (effect == null) return;

        float spinSpeed = Mathf.Max(360f, finalSpinSpeed);
        float oneTurnDuration = 360f / spinSpeed;
        effect.InitializeOrbit(
            player,
            this,
            bonusScaling,
            oneTurnDuration,
            finalRange,
            width,
            spinSpeed,
            0,
            1,
            0.04f,
            knockback);
    }

    private void SpawnSpiritEffect(PlayerController player, float bonusScaling)
    {
        ArmMasterSwordEffect effect = SpawnEffect(player.transform.position, Quaternion.identity);
        if (effect == null) return;

        effect.InitializeSpirit(
            player,
            this,
            bonusScaling,
            activeDuration,
            previewDuration,
            spiritAttackRange,
            width,
            hitInterval,
            flyingSpeed);
    }

    private void SpawnFlyingLineEffect(
        PlayerController player,
        Vector2 origin,
        Vector2 direction,
        float bonusScaling,
        float finalRange)
    {
        ArmMasterSwordEffect effect = SpawnEffect(origin, Quaternion.FromToRotation(Vector3.up, direction));
        if (effect == null) return;

        effect.InitializeFlyingLine(
            player,
            this,
            origin,
            direction,
            bonusScaling,
            previewDuration,
            finalRange,
            width,
            flyingSpeed);
    }

    private ArmMasterSwordEffect SpawnEffect(Vector2 position, Quaternion rotation)
    {
        if (swordPrefab == null)
        {
            Debug.LogWarning($"[ArmMasterSwordCard] {cardName} has no swordPrefab.");
            return null;
        }

        GameObject swordObject = PoolManager.Instance != null
            ? PoolManager.Instance.Spawn(swordPrefab, position, rotation)
            : Instantiate(swordPrefab, position, rotation);
        if (swordObject == null) return null;

        ArmMasterSwordEffect effect = swordObject.GetComponent<ArmMasterSwordEffect>();
        if (effect != null) return effect;

        Debug.LogWarning($"[ArmMasterSwordCard] {swordPrefab.name} is missing ArmMasterSwordEffect.");
        if (PoolManager.Instance != null)
        {
            PoolManager.Instance.Despawn(swordObject);
        }
        else
        {
            Destroy(swordObject);
        }

        return null;
    }

    private Vector2 ResolveNearestEnemyDirection(PlayerController player, Vector2 origin, Vector2 targetDir)
    {
        EnemyBase target = FindNearestEnemy(origin);
        if (target != null)
        {
            Vector2 toTarget = (Vector2)target.transform.position - origin;
            if (toTarget.sqrMagnitude > 0.0001f)
            {
                return toTarget.normalized;
            }
        }

        return ResolveFallbackDirection(player, targetDir);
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

    private static Vector2 RandomDirection()
    {
        Vector2 direction = Random.insideUnitCircle;
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
    }

    private EnemyBase FindNearestEnemy(Vector2 origin)
    {
        if (EnemyManager.Instance == null) return null;

        EnemyBase nearest = null;
        float nearestDistance = searchRadius * searchRadius;
        foreach (EnemyBase enemy in EnemyManager.Instance.GetAllEnemies())
        {
            if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;

            float distance = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
            if (distance > nearestDistance) continue;

            nearestDistance = distance;
            nearest = enemy;
        }

        return nearest;
    }
}
