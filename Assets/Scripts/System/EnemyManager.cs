using UnityEngine;
using Unity.Jobs;
using Unity.Burst;
using Unity.Collections;
using UnityEngine.Jobs;
using System.Collections.Generic;

public class EnemyManager : EagerSingleton<EnemyManager>
{
    // 用于保存所有的 Transform，供 Job 处理位移
    private TransformAccessArray transformAccessArray;

    // 用于保存每个敌人的移动速度，供 Job 使用
    private NativeList<float> speeds;

    private NativeList<Vector3> currentPositions;
    private NativeList<Vector2> boundsMinOffsets;
    private NativeList<Vector2> boundsMaxOffsets;

    // 追踪对应索引处的 EnemyBase 实例，方便在被击杀移除时能 O(1) 交换位置
    private Dictionary<int, EnemyBase> indexToEnemy = new Dictionary<int, EnemyBase>();
    private Dictionary<EnemyBase, int> enemyToIndex = new Dictionary<EnemyBase, int>();

    private JobHandle movementJobHandle;

    protected override void Awake()
    {
        base.Awake();
        transformAccessArray = new TransformAccessArray(100);
        speeds = new NativeList<float>(100, Allocator.Persistent);
        currentPositions = new NativeList<Vector3>(100, Allocator.Persistent);
        boundsMinOffsets = new NativeList<Vector2>(100, Allocator.Persistent);
        boundsMaxOffsets = new NativeList<Vector2>(100, Allocator.Persistent);
    }

    public void RegisterEnemy(EnemyBase enemy, float moveSpeed)
    {
        // 保证我们在分配新任务前完成前一帧的 Job，不然直接修改数组会报错
        movementJobHandle.Complete();

        enemy.GetMapBoundsOffsets(out Vector2 minOffset, out Vector2 maxOffset);
        enemy.transform.position = MapBounds.ClampToMap(enemy.transform.position, minOffset, maxOffset);

        int newIndex = transformAccessArray.length;

        transformAccessArray.Add(enemy.transform);
        speeds.Add(moveSpeed);
        currentPositions.Add(enemy.transform.position);
        boundsMinOffsets.Add(minOffset);
        boundsMaxOffsets.Add(maxOffset);

        enemyToIndex[enemy] = newIndex;
        indexToEnemy[newIndex] = enemy;
    }

    public void UnregisterEnemy(EnemyBase enemy)
    {
        // 如果在关闭游戏时，Manager已经先被销毁了，这里直接跳过，防止访问已 Dispose 的集合报错
        if (!speeds.IsCreated || !transformAccessArray.isCreated) return;

        if (!enemyToIndex.ContainsKey(enemy)) return;

        movementJobHandle.Complete();

        int removeIndex = enemyToIndex[enemy];
        int lastIndex = transformAccessArray.length - 1;

        // 通过将数组最后的元素移动到要删除的空位上来保持数组紧凑（O(1) 删除交换）
        if (removeIndex != lastIndex)
        {
            EnemyBase lastEnemy = indexToEnemy[lastIndex];

            enemyToIndex[lastEnemy] = removeIndex;
            indexToEnemy[removeIndex] = lastEnemy;
        }

        // TransformAccessArray 和 NativeList 支持 RemoveAtSwapBack 保持 O(1)
        transformAccessArray.RemoveAtSwapBack(removeIndex);
        speeds.RemoveAtSwapBack(removeIndex);
        currentPositions.RemoveAtSwapBack(removeIndex);
        boundsMinOffsets.RemoveAtSwapBack(removeIndex);
        boundsMaxOffsets.RemoveAtSwapBack(removeIndex);

        enemyToIndex.Remove(enemy);
        indexToEnemy.Remove(lastIndex);
    }

    public void UpdateEnemySpeed(EnemyBase enemy, float newSpeed)
    {
        if (enemyToIndex.TryGetValue(enemy, out int index))
        {
            // 对于正在运行的任务必须等待它跑完再设置值
            movementJobHandle.Complete();
            speeds[index] = newSpeed;
        }
    }

    public void UpdateEnemyBoundsOffsets(EnemyBase enemy)
    {
        if (!enemyToIndex.TryGetValue(enemy, out int index)) return;

        movementJobHandle.Complete();
        enemy.GetMapBoundsOffsets(out Vector2 minOffset, out Vector2 maxOffset);
        boundsMinOffsets[index] = minOffset;
        boundsMaxOffsets[index] = maxOffset;
        enemy.transform.position = MapBounds.ClampToMap(enemy.transform.position, minOffset, maxOffset);
    }

    public IReadOnlyCollection<EnemyBase> GetAllEnemies()
    {
        return enemyToIndex.Keys;
    }

