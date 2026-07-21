using System.Collections;
using UnityEngine;

public class RedSlimeEnemy : SlimeEnemy
{
    [Header("Red Explosion")]
    [SerializeField] private float explosionDelay = 1.2f;
    [SerializeField] private float explosionRadius = 2.2f;
    [SerializeField] private float explosionDamage = 12f;
    [SerializeField] private float warningPulseScale = 1.16f;
    [SerializeField] private float warningRingLineWidth = 0.08f;
    [SerializeField] private float warningRingFlashSpeed = 9f;
    [SerializeField] private int warningRingSegments = 72;
    [SerializeField] private float explosionParticleLifetime = 1.1f;

    private GameObject warningRingObject;
    private LineRenderer warningRingRenderer;
    private EnemyPlayableAnimator playableAnimator;

    protected override void Awake()
    {
        base.Awake();
        playableAnimator = GetComponentInChildren<EnemyPlayableAnimator>(true);
    }

    protected override void OnDisable()
    {
        ClearWarningRing();
        base.OnDisable();
    }

    protected override IEnumerator BeforeDeathDespawnRoutine()
    {
        float elapsed = 0f;
        Vector3 startScale = transform.localScale;
        float deathAnimationDuration = playableAnimator != null ? playableAnimator.PlayDeath() : 0f;
        bool useClipAnimation = deathAnimationDuration > 0f;
        float warningDuration = useClipAnimation ? deathAnimationDuration : explosionDelay;

        CreateWarningRing();

        while (elapsed < warningDuration)
        {
            elapsed += Time.deltaTime;
            if (!useClipAnimation)
            {
                float pulse = 1f + Mathf.Sin(elapsed * 24f) * (warningPulseScale - 1f);
                transform.localScale = startScale * pulse;
            }

            UpdateWarningRing(elapsed);
            yield return null;
        }

        if (!useClipAnimation)
        {
            transform.localScale = startScale;
        }

        ClearWarningRing();
        SpawnExplosionParticles();
        DealExplosionDamage();
    }

    private void CreateWarningRing()
    {
        ClearWarningRing();

        warningRingObject = new GameObject($"{name}_ExplosionWarning");
        warningRingObject.transform.position = transform.position;

        warningRingRenderer = warningRingObject.AddComponent<LineRenderer>();
        warningRingRenderer.useWorldSpace = false;
        warningRingRenderer.loop = true;
        warningRingRenderer.positionCount = Mathf.Max(12, warningRingSegments);
        warningRingRenderer.widthMultiplier = warningRingLineWidth;
        warningRingRenderer.material = GetEffectMaterial();
        warningRingRenderer.sortingOrder = 20;

        int segmentCount = warningRingRenderer.positionCount;
        for (int i = 0; i < segmentCount; i++)
        {
            float angle = i / (float)segmentCount * Mathf.PI * 2f;
            warningRingRenderer.SetPosition(i, new Vector3(
                Mathf.Cos(angle) * explosionRadius,
                Mathf.Sin(angle) * explosionRadius,
                0f
            ));
        }
    }

    private void UpdateWarningRing(float elapsed)
    {
        if (warningRingObject == null || warningRingRenderer == null) return;

        warningRingObject.transform.position = transform.position;

        float flash = 0.35f + Mathf.Abs(Mathf.Sin(elapsed * warningRingFlashSpeed)) * 0.65f;
        Color color = new Color(1f, 0.08f, 0.02f, flash);
        warningRingRenderer.startColor = color;
        warningRingRenderer.endColor = color;
    }

    private void ClearWarningRing()
    {
        if (warningRingObject != null)
        {
            Destroy(warningRingObject);
            warningRingObject = null;
            warningRingRenderer = null;
        }
    }

    private void SpawnExplosionParticles()
    {
        GameObject effectObj = new GameObject($"{name}_ExplosionParticles");
        effectObj.transform.position = transform.position;

        ParticleSystem particles = effectObj.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.playOnAwake = false;
        main.duration = 0.18f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.65f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(explosionRadius * 2.4f, explosionRadius * 3.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.08f, 0.02f, 1f),
            new Color(1f, 0.62f, 0.08f, 1f)
        );
        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, 42)
        });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.12f;

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.86f, 0.18f), 0f),
                new GradientColorKey(new Color(1f, 0.1f, 0.02f), 0.45f),
                new GradientColorKey(new Color(0.18f, 0.02f, 0.01f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.75f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLifetime.color = gradient;

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particles.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.6f),
            new Keyframe(0.15f, 1.35f),
            new Keyframe(1f, 0.1f)
        );
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.material = GetEffectMaterial();
        renderer.sortingOrder = 30;

        particles.Play();
        Destroy(effectObj, explosionParticleLifetime);
    }

    private void DealExplosionDamage()
    {
        PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
        if (player == null) return;

        Vector2 offset = player.transform.position - transform.position;
        if (offset.sqrMagnitude <= explosionRadius * explosionRadius)
        {
            player.TakeDamage(explosionDamage);
        }
    }
}
