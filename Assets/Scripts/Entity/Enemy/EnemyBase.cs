using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class EnemyBase : MonoBehaviour
{
    public EnemyDataSO enemyData;

    [Header("运行时数据 (Debug)")]
    protected float currentHealth;
    protected float currentMaxHealth;
    protected float currentSpeed;
    protected float currentDamage;

    protected Rigidbody2D rb;
    private SpriteRenderer[] spriteRenderers;
    private Collider2D[] colliders;
    private Coroutine hitFlashRoutine;
    private Coroutine deathRoutine;
    private Vector3 baseScale;
    private bool isDying = false;
    private const float FacingMovementThreshold = 0.001f;

    private float lastAttackTime;

    protected virtual bool UsesManagedMovement => true;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        colliders = GetComponents<Collider2D>();
        baseScale = transform.localScale;
        rb.isKinematic = true;
    }

    protected virtual void OnEnable()
    {
        isDying = false;
        currentMaxHealth = Mathf.Max(1f, enemyData.maxHealth);
        currentHealth = currentMaxHealth;
        currentSpeed = enemyData.moveSpeed;
        currentDamage = Mathf.Max(1f, enemyData.damage);
        lastAttackTime = 0f;

        transform.localScale = baseScale;
        SetSpriteFlipX(false);
        rb.simulated = true;
        RestoreSpriteColors();
        SetCollidersEnabled(true);

        if (UsesManagedMovement && EnemyManager.Instance != null)
        {
            EnemyManager.Instance.RegisterEnemy(this, currentSpeed);
        }

        EventBus.Subscribe<WaveEndedEvent>(OnWaveEnded);
    }

    protected virtual void OnDisable()
    {
        if (hitFlashRoutine != null)
        {
            StopCoroutine(hitFlashRoutine);
            hitFlashRoutine = null;
        }

        if (deathRoutine != null)
        {
            StopCoroutine(deathRoutine);
            deathRoutine = null;
        }

        EnemyManager enemyManager = EnemyManager.ExistingInstance;
        if (enemyManager != null)
        {
            enemyManager.UnregisterEnemy(this);
        }

        RestoreSpriteColors();
        EventBus.Unsubscribe<WaveEndedEvent>(OnWaveEnded);
    }

    private void OnWaveEnded(WaveEndedEvent evt)
    {
        PoolManager.Instance.Despawn(gameObject);
    }

    public virtual void TakeDamage(float incomingDamage)
    {
        if (isDying) return;

        float actualDamage = incomingDamage > 0f ? Mathf.Max(1f, incomingDamage) : 0f;
        currentHealth -= actualDamage;

        EventBus.Publish(new EnemyDamagedEvent
        {
            enemy = this,
            damage = actualDamage,
            hitPos = transform.position
        });

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    protected virtual void Die()
    {
        if (isDying) return;
        isDying = true;

        EventBus.Publish(new EnemyDiedEvent
        {
            expReward = enemyData.expReward,
            coinReward = enemyData.coinReward,
            deathPos = transform.position,
            enemyType = enemyData.enemyType
        });

        EnemyManager enemyManager = EnemyManager.ExistingInstance;
        if (enemyManager != null)
        {
            enemyManager.UnregisterEnemy(this);
        }

        if (hitFlashRoutine != null)
        {
            StopCoroutine(hitFlashRoutine);
            hitFlashRoutine = null;
        }

        RestoreSpriteColors();
        SetCollidersEnabled(false);
        rb.simulated = false;
        OnDeathStarted();
        deathRoutine = StartCoroutine(DeathRoutine());
    }

    protected virtual void OnDeathStarted() { }

    protected virtual void OnTriggerStay2D(Collider2D other)
    {
        if (isDying) return;

        if (other.CompareTag("Player") && Time.time >= lastAttackTime + enemyData.attackCooldown)
        {
            if (PlayerManager.Instance != null && PlayerManager.Instance.player != null)
            {
                PlayerManager.Instance.player.TakeDamage(currentDamage);
                lastAttackTime = Time.time;
            }
        }
    }

    public void InitializeDifficulty(float hpMult, float dmgMult, float speedMult)
    {
        currentMaxHealth = Mathf.Max(1f, enemyData.maxHealth * hpMult);
        currentHealth = currentMaxHealth;
        currentDamage = Mathf.Max(1f, enemyData.damage * dmgMult);
        currentSpeed = enemyData.moveSpeed * speedMult;

        if (EnemyManager.Instance != null)
        {
            EnemyManager.Instance.UpdateEnemySpeed(this, currentSpeed);
        }
    }

    public void InitializeRuntimeStats(float maxHealth, float damage, float speed)
    {
        currentMaxHealth = Mathf.Max(1f, maxHealth);
        currentHealth = currentMaxHealth;
        currentDamage = Mathf.Max(0f, damage);
        currentSpeed = Mathf.Max(0f, speed);

        if (EnemyManager.Instance != null)
        {
            EnemyManager.Instance.UpdateEnemySpeed(this, currentSpeed);
        }
    }

    public void SetRuntimeScaleMultiplier(float scaleMultiplier)
    {
        transform.localScale = baseScale * Mathf.Max(0.01f, scaleMultiplier);

        if (EnemyManager.Instance != null)
        {
            EnemyManager.Instance.UpdateEnemyBoundsOffsets(this);
        }
    }

    public void UpdateManagedFacing(float horizontalMovement)
    {
        if (Mathf.Abs(horizontalMovement) <= FacingMovementThreshold) return;

        SetSpriteFlipX(horizontalMovement < 0f);
    }

    public void GetMapBoundsOffsets(out Vector2 minOffset, out Vector2 maxOffset)
    {
        Bounds visualBounds = default;
        bool hasBounds = false;

        if (spriteRenderers != null)
        {
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] == null || !spriteRenderers[i].enabled) continue;

                if (!hasBounds)
                {
                    visualBounds = spriteRenderers[i].bounds;
                    hasBounds = true;
                }
                else
                {
                    visualBounds.Encapsulate(spriteRenderers[i].bounds);
                }
            }
        }

        if (!hasBounds)
        {
            minOffset = Vector2.zero;
            maxOffset = Vector2.zero;
            return;
        }

        Vector2 origin = transform.position;
        minOffset = (Vector2)visualBounds.min - origin;
        maxOffset = (Vector2)visualBounds.max - origin;
    }

    public void PlayHitFlash(float duration = 0.08f, float tintStrength = 0.85f)
    {
        if (spriteRenderers == null || spriteRenderers.Length == 0 || isDying) return;

        if (hitFlashRoutine != null)
        {
            StopCoroutine(hitFlashRoutine);
            RestoreSpriteColors();
        }

        hitFlashRoutine = StartCoroutine(HitFlashRoutine(duration, tintStrength));
    }

    private System.Collections.IEnumerator HitFlashRoutine(float duration, float tintStrength)
    {
        Color flashColor = Color.Lerp(Color.white, new Color(1f, 0.2f, 0.2f, 1f), 1f - tintStrength);
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
            {
                spriteRenderers[i].color = flashColor;
            }
        }

        yield return new WaitForSeconds(duration);
        RestoreSpriteColors();
        hitFlashRoutine = null;
    }

    protected virtual System.Collections.IEnumerator DeathRoutine()
    {
        yield return BeforeDeathDespawnRoutine();

        float duration = 0.16f;
        float rotationSpeed = 900f;
        Vector3 startScale = transform.localScale;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, progress);
            yield return null;
        }

        deathRoutine = null;
        PoolManager.Instance.Despawn(gameObject);
    }

    protected virtual System.Collections.IEnumerator BeforeDeathDespawnRoutine()
    {
        yield break;
    }

    private void RestoreSpriteColors()
    {
        if (spriteRenderers == null) return;

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
            {
                spriteRenderers[i].color = Color.white;
            }
        }
    }

    private void SetSpriteFlipX(bool flipX)
    {
        if (spriteRenderers == null) return;

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] != null)
            {
                spriteRenderers[i].flipX = flipX;
            }
        }
    }

    private void SetCollidersEnabled(bool enabled)
    {
        if (colliders == null) return;

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null)
            {
                colliders[i].enabled = enabled;
            }
        }
    }
}
