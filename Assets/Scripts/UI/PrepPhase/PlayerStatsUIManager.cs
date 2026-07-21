using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace CardCastle.UI.PrepPhase
{
    public class PlayerStatsUIManager : MonoBehaviour
    {
        [Header("Panel References")]
        public GameObject mainAttributeContent;
        public GameObject minorAttributeContent;
        public Button mainAttributeTabButton;
        public Button minorAttributeTabButton;
        
        [Header("Stats Text References")]
        public TextMeshProUGUI levelText;
        public TextMeshProUGUI maxHealthText;
        [FormerlySerializedAs("maxSpText")]
        public TextMeshProUGUI physicalDamageText;
        public TextMeshProUGUI hpReply;
        [FormerlySerializedAs("spReply")]
        [FormerlySerializedAs("elementalDamageText")]
        public TextMeshProUGUI elementalDamageText;
        [FormerlySerializedAs("damageMultText")]
        public TextMeshProUGUI damageBonusText;
        public TextMeshProUGUI defenseText;
        public TextMeshProUGUI evasionText;
        public TextMeshProUGUI moveSpeedText;
        public TextMeshProUGUI flowSpeedText;
        public TextMeshProUGUI LuckText;
        public TextMeshProUGUI experienceGainText;
        public TextMeshProUGUI itemPriceText;
        public TextMeshProUGUI refreshPriceText;
        public TextMeshProUGUI pickupRangeText;
        public TextMeshProUGUI enemyDamageText;
        public TextMeshProUGUI enemyHealthText;
        public TextMeshProUGUI enemySpeedText;
        public TextMeshProUGUI enemyCountText;
        public TextMeshProUGUI bossDamageBonusText;
        public TextMeshProUGUI fruitRecoveryText;
        public Image exclusiveAttributeIconImage;
        public TextMeshProUGUI exclusiveAttributeNameText;
        public TextMeshProUGUI exclusiveAttributeValueText;

        private PrepPhaseSelectableVisual mainTabVisual;
        private PrepPhaseSelectableVisual minorTabVisual;

        private static readonly Color PanelBackground = Hex(0x26, 0x26, 0x26);
        private static readonly Color PrimaryText = Hex(0xF2, 0xF2, 0xF2);
        private static readonly Color SecondaryText = Hex(0xFF, 0xFF, 0xFF);

        private void Awake()
        {
            ApplyPanelStyle();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerStatsChangedEvent>(OnPlayerStatsChanged);
            EventBus.Subscribe<APChangedEvent>(OnAPChanged);

            if (mainAttributeTabButton != null) mainAttributeTabButton.onClick.AddListener(ShowMainAttributes);
            if (minorAttributeTabButton != null) minorAttributeTabButton.onClick.AddListener(ShowMinorAttributes);

            ShowMainAttributes();
            RefreshStatsDisplay();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerStatsChangedEvent>(OnPlayerStatsChanged);
            EventBus.Unsubscribe<APChangedEvent>(OnAPChanged);

            if (mainAttributeTabButton != null) mainAttributeTabButton.onClick.RemoveListener(ShowMainAttributes);
            if (minorAttributeTabButton != null) minorAttributeTabButton.onClick.RemoveListener(ShowMinorAttributes);
        }

        private void OnPlayerStatsChanged(PlayerStatsChangedEvent evt)
        {
            RefreshStatsDisplay();
        }

        private void OnAPChanged(APChangedEvent evt)
        {
            RefreshStatsDisplay();
        }

        public void RefreshStatsDisplay()
        {
            PlayerController player = PlayerManager.Instance != null ? PlayerManager.Instance.player : null;
            LevelManager levelManager = LevelManager.Instance;

            if (levelText != null)
            {
                int level = levelManager != null ? levelManager.currentLevel : 0;
                levelText.text = level.ToString();
            }

            if (player == null)
            {
                return;
            }

            if (maxHealthText != null) maxHealthText.text = $"{player.MaxHealth.Value:0.#}";
            if (hpReply != null) hpReply.text = $"{player.HealthRegen.Value:0.#}";
            if (physicalDamageText != null) physicalDamageText.text = $"{player.PhysicalDamage.Value:0.#}";
            if (elementalDamageText != null) elementalDamageText.text = $"{player.ElementalDamage.Value:0.#}";
            if (damageBonusText != null) damageBonusText.text = FormatPercentStat(player.DamageBonus);
            if (defenseText != null) defenseText.text = $"{player.Defense.Value:0.#}";
            if (evasionText != null) evasionText.text = FormatPercentStat(player.Evasion);
            if (moveSpeedText != null) moveSpeedText.text = $"{player.MoveSpeed.Value:0.#}";
            if (flowSpeedText != null) flowSpeedText.text = $"{player.FlowRate.Value:0.##}";
            if (LuckText != null) LuckText.text = $"{player.Luck.Value:0.##}";
            if (experienceGainText != null) experienceGainText.text = FormatPercentStat(player.ExperienceGain);
            if (itemPriceText != null) itemPriceText.text = FormatPercentStat(player.ItemPrice);
            if (refreshPriceText != null) refreshPriceText.text = FormatPercentStat(player.RefreshPrice);
            if (pickupRangeText != null) pickupRangeText.text = $"{player.PickupRange.Value:0.#}";
            if (enemyDamageText != null) enemyDamageText.text = FormatPercentStat(player.EnemyDamage);
            if (enemyHealthText != null) enemyHealthText.text = FormatPercentStat(player.EnemyHealth);
            if (enemySpeedText != null) enemySpeedText.text = FormatPercentStat(player.EnemySpeed);
            if (enemyCountText != null) enemyCountText.text = FormatPercentStat(player.EnemyCount);
            if (bossDamageBonusText != null) bossDamageBonusText.text = FormatPercentStat(player.BossDamageBonus);
            if (fruitRecoveryText != null) fruitRecoveryText.text = $"{player.FruitRecovery.Value:0.#}";
            if (exclusiveAttributeNameText != null) exclusiveAttributeNameText.text = player.ExclusiveStatName;
            if (exclusiveAttributeValueText != null) exclusiveAttributeValueText.text = $"{GetStatValue(player.ExclusiveStat):0.#}";
            SetIcon(exclusiveAttributeIconImage, player.ExclusiveStatIcon);
        }

        private void ShowMainAttributes()
        {
            SetAttributePage(true);
        }

        private void ShowMinorAttributes()
        {
            SetAttributePage(false);
        }

        private void SetAttributePage(bool showMain)
        {
            if (mainAttributeContent != null) mainAttributeContent.SetActive(showMain);
            if (minorAttributeContent != null) minorAttributeContent.SetActive(!showMain);
            if (mainTabVisual != null) mainTabVisual.SetSelected(showMain);
            if (minorTabVisual != null) minorTabVisual.SetSelected(!showMain);
        }


        private void ApplyPanelStyle()
        {
            Image panelImage = GetComponent<Image>();
            if (panelImage != null)
            {
                panelImage.color = PanelBackground;
            }

            mainTabVisual = PrepPhaseSelectableVisual.Ensure(mainAttributeTabButton, true);
            minorTabVisual = PrepPhaseSelectableVisual.Ensure(minorAttributeTabButton, true);
            StyleAttributeRows(mainAttributeContent);
            StyleAttributeRows(minorAttributeContent);
        }

        private void StyleAttributeRows(GameObject root)
        {
            if (root == null) return;

            for (int i = 0; i < root.transform.childCount; i++)
            {
                Transform row = root.transform.GetChild(i);
                TextMeshProUGUI name = FindDirectText(row, "Name");
                TextMeshProUGUI value = FindDirectText(row, "Value");

                if (name != null)
                {
                    name.color = SecondaryText;
                    name.fontSize = 18f;
                    name.alignment = TextAlignmentOptions.Left;
                    name.raycastTarget = false;
                }

                if (value != null)
                {
                    value.color = PrimaryText;
                    value.fontSize = 18f;
                    value.alignment = TextAlignmentOptions.Right;
                    value.raycastTarget = false;
                }
            }
        }

        private TextMeshProUGUI FindDirectText(Transform root, string childName)
        {
            if (root == null) return null;

            Transform child = root.Find(childName);
            if (child == null) return null;
            return child.GetComponent<TextMeshProUGUI>();
        }

        private static float GetStatValue(Stat stat)
        {
            return stat != null ? stat.Value : 0f;
        }

        private static string FormatPercentStat(Stat stat)
        {
            return $"{GetStatValue(stat):0.#}%";
        }

        private static void SetIcon(Image image, Sprite icon)
        {
            if (image == null) return;

            image.sprite = icon;
            image.enabled = icon != null;
        }

        private static Color Hex(byte r, byte g, byte b)
        {
            return new Color32(r, g, b, 255);
        }
    }
}
