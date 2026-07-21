using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SpawnWeight
{
    public GameObject enemyPrefab;
    public int weight;
}

[CreateAssetMenu(fileName = "NewWaveData", menuName = "CardCastle/WaveData")]
public class WaveDataSO : ScriptableObject
{
    public int waveIndex;
    public float waveDuration = 30f;
    [Min(0f)] public float initialSpawnDelay = 0f;
    public float spawnInterval = 0.5f;

    [Header("单次出怪量")]
    public int baseEnemiesPerSpawn = 3;
    [Tooltip("X轴为进度的0-1，Y轴为单次生成基数的乘倍数放大")]
    public AnimationCurve spawnAmountCurve = AnimationCurve.Linear(0f, 1f, 1f, 3f);

    [Header("动态与上限管理")]
    [Tooltip("性能保护与防逃课检测软上限。越界后不再硬拦截生怪，转而减速并包围。")]
    [UnityEngine.Serialization.FormerlySerializedAs("maxActiveEnemies")]
    public int softCapThreshold = 100;

    [Tooltip("X轴为0-1(波次开始-结束时间比例)，Y轴为时间流失速率乘区(>1出怪越快越来越密集)")]
    public AnimationCurve spawnIntensityCurve = AnimationCurve.Linear(0f, 0.5f, 1f, 3f);

    [Header("数值倍率")]
    public float hpMultiplier = 1.0f;
    public float damageMultiplier = 1.0f;
    public float speedMultiplier = 1.0f;

    [Header("刷怪池")]
    public List<SpawnWeight> spawnPool;
}
