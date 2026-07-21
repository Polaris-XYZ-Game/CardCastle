using UnityEngine;
using UnityEngine.Serialization;
using CardCastle.Entity;

public enum PlayerAnimationStateType
{
    Idle,
    Move,
    Special,
    Dead
}

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public CharacterDataSO characterData;

    [Header("Runtime Data")]
    public float currentHealth;

    [Header("Formula Bases")]
    [SerializeField] private float baseMoveSpeed = 5f;
    [SerializeField] private float basePickupRange = 4f;

    [Header("Character Mechanic")]
    public Stat ExclusiveStat;
    [SerializeField] private int currentWeapons;

    [Header("Survival Stats")]
    public Stat MaxHealth;
    public Stat HealthRegen;
    public Stat Defense;
    public Stat Evasion;
    public Stat MoveSpeed;

    [Header("Combat Stats")]
    public Stat PhysicalDamage;
    [FormerlySerializedAs("MagicDamage")]
    public Stat ElementalDamage;
    public Stat DamageBonus;
    public Stat FlowRate;
    public Stat Luck;

    [Header("Secondary Stats")]
    public Stat ExperienceGain;
    public Stat ItemPrice;
    public Stat RefreshPrice;
    public Stat PickupRange;
    public Stat EnemyDamage;
    public Stat EnemyHealth;
    public Stat EnemySpeed;
    public Stat EnemyCount;
    public Stat BossDamageBonus;
    public Stat FruitRecovery;

    [Header("Animation State Machine")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer visualSpriteRenderer;
    [SerializeField] private string idleStateName = "Idle";
    [SerializeField] private string moveStateName = "Move";
    [SerializeField] private string deadStateName = "Dead";
    [SerializeField] private float movementAnimationThreshold = 0.01f;
    [SerializeField] private float animationCrossFadeDuration = 0.08f;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private bool isDead = false;
    private float healthRegenProgress = 0f;
    private PlayerAnimationStateMachine animationStateMachine;
    private SpriteRenderer[] movementBoundsRenderers;

    public Vector2 MoveInput => moveInput;
    public bool IsDead => isDead;
    public string ExclusiveStatName => characterData != null ? characterData.exclusiveStatName : string.Empty;
    public Sprite ExclusiveStatIcon => characterData != null ? characterData.exclusiveStatIcon : null;
    public Sprite ExclusiveResourceIcon => characterData != null ? characterData.exclusiveResourceIcon : null;
    public CharacterMechanicType CharacterMechanic => characterData != null
        ? characterData.characterMechanic
        : CharacterMechanicType.None;
    public int CurrentWeapons => currentWeapons;
    public int MaxHealthUnits => Mathf.Max(1, Mathf.FloorToInt(PlayerStatFormulas.GetStatValue(MaxHealth)));
    public bool IsFullHealth => currentHealth >= MaxHealthUnits;
    public int FruitRecoveryAmount => Mathf.Max(0, Mathf.RoundToInt(PlayerStatFormulas.GetStatValue(FruitRecovery)));
    public float ActualMoveSpeed => PlayerStatFormulas.CalculateMoveSpeed(baseMoveSpeed, PlayerStatFormulas.GetStatValue(MoveSpeed));
    public float ActualPickupRange => PlayerStatFormulas.CalculatePickupRange(basePickupRange, PlayerStatFormulas.GetStatValue(PickupRange));
    public int MaxBattleWeapons => IsArmMaster && ExclusiveStat != null
        ? Mathf.Max(0, Mathf.FloorToInt(ExclusiveStat.Value))
        : 0;
    public bool IsArmMaster => CharacterMechanic == CharacterMechanicType.ArmMaster;
    public PlayerAnimationStateType CurrentAnimationState => animationStateMachine != null
        ? animationStateMachine.CurrentStateType
        : PlayerAnimationStateType.Idle;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        InitializeStats();
        InitializeAnimationStateMachine();
    }

    private void OnEnable()
    {
        EventBus.Subscribe<WaveStartedEvent>(OnWaveStarted);
        EventBus.Subscribe<WaveEndedEvent>(OnWaveEnded);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<WaveStartedEvent>(OnWaveStarted);
        EventBus.Unsubscribe<WaveEndedEvent>(OnWaveEnded);
        animationStateMachine?.Reset();
    }

    private void InitializeStats()
    {
        MaxHealth = new Stat(characterData.maxHealth);
        HealthRegen = new Stat(characterData.healthRegen);
        Defense = new Stat(characterData.defense);
        Evasion = new Stat(characterData.evasion);
        MoveSpeed = new Stat(characterData.moveSpeed);

        PhysicalDamage = new Stat(characterData.physicalDamage);
        ElementalDamage = new Stat(characterData.elementalDamage);
        DamageBonus = new Stat(characterData.damageBonus);
        FlowRate = new Stat(characterData.flowRate);
        Luck = new Stat(characterData.luck);

        ExperienceGain = new Stat(characterData.experienceGain);
        ItemPrice = new Stat(characterData.itemPrice);
        RefreshPrice = new Stat(characterData.refreshPrice);
        PickupRange = new Stat(characterData.pickupRange);
        EnemyDamage = new Stat(characterData.enemyDamage);
        EnemyHealth = new Stat(characterData.enemyHealth);
        EnemySpeed = new Stat(characterData.enemySpeed);
        EnemyCount = new Stat(characterData.enemyCount);
        BossDamageBonus = new Stat(characterData.bossDamageBonus);
        FruitRecovery = new Stat(characterData.fruitRecovery);
        ExclusiveStat = new Stat(characterData.exclusiveStatBaseValue);
        currentWeapons = 0;
        healthRegenProgress = 0f;

        currentHealth = MaxHealthUnits;
    }

    private void InitializeAnimationStateMachine()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (visualSpriteRenderer == null)
        {
            visualSpriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        movementBoundsRenderers = GetComponentsInChildren<SpriteRenderer>();

        animationStateMachine = new PlayerAnimationStateMachine(
            animator,
            this,
            idleStateName,
            moveStateName,
            deadStateName,
            movementAnimationThreshold,
            animationCrossFadeDuration
        );
    }

    public PlayerSaveData CaptureSaveData()
    {
        return new PlayerSaveData
        {
            currentHealth = currentHealth
        };
    }

    public void RestoreSaveData(PlayerSaveData data)
    {
        if (data == null) return;

        isDead = false;
        healthRegenProgress = 0f;
        currentHealth = Mathf.Clamp(data.currentHealth, 1f, MaxHealthUnits);
        ReleaseAnimationLock();
        SetAnimationState(PlayerAnimationStateType.Idle);
        EventBus.Publish(new PlayerStatsChangedEvent());
        PublishCharacterResourceChanged();
    }

    private void Update()
    {
        HandleInput();
        RegenResources();
        animationStateMachine.Tick(Time.deltaTime);
    }

    private void FixedUpdate()
    {
        HandleMovement();
    }

    private void HandleInput()
    {
        moveInput.x = Input.GetAxisRaw("Horizontal");
        moveInput.y = Input.GetAxisRaw("Vertical");
        moveInput.Normalize();
    }

    private void HandleMovement()
    {
        Vector2 nextPosition = rb.position + moveInput * ActualMoveSpeed * Time.fixedDeltaTime;
        GetVisualBoundsOffsets(out Vector2 minOffset, out Vector2 maxOffset);
        Vector2 clampedPosition = MapBounds.ClampToMap(nextPosition, minOffset, maxOffset);

        rb.velocity = Vector2.zero;
        rb.MovePosition(clampedPosition);
    }

    private void GetVisualBoundsOffsets(out Vector2 minOffset, out Vector2 maxOffset)
    {
        Bounds visualBounds = default;
        bool hasBounds = false;

        if (movementBoundsRenderers == null || movementBoundsRenderers.Length == 0)
        {
            movementBoundsRenderers = GetComponentsInChildren<SpriteRenderer>();
        }

        for (int i = 0; i < movementBoundsRenderers.Length; i++)
        {
            if (movementBoundsRenderers[i] == null || !movementBoundsRenderers[i].enabled) continue;

            if (!hasBounds)
            {
                visualBounds = movementBoundsRenderers[i].bounds;
                hasBounds = true;
            }
            else
            {
                visualBounds.Encapsulate(movementBoundsRenderers[i].bounds);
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

    private void RegenResources()
    {
        int maxHealth = MaxHealthUnits;
        if (currentHealth < maxHealth)
        {
            healthRegenProgress += PlayerStatFormulas.CalculateHealthRegenPerSecond(
                PlayerStatFormulas.GetStatValue(HealthRegen)
            ) * Time.deltaTime;

            int healAmount = Mathf.FloorToInt(healthRegenProgress);
            if (healAmount > 0)
            {
                currentHealth = Mathf.Min(Mathf.Floor(currentHealth) + healAmount, maxHealth);
                healthRegenProgress -= healAmount;
            }
        }
        else
        {
            currentHealth = maxHealth;
            healthRegenProgress = 0f;
        }

    }

    public void InitializeBattleCharacterResources()
    {
        currentHealth = MaxHealthUnits;
        healthRegenProgress = 0f;
        currentWeapons = IsArmMaster ? MaxBattleWeapons : 0;
        EventBus.Publish(new PlayerStatsChangedEvent());
        PublishCharacterResourceChanged();
        EventBus.Publish(new PlayerBattleResourcesInitializedEvent { player = this });
    }

    public void ClearBattleCharacterResources()
    {
        if (currentWeapons == 0) return;

        currentWeapons = 0;
        PublishCharacterResourceChanged();
    }

    public bool HasWeapons(int amount)
    {
        if (!IsArmMaster) return false;

        return currentWeapons >= Mathf.Max(0, amount);
    }

    public bool TryConsumeWeapons(int amount)
    {
        int safeAmount = Mathf.Max(0, amount);
        if (!IsArmMaster || currentWeapons < safeAmount)
        {
            return false;
        }

        currentWeapons -= safeAmount;
        PublishCharacterResourceChanged();
        return true;
    }

    public void AddWeapons(int amount)
    {
        if (!IsArmMaster) return;

        int safeAmount = Mathf.Max(0, amount);
        if (safeAmount == 0) return;

        currentWeapons += safeAmount;
        PublishCharacterResourceChanged();
    }

    private void OnWaveStarted(WaveStartedEvent evt)
    {
        InitializeBattleCharacterResources();
    }

    private void OnWaveEnded(WaveEndedEvent evt)
    {
        ClearBattleCharacterResources();
    }

    public void PublishCharacterResourceChanged()
    {
        EventBus.Publish(new PlayerCharacterResourceChangedEvent
        {
            player = this,
            characterMechanic = CharacterMechanic,
            currentValue = currentWeapons,
            maxValue = MaxBattleWeapons
        });
    }

    public void SetAnimationState(PlayerAnimationStateType stateType, string overrideStateName = null, float lockDuration = 0f)
    {
        animationStateMachine?.SetState(stateType, overrideStateName, lockDuration);
    }

    public bool PlaySpecialAnimation(string stateName, float lockDuration = 0.25f)
    {
        return animationStateMachine != null
            && animationStateMachine.SetState(PlayerAnimationStateType.Special, stateName, lockDuration);
    }

    public void ReleaseAnimationLock()
    {
        animationStateMachine?.ReleaseLock();
    }

    public void TakeDamage(float incomingDamage)
    {
        if (isDead) return;
        if (incomingDamage <= 0f) return;

        float evasionCapBonus = ItemManager.Instance != null ? ItemManager.Instance.EvasionCapBonusPercentPoints : 0f;
        if (Random.value < PlayerStatFormulas.CalculateEvasionChance(PlayerStatFormulas.GetStatValue(Evasion), evasionCapBonus))
        {
            return;
        }

        int actualDamage = Mathf.Max(1, Mathf.RoundToInt(PlayerStatFormulas.CalculateIncomingDamage(
            incomingDamage,
            PlayerStatFormulas.GetStatValue(Defense)
        )));
        currentHealth = Mathf.Max(0f, Mathf.Floor(currentHealth) - actualDamage);
        EventBus.Publish(new PlayerDamageEvent { damage = actualDamage });

        if (currentHealth <= 0)
        {
            if (ItemManager.Instance != null && ItemManager.Instance.TryPreventPlayerDeath(this))
            {
                EventBus.Publish(new PlayerStatsChangedEvent());
                return;
            }

            isDead = true;
            Die();
        }
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0) return;

        float oldHealth = currentHealth;
        currentHealth = Mathf.Min(Mathf.Floor(currentHealth) + amount, MaxHealthUnits);
        if (!Mathf.Approximately(oldHealth, currentHealth))
        {
            EventBus.Publish(new PlayerStatsChangedEvent());
        }
    }

    public void ClampCurrentHealthToMax()
    {
        currentHealth = Mathf.Min(Mathf.Floor(currentHealth), MaxHealthUnits);
    }

    public void ReviveWithHealth(int health)
    {
        isDead = false;
        currentHealth = Mathf.Clamp(health, 1, MaxHealthUnits);
        healthRegenProgress = 0f;
        ReleaseAnimationLock();
        EventBus.Publish(new PlayerStatsChangedEvent());
    }

    private void Die()
    {
        SetAnimationState(PlayerAnimationStateType.Dead, null, float.PositiveInfinity);
        Debug.Log("Player died.");
        EventBus.Publish(new PlayerDiedEvent());
    }

    private void UpdateFacing(Vector2 direction)
    {
        if (visualSpriteRenderer == null || Mathf.Abs(direction.x) <= 0.01f) return;

        visualSpriteRenderer.flipX = direction.x < 0f;
    }

    private sealed class PlayerAnimationStateMachine
    {
        private readonly Animator animator;
        private readonly PlayerController owner;
        private readonly PlayerAnimationState idleState;
        private readonly PlayerAnimationState moveState;
        private readonly PlayerAnimationState specialState;
        private readonly PlayerAnimationState deadState;
        private readonly float movementThresholdSqr;

        private PlayerAnimationState currentState;
        private float lockTimer;

        public PlayerAnimationStateType CurrentStateType => currentState != null ? currentState.StateType : PlayerAnimationStateType.Idle;
        private bool IsLocked => lockTimer > 0f || float.IsPositiveInfinity(lockTimer);

        public PlayerAnimationStateMachine(
            Animator animator,
            PlayerController owner,
            string idleStateName,
            string moveStateName,
            string deadStateName,
            float movementThreshold,
            float crossFadeDuration)
        {
            this.animator = animator;
            this.owner = owner;
            movementThresholdSqr = movementThreshold * movementThreshold;

            idleState = new PlayerAnimationState(PlayerAnimationStateType.Idle, idleStateName, crossFadeDuration);
            moveState = new PlayerAnimationState(PlayerAnimationStateType.Move, moveStateName, crossFadeDuration);
            specialState = new PlayerAnimationState(PlayerAnimationStateType.Special, string.Empty, crossFadeDuration);
            deadState = new PlayerAnimationState(PlayerAnimationStateType.Dead, deadStateName, crossFadeDuration);

            currentState = idleState;
            currentState.Enter(animator, false);
        }

        public void Tick(float deltaTime)
        {
            owner.UpdateFacing(owner.moveInput);

            if (IsLocked)
            {
                if (!float.IsPositiveInfinity(lockTimer))
                {
                    lockTimer -= deltaTime;
                }

                if (IsLocked) return;
            }

            PlayerAnimationStateType targetStateType = owner.moveInput.sqrMagnitude > movementThresholdSqr
                ? PlayerAnimationStateType.Move
                : PlayerAnimationStateType.Idle;

            SetState(targetStateType);
        }

        public bool SetState(PlayerAnimationStateType stateType, string overrideStateName = null, float lockDuration = 0f)
        {
            if (animator == null) return false;
            if (IsLocked && stateType != PlayerAnimationStateType.Dead) return false;

            PlayerAnimationState nextState = GetState(stateType);
            if (nextState == null) return false;

            nextState.OverrideStateName = overrideStateName;
            bool stateChanged = currentState != nextState;
            bool forceRestart = stateChanged || stateType == PlayerAnimationStateType.Special || stateType == PlayerAnimationStateType.Dead;

            if (stateChanged)
            {
                currentState?.Exit(animator);
                currentState = nextState;
            }

            if (stateChanged || forceRestart)
            {
                currentState.Enter(animator, forceRestart);
            }

            lockTimer = Mathf.Max(0f, lockDuration);
            return true;
        }

        public void ReleaseLock()
        {
            lockTimer = 0f;
        }

        public void Reset()
        {
            lockTimer = 0f;
            currentState = idleState;
        }

        private PlayerAnimationState GetState(PlayerAnimationStateType stateType)
        {
            switch (stateType)
            {
                case PlayerAnimationStateType.Idle:
                    return idleState;
                case PlayerAnimationStateType.Move:
                    return moveState;
                case PlayerAnimationStateType.Special:
                    return specialState;
                case PlayerAnimationStateType.Dead:
                    return deadState;
                default:
                    return idleState;
            }
        }
    }

    private sealed class PlayerAnimationState
    {
        private readonly string defaultStateName;
        private readonly float crossFadeDuration;
        private int currentStateHash;

        public PlayerAnimationStateType StateType { get; }
        public string OverrideStateName { get; set; }

        public PlayerAnimationState(PlayerAnimationStateType stateType, string defaultStateName, float crossFadeDuration)
        {
            StateType = stateType;
            this.defaultStateName = defaultStateName;
            this.crossFadeDuration = crossFadeDuration;
        }

        public void Enter(Animator animator, bool forceRestart)
        {
            if (animator == null) return;

            string stateName = string.IsNullOrEmpty(OverrideStateName) ? defaultStateName : OverrideStateName;
            if (string.IsNullOrEmpty(stateName)) return;

            int stateHash = Animator.StringToHash(stateName);
            if (!animator.HasState(0, stateHash)) return;
            if (!forceRestart && currentStateHash == stateHash) return;

            animator.CrossFade(stateHash, crossFadeDuration, 0, 0f);
            currentStateHash = stateHash;
        }

        public void Exit(Animator animator)
        {
            OverrideStateName = null;
        }
    }
}
