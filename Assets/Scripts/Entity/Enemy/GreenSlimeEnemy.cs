using System.Collections;
using UnityEngine;

public class GreenSlimeEnemy : SlimeEnemy
{
    [Header("Green Split")]
    [SerializeField] private GameObject splitChildPrefab;
    [SerializeField] private int splitCount = 2;
    [SerializeField] private float splitSpawnRadius = 0.75f;
    [SerializeField] private float splitChildStatMultiplier = 0.5f;
    [SerializeField] private float splitChildScaleMultiplier = 0.65f;
    [SerializeField] private bool canSplitOnDeath = true;
    [SerializeField] private float splitDeathAnimationDuration = 0.32f;
    [SerializeField] private float splitDeathPulseScale = 1.22f;
    [SerializeField] private float splitChildSpawnAnimationDuration = 0.22f;
    [SerializeField] private float splitChildSpawnOvershootScale = 1.16f;

    private bool splitDisabledForThisLife;
    private Coroutine splitSpawnAnimationRoutine;
    private EnemyPlayableAnimator playableAnimator;

    protected override void Awake()
    {
        base.Awake();
        playableAnimator = GetComponentInChildren<EnemyPlayableAnimator>(true);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        splitDisabledForThisLife = false;
    }

    protected override void OnDisable()
    {
        if (splitSpawnAnimationRoutine != null)
        {
            StopCoroutine(splitSpawnAnimationRoutine);
            splitSpawnAnimationRoutine = null;
        }

        base.OnDisable();
    }

    public void InitializeSplitChild(float maxHealth, float damage, float speed)
    {
        splitDisabledForThisLife = true;
        InitializeRuntimeStats(maxHealth, damage, speed);
        SetRuntimeScaleMultiplier(splitChildScaleMultiplier);
    }

    protected override IEnumerator BeforeDeathDespawnRoutine()
    {
        if (canSplitOnDeath && !splitDisabledForThisLife)
        {
            yield return PlaySplitDeathAnimation();
            SpawnSplitParticles();
            SpawnSplitChildren();
        }
    }

    private IEnumerator PlaySplitDeathAnimation()
    {
        if (playableAnimator != null)
        {
            float duration = playableAnimator.PlayDeath();
            if (duration > 0f)
            {
                yield return new WaitForSeconds(duration);
                yield break;
            }
        }

        float elapsed = 0f;
        Vector3 startScale = transform.localScale;

        while (elapsed < splitDeathAnimationDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / splitDeathAnimationDuration);
            float wave = Mathf.Sin(progress * Mathf.PI);
            float pulse = 1f + wave * (splitDeathPulseScale - 1f);
            float squash = Mathf.Sin(progress * Mathf.PI * 2f) * 0.12f;

            transform.localScale = new Vector3(
                startScale.x * (pulse + squash),
                startScale.y * (pulse - squash),
                startScale.z
            );

            yield return null;
        }

        transform.localScale = startScale;
    }

    private void PlaySplitChildSpawnAnimation()
    {
        if (splitSpawnAnimationRoutine != null)
        {
            StopCoroutine(splitSpawnAnimationRoutine);
        }

        splitSpawnAnimationRoutine = StartCoroutine(SplitChildSpawnAnimationRoutine(transform.localScale));
    }

    private IEnumerator SplitChildSpawnAnimationRoutine(Vector3 targetScale)
    {
        float elapsed = 0f;
        transform.localScale = Vector3.zero;

        while (elapsed < splitChildSpawnAnimationDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / splitChildSpawnAnimationDuration);
            float eased = 1f - Mathf.Pow(1f - progress, 3f);
            float overshoot = 1f + Mathf.Sin(progress * Mathf.PI) * (splitChildSpawnOvershootScale - 1f);
            transform.localScale = targetScale * eased * overshoot;
            yield return null;
        }

        transform.localScale = targetScale;
        splitSpawnAnimationRoutine = null;
    }

    private void SpawnSplitChildren()
    {
        if (PoolManager.Instance == null) return;

        GameObject prefab = splitChildPrefab != null ? splitChildPrefab : GetOriginalPrefab();
        if (prefab == null)
        {
            Debug.LogWarning($"{name} cannot split because no child prefab or PoolItem original prefab is available.");
            return;
        }

        int childCount = Mathf.Max(0, splitCount);
        float angleStep = childCount > 0 ? 360f / childCount : 0f;

        for (int i = 0; i < childCount; i++)
        {
            float angle = angleStep * i * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * splitSpawnRadius;
            GameObject childObj = PoolManager.Instance.Spawn(prefab, MapBounds.ClampToMap(transform.position + offset), Quaternion.identity);
            if (childObj == null) continue;

            GreenSlimeEnemy childSlime = childObj.GetComponent<GreenSlimeEnemy>();

            if (childSlime != null)
            {
                childSlime.InitializeSplitChild(
                    currentMaxHealth * splitChildStatMultiplier,
                    currentDamage * splitChildStatMultiplier,
                    currentSpeed
                );
                childSlime.PlaySplitChildSpawnAnimation();
            }
            else
            {
                EnemyBase childEnemy = childObj.GetComponent<EnemyBase>();
                if (childEnemy != null)
                {
                    childEnemy.InitializeRuntimeStats(
                        currentMaxHealth * splitChildStatMultiplier,
                        currentDamage * splitChildStatMultiplier,
                        currentSpeed
                    );
                    childEnemy.SetRuntimeScaleMultiplier(splitChildScaleMultiplier);
                }
            }

            EventBus.Publish(new EnemySpawnedEvent { count = 1 });
        }
    }

    private void SpawnSplitParticles()
    {
        GameObject effectObj = new GameObject($"{name}_SplitParticles");
        effectObj.transform.position = transform.position;

        ParticleSystem particles = effectObj.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.playOnAwake = false;
        main.duration = 0.12f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.5f, 1f, 0.15f, 1f),
            new Color(0.08f, 0.8f, 0.18f, 1f)
        );
        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, 18)
        });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.18f;

        ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.material = GetEffectMaterial();
        renderer.sortingOrder = 30;

        particles.Play();
        Destroy(effectObj, 0.8f);
    }
}
