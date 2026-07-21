using UnityEngine;
using UnityEngine.UI;

namespace CardCastle.UI
{
    public class MainMenuUIManager : MonoBehaviour
    {
        public string newGameSceneName = "GameScene";
        public Button newGameButton;
        public Button continueGameButton;
        public bool autoApplyButtonHoverEffect = true;
        public Color hoverTextColor = new Color(1f, 0.78f, 0.18f, 1f);
        [Min(1f)] public float hoverFontSizeScale = 1.12f;
        [Min(0.01f)] public float hoverTransitionDuration = 0.14f;

        private void Awake()
        {
            ApplyButtonHoverEffects();
        }

        private void OnEnable()
        {
            if (newGameButton != null)
            {
                newGameButton.onClick.AddListener(StartNewGame);
            }

            if (continueGameButton != null)
            {
                continueGameButton.onClick.AddListener(ContinueGame);
            }

            RefreshContinueButtonState();
        }

        private void OnDisable()
        {
            if (newGameButton != null)
            {
                newGameButton.onClick.RemoveListener(StartNewGame);
            }

            if (continueGameButton != null)
            {
                continueGameButton.onClick.RemoveListener(ContinueGame);
            }
        }

        public void StartNewGame()
        {
            SaveGameService.DeleteSave();
            Time.timeScale = 1f;
            SceneTransitionManager.LoadScene(newGameSceneName);
        }

        public void ContinueGame()
        {
            if (!SaveGameService.HasSave()) return;

            SaveGameService.RequestContinueGame();
            Time.timeScale = 1f;
            SceneTransitionManager.LoadScene(newGameSceneName);
        }

        private void RefreshContinueButtonState()
        {
            if (continueGameButton != null)
            {
                continueGameButton.gameObject.SetActive(true);
                continueGameButton.interactable = SaveGameService.HasSave();
            }
        }

        private void ApplyButtonHoverEffects()
        {
            if (!autoApplyButtonHoverEffect) return;

            Button[] buttons = GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null) continue;

                ButtonTextHoverEffect hoverEffect = button.GetComponent<ButtonTextHoverEffect>();
                if (hoverEffect == null)
                {
                    hoverEffect = button.gameObject.AddComponent<ButtonTextHoverEffect>();
                }

                hoverEffect.Configure(hoverTextColor, hoverFontSizeScale, hoverTransitionDuration);
            }
        }

    }
}
