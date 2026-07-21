using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
using CardCastle.Entity;
using CardCastle.UI;
using CardCastle.UI.PrepPhase;

public class GameManager : EagerSingleton<GameManager>
{
    private bool isRunEnded = false;

    private Canvas gameOverCanvas;
    private GameObject gameOverPanel;
    private Canvas victoryCanvas;
    private GameObject victoryPanel;

    protected override void Awake()
    {
        base.Awake();
        CreateGameOverUI();
        CreateVictoryUI();
    }

    private void Start()
    {
        _ = BattleFeedbackManager.Instance;

        if (SaveGameService.ConsumeContinueRequest())
        {
            SaveGameData saveData = SaveGameService.Load();
            if (saveData != null)
            {
                RestoreSavedRun(saveData);
                return;
            }
        }

        StartBattleFromCheckpoint(0, true);
    }

    private void OnEnable()
    {
        EventBus.Subscribe<StartNextWaveRequestedEvent>(OnStartNextWaveRequested);
        EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        EventBus.Subscribe<WaveEndedEvent>(OnWaveEnded);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<StartNextWaveRequestedEvent>(OnStartNextWaveRequested);
        EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
        EventBus.Unsubscribe<WaveEndedEvent>(OnWaveEnded);
    }

    private void OnStartNextWaveRequested(StartNextWaveRequestedEvent evt)
    {
        if (isRunEnded) return;

        int nextWaveIndex = WaveManager.Instance.currentWaveIndex + 1;
        Debug.Log($"[GameManager] 接收到战备继续请求，命令 WaveManager 开启第 {nextWaveIndex + 1} 波!");

        StartBattleFromCheckpoint(nextWaveIndex, true);
    }

    private void StartBattleFromCheckpoint(int waveIndex, bool writeCheckpoint)
    {
        if (writeCheckpoint)
        {
            SaveGameService.SaveCurrentCheckpoint(SaveCheckpointType.BattleStart, waveIndex);
        }

        PrepareBattleStart();
        DeckManager.Instance.InitializeBattleDeck();
        HandManager.Instance.InitializeHand();
        WaveManager.Instance.StartWave(waveIndex);
    }

    private void RestoreSavedRun(SaveGameData saveData)
    {
        RestoreCoreSaveData(saveData);

        if (saveData.checkpointType == SaveCheckpointType.PrepPhase)
        {
            RestorePrepPhase(saveData);
            return;
        }

        StartBattleFromCheckpoint(saveData.waveIndex, false);
    }

    private void RestoreCoreSaveData(SaveGameData saveData)
    {
        if (WaveManager.Instance != null)
        {
            WaveManager.Instance.currentWaveIndex = Mathf.Max(0, saveData.waveIndex);
        }

        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.RestoreSaveData(saveData.level);
        }

        if (DeckManager.Instance != null)
        {
            DeckManager.Instance.RestoreSaveData(saveData.deck);
        }

        if (ItemManager.Instance != null)
        {
            ItemManager.Instance.RestoreSaveData(saveData.items);
        }

        PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
        if (player != null)
        {
            player.RestoreSaveData(saveData.player);
        }
    }

    private void RestorePrepPhase(SaveGameData saveData)
    {
        Time.timeScale = 0f;

        PrepPhaseUIManager prepPhase = FindObjectOfType<PrepPhaseUIManager>(true);
        if (prepPhase != null)
        {
            prepPhase.ShowPrepPhase(false);
        }

        ShopUIManager shop = FindObjectOfType<ShopUIManager>(true);
        if (shop != null)
        {
            shop.RestoreSaveData(saveData.shop);
        }

        RumorBoardUIManager rumorBoard = FindObjectOfType<RumorBoardUIManager>(true);
        if (rumorBoard != null)
        {
            rumorBoard.RestoreSaveData(saveData.rumors);
        }
    }

    private void PrepareBattleStart()
    {
        if (PoolManager.Instance != null)
        {
            PoolManager.Instance.DespawnAllActive();
        }

        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.ResetPlayerToBattleCenter();
        }
    }

    private void OnWaveEnded(WaveEndedEvent evt)
    {
        if (WaveManager.Instance != null && !WaveManager.Instance.HasNextWave)
        {
            OnRunWon();
        }

        StartCoroutine(CleanupBattleResidueAfterWaveEnd());
    }

    private IEnumerator CleanupBattleResidueAfterWaveEnd()
    {
        yield return null;

        if (PoolManager.Instance != null)
        {
            PoolManager.Instance.DespawnAllActive();
        }
    }

    private void OnPlayerDied(PlayerDiedEvent evt)
    {
        if (isRunEnded) return;

        isRunEnded = true;
        SaveGameService.DeleteSave();
        Time.timeScale = 0f;
        ShowGameOverUI();
    }

    private void OnRunWon()
    {
        if (isRunEnded) return;

        isRunEnded = true;
        SaveGameService.DeleteSave();
        Time.timeScale = 0f;
        ShowVictoryUI();
    }

    private void CreateGameOverUI()
    {
        GameObject canvasObj = new GameObject("RuntimeGameOverCanvas");
        gameOverCanvas = canvasObj.AddComponent<Canvas>();
        gameOverCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        gameOverCanvas.sortingOrder = 1000;

        canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject panelObj = new GameObject("GameOverPanel");
        panelObj.transform.SetParent(canvasObj.transform, false);
        Image panelImage = panelObj.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.85f);

        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Font builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (builtinFont == null)
        {
            builtinFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        GameObject titleObj = CreateText("Title", "GAME OVER", 42, builtinFont, panelObj.transform);
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.62f);
        titleRect.anchorMax = new Vector2(0.5f, 0.62f);
        titleRect.sizeDelta = new Vector2(520f, 80f);
        titleRect.anchoredPosition = Vector2.zero;

        GameObject hintObj = CreateText("Hint", "本轮测试已结束", 24, builtinFont, panelObj.transform);
        RectTransform hintRect = hintObj.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0.5f, 0.52f);
        hintRect.anchorMax = new Vector2(0.5f, 0.52f);
        hintRect.sizeDelta = new Vector2(520f, 50f);
        hintRect.anchoredPosition = Vector2.zero;

        GameObject buttonObj = new GameObject("RestartButton");
        buttonObj.transform.SetParent(panelObj.transform, false);
        Image buttonImage = buttonObj.AddComponent<Image>();
        buttonImage.color = new Color(0.92f, 0.92f, 0.92f, 1f);
        Button restartButton = buttonObj.AddComponent<Button>();
        restartButton.targetGraphic = buttonImage;
        restartButton.onClick.AddListener(RestartCurrentScene);

        RectTransform buttonRect = buttonObj.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.4f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.4f);
        buttonRect.sizeDelta = new Vector2(220f, 54f);
        buttonRect.anchoredPosition = Vector2.zero;

        GameObject buttonTextObj = CreateText("RestartText", "重新开始", 26, builtinFont, buttonObj.transform);
        RectTransform buttonTextRect = buttonTextObj.GetComponent<RectTransform>();
        buttonTextRect.anchorMin = Vector2.zero;
        buttonTextRect.anchorMax = Vector2.one;
        buttonTextRect.offsetMin = Vector2.zero;
        buttonTextRect.offsetMax = Vector2.zero;

        gameOverPanel = panelObj;
        gameOverPanel.SetActive(false);
    }

    private void CreateVictoryUI()
    {
        GameObject canvasObj = new GameObject("RuntimeVictoryCanvas");
        victoryCanvas = canvasObj.AddComponent<Canvas>();
        victoryCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        victoryCanvas.sortingOrder = 1001;

        canvasObj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject panelObj = new GameObject("VictoryPanel");
        panelObj.transform.SetParent(canvasObj.transform, false);
        Image panelImage = panelObj.AddComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.85f);

        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Font builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (builtinFont == null)
        {
            builtinFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        GameObject titleObj = CreateText("Title", "胜利", 42, builtinFont, panelObj.transform);
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.62f);
        titleRect.anchorMax = new Vector2(0.5f, 0.62f);
        titleRect.sizeDelta = new Vector2(520f, 80f);
        titleRect.anchoredPosition = Vector2.zero;

        GameObject hintObj = CreateText("Hint", "已完成最后一层", 24, builtinFont, panelObj.transform);
        RectTransform hintRect = hintObj.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0.5f, 0.52f);
        hintRect.anchorMax = new Vector2(0.5f, 0.52f);
        hintRect.sizeDelta = new Vector2(520f, 50f);
        hintRect.anchoredPosition = Vector2.zero;

        GameObject buttonObj = new GameObject("ReturnTitleButton");
        buttonObj.transform.SetParent(panelObj.transform, false);
        Image buttonImage = buttonObj.AddComponent<Image>();
        buttonImage.color = new Color(0.92f, 0.92f, 0.92f, 1f);
        Button returnTitleButton = buttonObj.AddComponent<Button>();
        returnTitleButton.targetGraphic = buttonImage;
        returnTitleButton.onClick.AddListener(ReturnToTitle);

        RectTransform buttonRect = buttonObj.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.4f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.4f);
        buttonRect.sizeDelta = new Vector2(220f, 54f);
        buttonRect.anchoredPosition = Vector2.zero;

        GameObject buttonTextObj = CreateText("ReturnTitleText", "返回标题", 26, builtinFont, buttonObj.transform);
        RectTransform buttonTextRect = buttonTextObj.GetComponent<RectTransform>();
        buttonTextRect.anchorMin = Vector2.zero;
        buttonTextRect.anchorMax = Vector2.one;
        buttonTextRect.offsetMin = Vector2.zero;
        buttonTextRect.offsetMax = Vector2.zero;

        victoryPanel = panelObj;
        victoryPanel.SetActive(false);
    }

    private static GameObject CreateText(string name, string content, int fontSize, Font font, Transform parent)
    {
        GameObject textObj = new GameObject(name);
        textObj.transform.SetParent(parent, false);

        Text text = textObj.AddComponent<Text>();
        text.text = content;
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;

        RectTransform rect = textObj.GetComponent<RectTransform>();
        rect.localScale = Vector3.one;

        return textObj;
    }

    private void ShowGameOverUI()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
    }

    private void ShowVictoryUI()
    {
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }
    }

    private void RestartCurrentScene()
    {
        Time.timeScale = 1f;
        SceneTransitionManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void ReturnToTitle()
    {
        Time.timeScale = 1f;
        SceneTransitionManager.LoadScene("MainMenuScene");
    }
}
