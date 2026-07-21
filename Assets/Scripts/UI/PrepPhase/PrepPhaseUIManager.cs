using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardCastle.UI.PrepPhase
{
    public class PrepPhaseUIManager : MonoBehaviour
    {
        [Header("Main Panels")]
        public GameObject canvasGroup;
        public GameObject shopTabContent;
        public GameObject deckTabContent;

        [Header("Animation Settings")]
        public float fadeDuration = 0.3f;
        private CanvasGroup uiAlphaGroup;

        [Header("Top Bar Assets")]
        public Button shopTabBtn;
        public Button deckTabBtn;
        public Button continueBtn;

        [Header("Status Text")]
        public TextMeshProUGUI hierarchyText;
        public string hierarchyTextFormat = "{0}";

        private RumorBoardUIManager rumorBoardUIManager;
        private PrepPhaseSelectableVisual shopTabVisual;
        private PrepPhaseSelectableVisual deckTabVisual;

        private void Awake()
        {
            if (canvasGroup != null)
            {
                uiAlphaGroup = canvasGroup.GetComponent<CanvasGroup>();
                if (uiAlphaGroup == null)
                {
                    uiAlphaGroup = canvasGroup.AddComponent<CanvasGroup>();
                }
            }

            rumorBoardUIManager = GetComponentInChildren<RumorBoardUIManager>(true);
            ApplyButtonVisuals();
        }

        public void ShowPrepPhase(bool writeCheckpoint = true)
        {
            if (uiAlphaGroup != null)
            {
                uiAlphaGroup.interactable = true;
                uiAlphaGroup.blocksRaycasts = false;
            }
            

            SwitchToShopTab();
            RefreshStatusDisplay();
            canvasGroup.SetActive(true);
            if (rumorBoardUIManager != null)
            {
                rumorBoardUIManager.EnterPrepPhase();
            }

            if (uiAlphaGroup != null)
            {
                StopAllCoroutines();
                StartCoroutine(FadeInRoutine());
            }

            if (writeCheckpoint && WaveManager.Instance != null)
            {
                SaveGameService.SaveCurrentCheckpoint(SaveCheckpointType.PrepPhase, WaveManager.Instance.currentWaveIndex);
            }
        }

        public void HidePrepPhase()
        {
            if (uiAlphaGroup != null)
            {
                StopAllCoroutines();
                StartCoroutine(FadeOutRoutine());
            }
            else
            {
                canvasGroup.SetActive(false);
                FinishHideAndResume();
            }
        }

        private IEnumerator FadeInRoutine()
        {
            uiAlphaGroup.alpha = 0f;
            uiAlphaGroup.interactable = true;
            uiAlphaGroup.blocksRaycasts = false;

            float timer = 0f;
            while (timer < fadeDuration)
            {
                timer += Time.unscaledDeltaTime;
                uiAlphaGroup.alpha = Mathf.Lerp(0f, 1f, timer / fadeDuration);
                yield return null;
            }

            uiAlphaGroup.alpha = 1f;
            uiAlphaGroup.interactable = true;
            uiAlphaGroup.blocksRaycasts = true;
        }

        private IEnumerator FadeOutRoutine()
        {
            uiAlphaGroup.interactable = true;
            uiAlphaGroup.blocksRaycasts = false;

            float timer = 0f;
            while (timer < fadeDuration)
            {
                timer += Time.unscaledDeltaTime;
                uiAlphaGroup.alpha = Mathf.Lerp(1f, 0f, timer / fadeDuration);
                yield return null;
            }

            uiAlphaGroup.alpha = 0f;
            uiAlphaGroup.blocksRaycasts = false;
            canvasGroup.SetActive(false);
            FinishHideAndResume();
        }

        private void FinishHideAndResume()
        {
            Time.timeScale = 1f;
            Debug.Log("[PrepPhaseUIManager] 离开战备阶段，开始下一波。");
            EventBus.Publish(new StartNextWaveRequestedEvent());
        }

        private void OnEnable()
        {
            if (shopTabBtn) shopTabBtn.onClick.AddListener(SwitchToShopTab);
            if (deckTabBtn) deckTabBtn.onClick.AddListener(SwitchToDeckTab);
            if (continueBtn) continueBtn.onClick.AddListener(OnContinueClicked);

            EventBus.Subscribe<WaveEndedEvent>(OnWaveEnded);
            EventBus.Subscribe<WaveStartedEvent>(OnWaveStarted);
        }

        private void OnDisable()
        {
            if (shopTabBtn) shopTabBtn.onClick.RemoveListener(SwitchToShopTab);
            if (deckTabBtn) deckTabBtn.onClick.RemoveListener(SwitchToDeckTab);
            if (continueBtn) continueBtn.onClick.RemoveListener(OnContinueClicked);

            EventBus.Unsubscribe<WaveEndedEvent>(OnWaveEnded);
            EventBus.Unsubscribe<WaveStartedEvent>(OnWaveStarted);
        }

        private void OnWaveEnded(WaveEndedEvent evt)
        {
            if (WaveManager.Instance != null && !WaveManager.Instance.HasNextWave)
            {
                return;
            }

            Time.timeScale = 0f;
            ShowPrepPhase();
        }

        private void OnWaveStarted(WaveStartedEvent evt)
        {
            RefreshHierarchyDisplay();
        }

        private void SwitchToShopTab()
        {
            shopTabContent.SetActive(true);
            deckTabContent.SetActive(false);
            UpdateTabVisuals(true);
        }

        private void SwitchToDeckTab()
        {
            deckTabContent.SetActive(true);
            shopTabContent.SetActive(false);
            UpdateTabVisuals(false);
        }

        private void OnContinueClicked()
        {
            if (rumorBoardUIManager != null && rumorBoardUIManager.IsEventWindowOpen)
            {
                return;
            }

            if (PlayerManager.Instance != null)
            {
                PlayerManager.Instance.ResetPlayerToBattleCenter();
            }

            HidePrepPhase();
        }

        private void ApplyButtonVisuals()
        {
            shopTabVisual = PrepPhaseSelectableVisual.Ensure(shopTabBtn, true);
            deckTabVisual = PrepPhaseSelectableVisual.Ensure(deckTabBtn, true);
            PrepPhaseSelectableVisual.Ensure(continueBtn);
            UpdateTabVisuals(deckTabContent == null || deckTabContent.activeSelf == false);
        }

        private void UpdateTabVisuals(bool shopSelected)
        {
            if (shopTabVisual != null) shopTabVisual.SetSelected(shopSelected);
            if (deckTabVisual != null) deckTabVisual.SetSelected(!shopSelected);
        }

        private void RefreshStatusDisplay()
        {
            RefreshHierarchyDisplay();
        }

        private void RefreshHierarchyDisplay()
        {
            if (hierarchyText == null) return;

            WaveManager waveManager = WaveManager.Instance;
            int currentLayer = waveManager != null ? waveManager.CurrentWaveNumber : 1;
            hierarchyText.text = string.Format(hierarchyTextFormat, currentLayer);
        }

    }
}
