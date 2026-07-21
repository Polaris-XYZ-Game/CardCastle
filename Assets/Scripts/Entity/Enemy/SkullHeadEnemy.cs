using UnityEngine;

public class SkullHeadEnemy : EnemyBase
{
    [Header("Skull Head Movement")]
    [SerializeField] private float alertDistance = 7f;
    [SerializeField] private float attackDistance = 2.1f;
    [SerializeField] private float wanderSpeedMultiplier = 0.35f;
    [SerializeField] private Vector2 wanderDirectionChangeInterval = new Vector2(1.2f, 2.4f);

    [Header("Skull Head Charge")]
    [SerializeField] private float chargeSpeed = 8.5f;
    [SerializeField] private float chargeWindupDuration = 0.35f;
    [SerializeField] private float chargeDuration = 0.28f;
    [SerializeField] private float chargeCooldown = 2.2f;

    [Header("Skull Head Animation")]
    [SerializeField] private Transform visualRoot;

    [Header("Debug")]
    [SerializeField] private bool drawDebugRanges = true;
    [SerializeField] private Color alertRangeColor = new Color(1f, 0.85f, 0f, 0.8f);
    [SerializeField] private Color attackRangeColor = new Color(1f, 0.15f, 0.05f, 0.9f);

    private bool hasAggro;
    private bool isWindingUp;
    private bool isCharging;
    private float windupTimer;
    private float chargeTimer;
    private float nextChargeTime;
    private float facingSign = 1f;
    private float wanderTimer;
    private Vector2 wanderDirection;
    private Vector2 chargeDirection;
    private Vector2 boundsMinOffset;
    private Vector2 boundsMaxOffset;
    private Vector3 visualBaseLocalPosition;
    private Quaternion visualBaseLocalRotation = Quaternion.identity;
    private Vector3 visualBaseLocalScale = Vector3.one;
    private EnemyPlayableAnimator playableAnimator;
    private SpriteRenderer[] visualSpriteRenderers;
    private bool facingMirrorApplied;
    private Vector3 lastMirroredLocalPosition;
    private Quaternion lastMirroredLocalRotation = Quaternion.identity;
    private SkullAnimationState currentAnimationState = SkullAnimationState.None;

    protected override bool UsesManagedMovement => false;

    protected override void Awake()
    {
        base.Awake();

        if (visualRoot != null)
        {
            visualBaseLocalPosition = visualRoot.localPosition;
            visualBaseLocalRotation = visualRoot.localRotation;
            visualBaseLocalScale = visualRoot.localScale;
            playableAnimator = visualRoot.GetComponent<EnemyPlayableAnimator>();
            visualSpriteRenderers = visualRoot.GetComponentsInChildren<SpriteRenderer>(true);
        }

        if (playableAnimator == null)
        {
            playableAnimator = GetComponentInChildren<EnemyPlayableAnimator>(true);
        }
    }

    private void LateUpdate()
    {
        ApplyFacingAnimationMirror();
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        hasAggro = false;
        isWindingUp = false;
        isCharging = false;
        windupTimer = 0f;
        chargeTimer = 0f;
        facingSign = 1f;
        nextChargeTime = Time.time;
        PickNewWanderDirection();
        ResetVisualPose();
        PlayAnimation(SkullAnimationState.Move, EnemyPlayableAnimator.MoveAnimationKey);
        GetMapBoundsOffsets(out boundsMinOffset, out boundsMaxOffset);
    }

    protected override void OnDisable()
    {
        currentAnimationState = SkullAnimationState.None;
        ResetVisualPose();
        base.OnDisable();
    }

    private void Update()
    {
        if (rb == null || !rb.simulated) return;

        PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
        Vector2 currentPos = transform.position;

        if (isWindingUp)
        {
            UpdateWindup(player);
            return;
        }

        if (isCharging)
        {
            Move(chargeDirection, chargeSpeed);
            chargeTimer -= Time.deltaTime;
            isCharging = chargeTimer > 0f;
            if (isCharging)
            {
                PlayAnimation(SkullAnimationState.Charge, EnemyPlayableAnimator.ChargeAnimationKey);
            }
            else
            {
                ResetVisualPose();
                PlayAnimation(SkullAnimationState.Move, EnemyPlayableAnimator.MoveAnimationKey);
            }
            return;
        }

        if (player == null)
        {
            Wander();
            return;
        }

        Vector2 toPlayer = (Vector2)player.transform.position - currentPos;
        float sqrDistance = toPlayer.sqrMagnitude;

        if (!hasAggro && sqrDistance <= alertDistance * alertDistance)
        {
            hasAggro = true;
        }

        if (!hasAggro)
        {
            Wander();
            return;
        }

        if (sqrDistance <= attackDistance * attackDistance && Time.time >= nextChargeTime)
        {
            StartWindup(toPlayer);
            return;
        }

        UpdateFacing(toPlayer);
        Move(toPlayer.normalized, currentSpeed);
        PlayAnimation(SkullAnimationState.Move, EnemyPlayableAnimator.MoveAnimationKey);
    }

    private void Wander()
    {
        wanderTimer -= Time.deltaTime;
        if (wanderTimer <= 0f)
        {
            PickNewWanderDirection();
        }

        UpdateFacing(wanderDirection);
        Move(wanderDirection, currentSpeed * wanderSpeedMultiplier);
        PlayAnimation(SkullAnimationState.Move, EnemyPlayableAnimator.MoveAnimationKey);
    }

