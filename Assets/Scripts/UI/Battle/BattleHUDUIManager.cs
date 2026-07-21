using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardCastle.UI.Battle
{
    public class BattleHUDUIManager : MonoBehaviour
    {
        [Header("Wave")]
        public TextMeshProUGUI waveText;
        public TextMeshProUGUI waveTimerText;
        //public Image waveProgressFill;
        public string waveTextFormat = "\u7b2c {0} \u6ce2";
        public string timerTextFormat = "{0}";

        [Header("Player")]
        public Image healthFill;
        public TextMeshProUGUI healthText;
        public string healthTextFormat = "{0:0}";

        [Header("Progress")]
        public Image expFill;
        public TextMeshProUGUI levelText;
        public string levelTextFormat = "lv: {0}";

        [Header("Currency")]
        public TextMeshProUGUI coinText;
        public string coinTextFormat = "{0}";

        [Header("Exclusive")]
        public Transform exclusiveResourceRoot;
        public Image exclusiveResourceIconImage;
        public TextMeshProUGUI exclusiveResourceNameText;
        public TextMeshProUGUI exclusiveResourceValueText;
        public string exclusiveResourceValueFormat = "{0:0}";

        [Header("Refresh")]
        [Min(0.01f)]
        public float dynamicRefreshInterval = 0.05f;

        private float nextDynamicRefreshTime;

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerDamageEvent>(OnPlayerDamaged);
            EventBus.Subscribe<PlayerStatsChangedEvent>(OnPlayerStatsChanged);
            EventBus.Subscribe<ExpChangedEvent>(OnExpChanged);
            EventBus.Subscribe<LevelUpEvent>(OnLevelUp);
            EventBus.Subscribe<CoinChangedEvent>(OnCoinChanged);
            EventBus.Subscribe<PlayerCharacterResourceChangedEvent>(OnPlayerCharacterResourceChanged);
            EventBus.Subscribe<WaveStartedEvent>(OnWaveStarted);
            EventBus.Subscribe<WaveEndedEvent>(OnWaveEnded);

            RefreshAll();
        }

        private void Start()
        {
            RefreshAll();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerDamageEvent>(OnPlayerDamaged);
            EventBus.Unsubscribe<PlayerStatsChangedEvent>(OnPlayerStatsChanged);
            EventBus.Unsubscribe<ExpChangedEvent>(OnExpChanged);
            EventBus.Unsubscribe<LevelUpEvent>(OnLevelUp);
            EventBus.Unsubscribe<CoinChangedEvent>(OnCoinChanged);
            EventBus.Unsubscribe<PlayerCharacterResourceChangedEvent>(OnPlayerCharacterResourceChanged);
            EventBus.Unsubscribe<WaveStartedEvent>(OnWaveStarted);
            EventBus.Unsubscribe<WaveEndedEvent>(OnWaveEnded);
        }

        private void Update()
        {
            if (Time.unscaledTime < nextDynamicRefreshTime) return;

            nextDynamicRefreshTime = Time.unscaledTime + dynamicRefreshInterval;
            RefreshHealth();
            RefreshWave();
        }

        public void RefreshAll()
        {
            RefreshHealth();
            RefreshLevelProgress();
            RefreshCoins();
            RefreshExclusiveResource();
            RefreshWave();
        }

        private void OnPlayerDamaged(PlayerDamageEvent evt)
        {
            RefreshHealth();
        }

        private void OnPlayerStatsChanged(PlayerStatsChangedEvent evt)
        {
            RefreshHealth();
        }

        private void OnExpChanged(ExpChangedEvent evt)
        {
            SetExp(evt.currentExp, evt.expToNextLevel);
        }

        private void OnLevelUp(LevelUpEvent evt)
        {
            if (levelText != null)
            {
                levelText.text = string.Format(levelTextFormat, evt.newLevel);
            }

            RefreshLevelProgress();
        }

        private void OnCoinChanged(CoinChangedEvent evt)
        {
            SetCoin(evt.currentCoins);
        }

        private void OnPlayerCharacterResourceChanged(PlayerCharacterResourceChangedEvent evt)
        {
            RefreshExclusiveResource();
        }

        private void OnWaveStarted(WaveStartedEvent evt)
        {
            if (waveText != null)
            {
                waveText.text = string.Format(waveTextFormat, evt.waveNumber);
            }

            SetWaveTimer(evt.waveDuration);
            RefreshExclusiveResource();
            // if (waveProgressFill != null)
            // {
            //     waveProgressFill.fillAmount = 1f;
            // }
        }

        private void OnWaveEnded(WaveEndedEvent evt)
        {
            SetWaveTimer(0f);
            RefreshExclusiveResource();
            // if (waveProgressFill != null)
            // {
            //     waveProgressFill.fillAmount = 0f;
            // }
        }

        private void RefreshHealth()
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            if (player == null || player.MaxHealth == null) return;

            float maxHealth = Mathf.Max(1f, player.MaxHealth.Value);
            float currentHealth = Mathf.Clamp(player.currentHealth, 0f, maxHealth);

            if (healthFill != null)
            {
                healthFill.fillAmount = currentHealth / maxHealth;
            }

            if (healthText != null)
            {
                healthText.text = string.Format(healthTextFormat, currentHealth, maxHealth);
            }
        }

        private void RefreshExclusiveResource()
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            bool shouldShow = player != null && player.CharacterMechanic != CharacterMechanicType.None;

            if (exclusiveResourceRoot != null)
            {
                exclusiveResourceRoot.gameObject.SetActive(shouldShow);
            }

            if (!shouldShow)
            {
                return;
            }

            if (exclusiveResourceNameText != null)
            {
                exclusiveResourceNameText.text = GetExclusiveResourceName(player);
            }

            SetIcon(exclusiveResourceIconImage, player.ExclusiveResourceIcon);

            if (exclusiveResourceValueText != null)
            {
                exclusiveResourceValueText.text = string.Format(
                    exclusiveResourceValueFormat,
                    GetExclusiveResourceValue(player),
                    GetExclusiveResourceMaxValue(player));
            }
        }

        private void RefreshLevelProgress()
        {
            LevelManager levelManager = LevelManager.Instance;
            if (levelManager == null) return;

            SetExp(levelManager.currentExp, levelManager.CurrentExpToNextLevel);

            if (levelText != null)
            {
                levelText.text = string.Format(levelTextFormat, levelManager.currentLevel);
            }
        }

        private void RefreshCoins()
        {
            LevelManager levelManager = LevelManager.Instance;
            if (levelManager == null) return;

            SetCoin(levelManager.currentCoins);
        }

        private void RefreshWave()
        {
            WaveManager waveManager = WaveManager.Instance;
            if (waveManager == null) return;

            if (waveText != null)
            {
                waveText.text = string.Format(waveTextFormat, waveManager.CurrentWaveNumber);
            }

            SetWaveTimer(waveManager.RemainingWaveTime);

            // if (waveProgressFill != null)
            // {
            //     float duration = waveManager.CurrentWaveDuration;
            //     waveProgressFill.fillAmount = duration > 0f
            //         ? Mathf.Clamp01(waveManager.RemainingWaveTime / duration)
            //         : 0f;
            // }
        }

        private void SetExp(int currentExp, int expToNextLevel)
        {
            if (expFill == null) return;

            expFill.fillAmount = expToNextLevel > 0
                ? Mathf.Clamp01((float)currentExp / expToNextLevel)
                : 0f;
        }

        private void SetCoin(int coins)
        {
            if (coinText != null)
            {
                coinText.text = string.Format(coinTextFormat, coins);
            }
        }

        private void SetWaveTimer(float seconds)
        {
            if (waveTimerText == null) return;

            int wholeSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
            waveTimerText.text = string.Format(timerTextFormat, wholeSeconds);
        }

        private static void SetIcon(Image image, Sprite icon)
        {
            if (image == null) return;

            image.sprite = icon;
            image.enabled = icon != null;
        }

        private static string GetExclusiveResourceName(PlayerController player)
        {
            switch (player.CharacterMechanic)
            {
                case CharacterMechanicType.ArmMaster:
                    return "兵器";
                default:
                    return player.ExclusiveStatName;
            }
        }

        private static int GetExclusiveResourceValue(PlayerController player)
        {
            switch (player.CharacterMechanic)
            {
                case CharacterMechanicType.ArmMaster:
                    return player.CurrentWeapons;
                default:
                    return 0;
            }
        }

        private static int GetExclusiveResourceMaxValue(PlayerController player)
        {
            switch (player.CharacterMechanic)
            {
                case CharacterMechanicType.ArmMaster:
                    return player.MaxBattleWeapons;
                default:
                    return 0;
            }
        }

    }
}
