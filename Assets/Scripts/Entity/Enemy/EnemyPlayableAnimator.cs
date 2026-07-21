using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public class EnemyPlayableAnimator : MonoBehaviour
{
    public const string MoveAnimationKey = "Move";
    public const string DeathAnimationKey = "Death";
    public const string WindupAnimationKey = "Windup";
    public const string ChargeAnimationKey = "Charge";

    [SerializeField] private string defaultAnimationKey = MoveAnimationKey;
    [SerializeField] private AnimationConfig[] animations;

    private Animator animator;
    private PlayableGraph graph;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        animator.runtimeAnimatorController = null;
    }

    private void OnEnable()
    {
        PlayMove();
    }

    private void OnDisable()
    {
        DestroyGraph();
    }

    private void OnDestroy()
    {
        DestroyGraph();
    }

    public void PlayDefault()
    {
        Play(defaultAnimationKey);
    }

    public void PlayMove()
    {
        Play(MoveAnimationKey);
    }

    public float PlayDeath(float playbackSpeed = 1f)
    {
        return PlayOneShot(DeathAnimationKey, playbackSpeed);
    }

    public bool Play(string animationKey)
    {
        if (!TryGetAnimation(animationKey, out AnimationConfig animation)) return false;

        PlayClip(animation.Clip, animation.PlaybackSpeed);
        return true;
    }

    public float PlayOneShot(string animationKey, float playbackSpeedMultiplier = 1f)
    {
        if (!TryGetAnimation(animationKey, out AnimationConfig animation)) return 0f;

        float actualSpeed = animation.PlaybackSpeed * Mathf.Max(0.0001f, playbackSpeedMultiplier);
        PlayClip(animation.Clip, actualSpeed);
        return animation.Clip.length / actualSpeed;
    }

    private void PlayClip(AnimationClip clip, float playbackSpeed)
    {
        if (clip == null || animator == null) return;

        DestroyGraph();

        graph = PlayableGraph.Create($"{name}_EnemyAnimation");
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

        AnimationClipPlayable clipPlayable = AnimationClipPlayable.Create(graph, clip);
        clipPlayable.SetTime(0f);
        clipPlayable.SetApplyFootIK(false);
        clipPlayable.SetApplyPlayableIK(false);
        clipPlayable.SetSpeed(Mathf.Max(0f, playbackSpeed));

        AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Animation", animator);
        output.SetSourcePlayable(clipPlayable);

        graph.Play();
        graph.Evaluate(0f);
    }

    private void DestroyGraph()
    {
        if (graph.IsValid())
        {
            graph.Destroy();
        }
    }

    private bool TryGetAnimation(string animationKey, out AnimationConfig animation)
    {
        if (animations != null)
        {
            for (int i = 0; i < animations.Length; i++)
            {
                if (animations[i] == null || animations[i].Clip == null) continue;
                if (animations[i].Key != animationKey) continue;

                animation = animations[i];
                return true;
            }
        }

        animation = null;
        return false;
    }

    [System.Serializable]
    private sealed class AnimationConfig
    {
        [SerializeField] private string key = MoveAnimationKey;
        [SerializeField] private AnimationClip clip = null;
        [SerializeField] private float playbackSpeed = 1f;

        public string Key => key;
        public AnimationClip Clip => clip;
        public float PlaybackSpeed => Mathf.Max(0.0001f, playbackSpeed);
    }
}
