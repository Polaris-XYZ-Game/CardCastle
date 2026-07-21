using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WaveManager : EagerSingleton<WaveManager>
{
    [Header("波次配置")]
    public List<WaveDataSO> allWaves;
    public int currentWaveIndex = 0;

    [Header("出怪设置")]
    public GameObject spawnIndicatorPrefab; // 红叉警告预制体
    public float warningDuration = 2.0f;
    [Min(0f)] public float warningFlashDuration = 1.0f;
    [Min(1)] public int warningFlashCount = 4;
    [Range(0f, 1f)] public float warningFlashMinAlpha = 0.25f;

    [Header("过载软上限与合围机制")]
    [Tooltip("当场上超过波次配置软上限大关时，出怪速度乘以的惩罚倍数（如0.2表示五分之一速度）")]
    public float overCapSpeedMultiplier = 0.2f;
    [Tooltip("在过载期间，新怪物生成离玩家的极度包夹外缘距离")]
    public float surroundRadius = 12f;

    [Header("战斗区域边界")]
    [Tooltip("地图的四至点边界约束，所有的出怪都被关禁在内")]
    public Vector2 spawnAreaMin = new Vector2(-15, -15);
    public Vector2 spawnAreaMax = new Vector2(15, 15);
    [Min(0f)] public float spawnEdgePadding = 1.5f;
    public float safeRadius = 5.0f; // 不要在离玩家太近的地方刷怪

    private WaveDataSO currentWaveData;
    private int activeEnemyCount = 0;
    private bool isWaveRunning = false;
    private float waveTimer = 0f;

    private float spawnTimerAccumulator = 0f;
    private bool initialSpawnDelayCompleted = false;

    private PlayerController player;

    public int CurrentWaveNumber => currentWaveIndex + 1;
    public float RemainingWaveTime => Mathf.Max(0f, waveTimer);
    public float CurrentWaveDuration => currentWaveData != null ? currentWaveData.waveDuration : 0f;
    public bool IsWaveRunning => isWaveRunning;
    public int ActiveEnemyCount => activeEnemyCount;
    public bool HasNextWave => allWaves != null && currentWaveIndex + 1 < allWaves.Count;
    public float WaveProgress => currentWaveData != null && currentWaveData.waveDuration > 0f
        ? Mathf.Clamp01(1f - waveTimer / currentWaveData.waveDuration)
        : 0f;

    // 用于记录波次结束时需要强制清理的预警框，防止协程中断导致残留
    private List<GameObject> activeIndicators = new List<GameObject>();

    [Header("调试发牌机")]
    public GameObject testEnemyPrefab;
    public int spawnAmountPerClick = 100;

    protected override void Awake()
    {
        base.Awake();
    }

    private void Start()
    {
        player = PlayerManager.Instance.player;

        EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
        EventBus.Subscribe<EnemySpawnedEvent>(OnEnemySpawned);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
        EventBus.Unsubscribe<EnemySpawnedEvent>(OnEnemySpawned);
    }


    public void StartWave(int waveIndex)
    {
        if (waveIndex >= allWaves.Count) return;

        currentWaveIndex = waveIndex;
        currentWaveData = allWaves[waveIndex];
        waveTimer = currentWaveData.waveDuration;
        activeEnemyCount = 0;
        spawnTimerAccumulator = 0f;
        initialSpawnDelayCompleted = GetInitialSpawnDelay() <= 0f;
        isWaveRunning = true;

        Debug.Log($"[WaveManager] 第 {waveIndex + 1} 波开始！持续时间 {waveTimer} 秒。");
        EventBus.Publish(new WaveStartedEvent
        {
            waveIndex = currentWaveIndex,
            waveNumber = CurrentWaveNumber,
            waveDuration = currentWaveData.waveDuration
        });
    }

    private void Update()
    {
        // 调试按键：随时可以生成怪海来测试新加载的 Job 系统
        if (Input.GetKeyDown(KeyCode.F3))
        {
            SpawnTestEnemies();
        }

        if (!isWaveRunning) return;

        waveTimer -= Time.deltaTime;

        if (!initialSpawnDelayCompleted)
        {
            float elapsed = currentWaveData.waveDuration - waveTimer;
            if (elapsed < GetInitialSpawnDelay())
            {
                if (waveTimer <= 0)
                {
                    EndWave();
                }

                return;
            }

            initialSpawnDelayCompleted = true;
            spawnTimerAccumulator = currentWaveData.spawnInterval;
        }

        ProcessDynamicSpawning();

        if (waveTimer <= 0)
        {
            EndWave();
        }
    }

    private void ProcessDynamicSpawning()
    {
        bool isOverCap = activeEnemyCount >= currentWaveData.softCapThreshold;

        float progress = 1f - (waveTimer / currentWaveData.waveDuration);

        float intensityMultiplier = 1f;
        if (currentWaveData.spawnIntensityCurve != null)
        {
            intensityMultiplier = currentWaveData.spawnIntensityCurve.Evaluate(progress);
        }

        // 【核心软衰减减速】如果数量失控溢满，极大减缓产怪率给玩家呼吸空间但绝不停止
        if (isOverCap)
        {
            intensityMultiplier *= overCapSpeedMultiplier;
        }

        // 依然确保极小的底限防止停滞
        intensityMultiplier = Mathf.Max(0.01f, intensityMultiplier);

        spawnTimerAccumulator += Time.deltaTime * intensityMultiplier;

        if (spawnTimerAccumulator >= currentWaveData.spawnInterval)
        {
            spawnTimerAccumulator -= currentWaveData.spawnInterval;

            // 【核心数量增加】基于时间轴查询今天这波刷多少怪？
            float amountMult = 1f;
            if (currentWaveData.spawnAmountCurve != null) amountMult = currentWaveData.spawnAmountCurve.Evaluate(progress);

            int spawnTargetCount = Mathf.Max(1, Mathf.RoundToInt(
                currentWaveData.baseEnemiesPerSpawn * amountMult * GetEnemyCountMultiplier()
            ));

            for (int i = 0; i < spawnTargetCount; i++)
            {
                SpawnSingleEnemy(isOverCap);
            }
        }
    }

    private void SpawnTestEnemies()
    {
        if (testEnemyPrefab == null)
        {
            Debug.LogWarning("WaveManager 未配置测试怪物预制体！");
            return;
        }

        Vector3 centerPos = player != null ? player.transform.position : Vector3.zero;
        Rect spawnRect = GetSpawnRect();

        for (int i = 0; i < spawnAmountPerClick; i++)
        {
            Vector2 randomDir = Random.insideUnitCircle.normalized;
            Vector3 spawnPos = MapBounds.ClampToRect(centerPos + new Vector3(randomDir.x, randomDir.y, 0) * 20f, spawnRect);
            PoolManager.Instance.Spawn(testEnemyPrefab, spawnPos, Quaternion.identity);
        }

        Debug.Log($"[WaveManager 测试] 已在玩家周围瞬间生成 {spawnAmountPerClick} 只怪物进行 Job 测试!");
    }

    private void EndWave()
    {
        isWaveRunning = false;
        StopAllCoroutines();

        foreach(var ind in activeIndicators)
        {
            if (ind != null)
            {
                PoolManager.Instance.Despawn(ind);
            }
        }
        activeIndicators.Clear();

        Debug.Log("[WaveManager] 波次结束，抛送清屏通知并交接给战备大厅！");

        EventBus.Publish(new WaveEndedEvent()); 
    }


    private void SpawnSingleEnemy(bool isSurrounding)
    {
        Vector2 spawnPos = GetRandomSpawnPosition(isSurrounding);

        GameObject enemyToSpawn = GetRandomEnemyFromPool(currentWaveData.spawnPool);
        if (enemyToSpawn == null) return;

        activeEnemyCount++;

        StartCoroutine(IndicatorAndSpawnRoutine(enemyToSpawn, spawnPos));
    }

    private IEnumerator IndicatorAndSpawnRoutine(GameObject enemyPrefab, Vector2 pos)
    {
        GameObject indicator = PoolManager.Instance.Spawn(spawnIndicatorPrefab, pos, Quaternion.identity);

        activeIndicators.Add(indicator);

        yield return PlaySpawnIndicatorWarning(indicator);

        activeIndicators.Remove(indicator);
        if (indicator != null)
        {
            SetSpawnIndicatorAlpha(indicator, 1f);
            PoolManager.Instance.Despawn(indicator);
        }

        if (!isWaveRunning)
        {
            activeEnemyCount--;
            yield break; 
        }

        GameObject enemyObj = PoolManager.Instance.Spawn(enemyPrefab, pos, Quaternion.identity);

        EnemyBase enemy = enemyObj.GetComponent<EnemyBase>();
        if (enemy != null)
        {
            enemy.InitializeDifficulty(
                currentWaveData.hpMultiplier * GetEnemyHealthMultiplier(),
                currentWaveData.damageMultiplier * GetEnemyDamageMultiplier(),
                currentWaveData.speedMultiplier * GetEnemySpeedMultiplier()
            );
        }
        else
        {
            Debug.LogWarning($"[WaveManager] 生成的对象 {enemyObj.name} 上未找到 EnemyBase，无法应用波次数值倍率。");
        }
    }

    private IEnumerator PlaySpawnIndicatorWarning(GameObject indicator)
    {
        float duration = Mathf.Max(0f, warningDuration);
        if (duration <= 0f) yield break;

        if (indicator == null)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }

        SpriteRenderer[] renderers = indicator.GetComponentsInChildren<SpriteRenderer>(true);
        if (renderers.Length == 0)
        {
            yield return new WaitForSeconds(duration);
            yield break;
        }

        int flashCount = Mathf.Max(1, warningFlashCount);
        float flashDuration = Mathf.Min(duration, Mathf.Max(0f, warningFlashDuration));
        float steadyDuration = duration - flashDuration;
        float minAlpha = Mathf.Clamp01(warningFlashMinAlpha);
        float elapsed = 0f;
        SetSpawnIndicatorAlpha(renderers, 1f);

        while (elapsed < steadyDuration)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < flashDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / flashDuration);
            float fade = Mathf.PingPong(progress * flashCount * 2f, 1f);
            SetSpawnIndicatorAlpha(renderers, Mathf.Lerp(1f, minAlpha, fade));
            yield return null;
        }

        SetSpawnIndicatorAlpha(renderers, 1f);
    }

    private static void SetSpawnIndicatorAlpha(GameObject indicator, float alpha)
    {
        if (indicator == null) return;

        SetSpawnIndicatorAlpha(indicator.GetComponentsInChildren<SpriteRenderer>(true), alpha);
    }

    private static void SetSpawnIndicatorAlpha(SpriteRenderer[] renderers, float alpha)
    {
        if (renderers == null) return;

        float clampedAlpha = Mathf.Clamp01(alpha);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;

            Color color = renderers[i].color;
            color.a = clampedAlpha;
            renderers[i].color = color;
        }
    }


    private void OnEnemyDied(EnemyDiedEvent evt)
    {
        activeEnemyCount--;
        if (activeEnemyCount < 0) activeEnemyCount = 0; 
    }

    private void OnEnemySpawned(EnemySpawnedEvent evt)
    {
        if (!isWaveRunning) return;

        activeEnemyCount += Mathf.Max(0, evt.count);
    }

    private float GetEnemyHealthMultiplier()
    {
        return GetPlayerPercentMultiplier(player != null ? player.EnemyHealth : null);
    }

    private float GetEnemyDamageMultiplier()
    {
        return GetPlayerPercentMultiplier(player != null ? player.EnemyDamage : null);
    }

    private float GetEnemySpeedMultiplier()
    {
        return GetPlayerPercentMultiplier(player != null ? player.EnemySpeed : null);
    }

    private float GetEnemyCountMultiplier()
    {
        return GetPlayerPercentMultiplier(player != null ? player.EnemyCount : null);
    }

    private float GetInitialSpawnDelay()
    {
        return currentWaveData != null ? Mathf.Max(0f, currentWaveData.initialSpawnDelay) : 0f;
    }

    private static float GetPlayerPercentMultiplier(Stat stat)
    {
        return Mathf.Max(0f, PlayerStatFormulas.GetPercentMultiplier(PlayerStatFormulas.GetStatValue(stat)));
    }

    private Vector2 GetRandomSpawnPosition(bool doSurround)
    {
        Vector2 pos = Vector2.zero;
        int maxAttempts = 10;
        int attempts = 0;
        Rect spawnRect = GetSpawnRect();

        if (doSurround && player != null)
        {
            Vector3 playerPos = player.transform.position;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dirX = Mathf.Cos(angle);
            float dirY = Mathf.Sin(angle);

            pos = new Vector2(
                playerPos.x + dirX * surroundRadius,
                playerPos.y + dirY * surroundRadius
            );

            // 防止包围点越界，强行压缩回地图盒子
            return MapBounds.ClampToRect(pos, spawnRect);
        }

        do
        {
            pos = new Vector2(
                Random.Range(spawnRect.xMin, spawnRect.xMax),
                Random.Range(spawnRect.yMin, spawnRect.yMax)
            );
            attempts++;
        } 
        while (player != null && Vector2.Distance(pos, player.transform.position) < safeRadius && attempts < maxAttempts);

        return pos;
    }

    private Rect GetSpawnRect()
    {
        Rect rect;
        if (MapBounds.TryGetActiveBounds(out Rect mapRect))
        {
            rect = mapRect;
        }
        else
        {
            rect = Rect.MinMaxRect(
                Mathf.Min(spawnAreaMin.x, spawnAreaMax.x),
                Mathf.Min(spawnAreaMin.y, spawnAreaMax.y),
                Mathf.Max(spawnAreaMin.x, spawnAreaMax.x),
                Mathf.Max(spawnAreaMin.y, spawnAreaMax.y)
            );
        }

        return ShrinkRect(rect, spawnEdgePadding);
    }

    private static Rect ShrinkRect(Rect rect, float padding)
    {
        float safePadding = Mathf.Max(0f, padding);
        float xMin = rect.xMin + safePadding;
        float xMax = rect.xMax - safePadding;
        float yMin = rect.yMin + safePadding;
        float yMax = rect.yMax - safePadding;

        if (xMin > xMax)
        {
            float centerX = rect.center.x;
            xMin = centerX;
            xMax = centerX;
        }

        if (yMin > yMax)
        {
            float centerY = rect.center.y;
            yMin = centerY;
            yMax = centerY;
        }

        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }

    private GameObject GetRandomEnemyFromPool(List<SpawnWeight> pool)
    {
        if (pool == null || pool.Count == 0) return null;

        int totalWeight = 0;
        foreach (SpawnWeight item in pool) totalWeight += item.weight;

        int randomVal = Random.Range(0, totalWeight);
        int currentSum = 0;

        foreach (SpawnWeight item in pool)
        {
            currentSum += item.weight;
            if (randomVal < currentSum)
            {
                return item.enemyPrefab;
            }
        }
        return pool[0].enemyPrefab;
    }
}
