using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BattleFeedbackManager : EagerSingleton<BattleFeedbackManager>
{
    private Canvas overlayCanvas;
    private Camera cachedMainCamera;
    private Font builtinFont;
    private readonly List<FloatingCombatText> activeDamageTexts = new List<FloatingCombatText>();

    protected override void Awake()
    {
        base.Awake();
        cachedMainCamera = Camera.main;

        builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (builtinFont == null)
        {
            builtinFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        CreateOverlayCanvas();
    }

    private void OnEnable()
    {
        EventBus.Subscribe<EnemyDamagedEvent>(OnEnemyDamaged);
        EventBus.Subscribe<WaveEndedEvent>(OnWaveEnded);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<EnemyDamagedEvent>(OnEnemyDamaged);
        EventBus.Unsubscribe<WaveEndedEvent>(OnWaveEnded);
        ClearDamageTexts();
    }

    private void OnEnemyDamaged(EnemyDamagedEvent evt)
    {
        if (evt.enemy != null)
        {
            evt.enemy.PlayHitFlash();
        }

        ShowDamageText(evt.hitPos, Mathf.RoundToInt(evt.damage));
    }

    private void OnWaveEnded(WaveEndedEvent evt)
    {
        ClearDamageTexts();
    }

    private void CreateOverlayCanvas()
    {
        if (overlayCanvas != null) return;

        GameObject canvasObj = new GameObject("RuntimeBattleFeedbackCanvas");
        overlayCanvas = canvasObj.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = -1;
        canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObj.AddComponent<GraphicRaycaster>();
    }

    private void ShowDamageText(Vector2 worldPos, int damage)
    {
        if (overlayCanvas == null || builtinFont == null) return;

        Camera cam = cachedMainCamera != null ? cachedMainCamera : Camera.main;
        if (cam == null) return;

        Vector3 screenPos = cam.WorldToScreenPoint(worldPos + Vector2.up * 0.75f);
        if (screenPos.z < 0f) return;

        GameObject textObj = new GameObject("DamageText");
        textObj.transform.SetParent(overlayCanvas.transform, false);

        Text text = textObj.AddComponent<Text>();
        text.font = builtinFont;
        text.fontSize = 26;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1f, 0.92f, 0.35f, 1f);
        text.text = damage.ToString();

        RectTransform rect = textObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(120f, 40f);
        rect.position = screenPos;

        FloatingCombatText motion = textObj.AddComponent<FloatingCombatText>();
        motion.Initialize(new Vector3(Random.Range(-18f, 18f), Random.Range(42f, 64f), 0f), 0.45f);
        motion.SetOwner(this);
        activeDamageTexts.Add(motion);
    }

    public void UnregisterDamageText(FloatingCombatText text)
    {
        if (text == null) return;
        activeDamageTexts.Remove(text);
    }

    private void ClearDamageTexts()
    {
        for (int i = activeDamageTexts.Count - 1; i >= 0; i--)
        {
            FloatingCombatText text = activeDamageTexts[i];
            if (text == null) continue;
            Destroy(text.gameObject);
        }

        activeDamageTexts.Clear();
    }
}