    private void Update()
    {
        // 确保前一帧的Job任务已经完全结束！(极为关键，否则在退出游戏时会有Job叠加遗留的安全锁未释放)
        movementJobHandle.Complete();

        if (!transformAccessArray.isCreated || transformAccessArray.length == 0) return;

        UpdateManagedEnemyFacing();

        Vector3 playerPos = Vector3.zero;
        if (PlayerManager.Instance != null)
        {
            playerPos = PlayerManager.Instance.transform.position;
        }

        ExtractPositionsJob extractJob = new ExtractPositionsJob
        {
            positions = currentPositions
        };
        JobHandle extractHandle = extractJob.Schedule(transformAccessArray);

        bool hasMapBounds = MapBounds.TryGetActiveBounds(out Rect mapBounds);

        EnemyMovementJob moveJob = new EnemyMovementJob
        {
            targetPos = playerPos,
            deltaTime = Time.deltaTime,
            speeds = speeds,
            allPositions = currentPositions,
            boundsMinOffsets = boundsMinOffsets,
            boundsMaxOffsets = boundsMaxOffsets,
            repulsionRadius = 0.8f,
            repulsionForce = 2.0f,
            hasMapBounds = hasMapBounds ? 1 : 0,
            mapMin = new Vector2(mapBounds.xMin, mapBounds.yMin),
            mapMax = new Vector2(mapBounds.xMax, mapBounds.yMax)
        };

        movementJobHandle = moveJob.Schedule(transformAccessArray, extractHandle);
    }

    private void UpdateManagedEnemyFacing()
    {
        int enemyCount = transformAccessArray.length;
        for (int i = 0; i < enemyCount; i++)
        {
            if (!indexToEnemy.TryGetValue(i, out EnemyBase enemy) || enemy == null) continue;

            float horizontalMovement = enemy.transform.position.x - currentPositions[i].x;
            enemy.UpdateManagedFacing(horizontalMovement);
        }
    }

    private void LateUpdate()
    {
        JobHandle.ScheduleBatchedJobs();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        // 【关键】游戏关闭或销毁时必须强制保证所有挂起的任务都完成
        movementJobHandle.Complete();


        if (transformAccessArray.isCreated) transformAccessArray.Dispose();
        if (speeds.IsCreated) speeds.Dispose();
        if (currentPositions.IsCreated) currentPositions.Dispose();
        if (boundsMinOffsets.IsCreated) boundsMinOffsets.Dispose();
        if (boundsMaxOffsets.IsCreated) boundsMaxOffsets.Dispose();
    }
}

[BurstCompile]
public struct ExtractPositionsJob : IJobParallelForTransform
{
    [WriteOnly]
    public NativeArray<Vector3> positions;

    public void Execute(int index, TransformAccess transform)
    {
        positions[index] = transform.position;
    }
}

[BurstCompile]
public struct EnemyMovementJob : IJobParallelForTransform
{
    public Vector3 targetPos;
    public float deltaTime;
    public float repulsionRadius;
    public float repulsionForce;
    public int hasMapBounds;
    public Vector2 mapMin;
    public Vector2 mapMax;

    [ReadOnly]
    public NativeArray<float> speeds;

    [ReadOnly]
    public NativeArray<Vector3> allPositions;

    [ReadOnly]
    public NativeArray<Vector2> boundsMinOffsets;

    [ReadOnly]
    public NativeArray<Vector2> boundsMaxOffsets;

    public void Execute(int index, TransformAccess transform)
    {
        Vector3 currentPos = transform.position;
        Vector3 direction = (targetPos - currentPos);

        Vector3 repulsion = Vector3.zero;
        float radiusSqr = repulsionRadius * repulsionRadius;

        // 搜刮所有其他的怪物位置，产生斥力
        for (int i = 0; i < allPositions.Length; i++)
        {
            if (i == index) continue;

            Vector3 diff = currentPos - allPositions[i];
            float sqrDist = diff.sqrMagnitude;

            if (sqrDist > 0.0001f && sqrDist < radiusSqr)
            {
                float dist = Mathf.Sqrt(sqrDist);
                repulsion += (diff / dist) * (1.0f - dist / repulsionRadius);
            }
            else if (sqrDist <= 0.0001f)
            {
                // 完全重叠的极端情况，基于 index 给个不同方向的微痛排斥，防止锁死
                Vector3 escapeDir = new Vector3((index % 2 == 0 ? 1 : -1), (index % 3 == 0 ? 1 : -1), 0).normalized;
                repulsion += escapeDir * 0.5f;
            }
        }

        if (direction.sqrMagnitude > 0.001f)
        {
            Vector3 finalDir = (direction.normalized + repulsion * repulsionForce).normalized;
            currentPos += finalDir * speeds[index] * deltaTime;
        }

        if (hasMapBounds != 0)
        {
            Vector2 minOffset = boundsMinOffsets[index];
            Vector2 maxOffset = boundsMaxOffsets[index];
            float minX = mapMin.x - minOffset.x;
            float maxX = mapMax.x - maxOffset.x;
            float minY = mapMin.y - minOffset.y;
            float maxY = mapMax.y - maxOffset.y;

            if (minX > maxX)
            {
                float centerX = (mapMin.x + mapMax.x - minOffset.x - maxOffset.x) * 0.5f;
                minX = centerX;
                maxX = centerX;
            }

            if (minY > maxY)
            {
                float centerY = (mapMin.y + mapMax.y - minOffset.y - maxOffset.y) * 0.5f;
                minY = centerY;
                maxY = centerY;
            }

            currentPos.x = Mathf.Clamp(currentPos.x, minX, maxX);
            currentPos.y = Mathf.Clamp(currentPos.y, minY, maxY);
        }

        transform.position = currentPos;
    }
}