    private void StartWindup(Vector2 toPlayer)
    {
        if (toPlayer.sqrMagnitude <= 0.0001f)
        {
            toPlayer = Vector2.up;
        }

        chargeDirection = toPlayer.normalized;
        UpdateFacing(chargeDirection);
        isWindingUp = true;
        windupTimer = Mathf.Max(0.01f, chargeWindupDuration);
        PlayAnimation(SkullAnimationState.Windup, EnemyPlayableAnimator.WindupAnimationKey);
    }

    private void UpdateWindup(PlayerController player)
    {
        if (player != null)
        {
            Vector2 toPlayer = (Vector2)player.transform.position - (Vector2)transform.position;
            if (toPlayer.sqrMagnitude > 0.0001f)
            {
                chargeDirection = toPlayer.normalized;
                UpdateFacing(chargeDirection);
            }
        }

        windupTimer -= Time.deltaTime;

        if (windupTimer <= 0f)
        {
            StartCharge();
        }
    }

    private void StartCharge()
    {
        isWindingUp = false;
        isCharging = true;
        chargeTimer = Mathf.Max(0.01f, chargeDuration);
        nextChargeTime = Time.time + chargeCooldown;
        PlayAnimation(SkullAnimationState.Charge, EnemyPlayableAnimator.ChargeAnimationKey);
    }

    private void PickNewWanderDirection()
    {
        wanderDirection = Random.insideUnitCircle.normalized;
        if (wanderDirection.sqrMagnitude <= 0.0001f)
        {
            wanderDirection = Vector2.right;
        }

        float minInterval = Mathf.Max(0.05f, Mathf.Min(wanderDirectionChangeInterval.x, wanderDirectionChangeInterval.y));
        float maxInterval = Mathf.Max(minInterval, Mathf.Max(wanderDirectionChangeInterval.x, wanderDirectionChangeInterval.y));
        wanderTimer = Random.Range(minInterval, maxInterval);
    }

    private void Move(Vector2 moveDirection, float speed)
    {
        if (moveDirection.sqrMagnitude <= 0.0001f || speed <= 0f) return;

        Vector3 nextPos = transform.position + (Vector3)(moveDirection.normalized * speed * Time.deltaTime);

        transform.position = MapBounds.ClampToMap(nextPos, boundsMinOffset, boundsMaxOffset);
    }

    private void UpdateFacing(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) > 0.05f)
        {
            facingSign = direction.x >= 0f ? 1f : -1f;
            SetVisualFlipX(facingSign < 0f);
        }
    }

    private void PlayAnimation(SkullAnimationState state, string animationKey)
    {
        if (currentAnimationState == state) return;

        currentAnimationState = state;
        if (playableAnimator != null)
        {
            playableAnimator.Play(animationKey);
        }
    }

    private void ResetVisualPose()
    {
        if (visualRoot == null) return;

        visualRoot.localPosition = visualBaseLocalPosition;
        visualRoot.localRotation = visualBaseLocalRotation;
        visualRoot.localScale = visualBaseLocalScale;
        SetVisualFlipX(facingSign < 0f);
    }

    private void ApplyFacingAnimationMirror()
    {
        if (visualRoot == null)
        {
            facingMirrorApplied = false;
            return;
        }

        if (facingSign >= 0f)
        {
            facingMirrorApplied = false;
            return;
        }

        if (facingMirrorApplied
            && (visualRoot.localPosition - lastMirroredLocalPosition).sqrMagnitude <= 0.000001f
            && Quaternion.Angle(visualRoot.localRotation, lastMirroredLocalRotation) <= 0.001f)
        {
            return;
        }

        Vector3 localPosition = visualRoot.localPosition;
        float mirroredX = visualBaseLocalPosition.x - (localPosition.x - visualBaseLocalPosition.x);
        visualRoot.localPosition = new Vector3(mirroredX, localPosition.y, localPosition.z);

        Vector3 localEuler = visualRoot.localEulerAngles;
        Vector3 baseEuler = visualBaseLocalRotation.eulerAngles;
        float zOffset = Mathf.DeltaAngle(baseEuler.z, localEuler.z);
        localEuler.z = baseEuler.z - zOffset;
        visualRoot.localRotation = Quaternion.Euler(localEuler);

        facingMirrorApplied = true;
        lastMirroredLocalPosition = visualRoot.localPosition;
        lastMirroredLocalRotation = visualRoot.localRotation;
    }

    private void SetVisualFlipX(bool flipX)
    {
        if (visualSpriteRenderers == null) return;

        for (int i = 0; i < visualSpriteRenderers.Length; i++)
        {
            if (visualSpriteRenderers[i] != null)
            {
                visualSpriteRenderers[i].flipX = flipX;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawDebugRanges) return;

        Gizmos.color = alertRangeColor;
        Gizmos.DrawWireSphere(transform.position, alertDistance);

        Gizmos.color = attackRangeColor;
        Gizmos.DrawWireSphere(transform.position, attackDistance);
    }

    private enum SkullAnimationState
    {
        None,
        Move,
        Windup,
        Charge
    }
}
