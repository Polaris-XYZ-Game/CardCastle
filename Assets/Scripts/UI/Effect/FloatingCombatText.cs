using UnityEngine;
using UnityEngine.UI;

public class FloatingCombatText : MonoBehaviour
{
    private RectTransform rectTransform;
    private Text text;
    private Vector3 moveOffset;
    private float duration;
    private float elapsed;
    private Color initialColor;
    private BattleFeedbackManager owner;

    public void Initialize(Vector3 offset, float lifetime)
    {
        rectTransform = GetComponent<RectTransform>();
        text = GetComponent<Text>();
        moveOffset = offset;
        duration = Mathf.Max(0.01f, lifetime);
        initialColor = text != null ? text.color : Color.white;
    }

    public void SetOwner(BattleFeedbackManager battleFeedbackManager)
    {
        owner = battleFeedbackManager;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / duration);

        if (rectTransform != null)
        {
            rectTransform.position += moveOffset * (Time.deltaTime / duration);
        }

        if (text != null)
        {
            Color color = initialColor;
            color.a = 1f - progress;
            text.color = color;
        }

        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (owner != null)
        {
            owner.UnregisterDamageText(this);
        }
    }
}
