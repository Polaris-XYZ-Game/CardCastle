using System;
using System.Collections.Generic;
using System.Text;
using CardCastle.Entity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardCastle.UI.PrepPhase
{
    public class ShopItemSlotUI : MonoBehaviour
    {
        [Header("UI References")]
        public Image backgroundImage;
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI descriptionText;
        public TextMeshProUGUI costText;
        public TextMeshProUGUI purchaseLimitText;
        public Button actionButton;
        public Button lockButton;
        public TextMeshProUGUI lockButtonText;
        public Image lockIconImage;

        [Range(0f, 1f)] public float disabledAlpha = 0.45f;
        public string lockButtonLabel = "锁定";

        private ItemDataSO currentItem;
        private Action<ItemDataSO> currentClickHandler;
        private Action<ItemDataSO> currentLockHandler;
        private PrepPhaseSelectableVisual lockButtonVisual;
        private CanvasGroup canvasGroup;

        private void Awake()
        {
            if (actionButton != null)
            {
                actionButton.onClick.AddListener(HandleClick);
            }

            if (lockButton != null)
            {
                lockButton.onClick.AddListener(HandleLockClick);
            }
        }

        private void OnDestroy()
        {
            if (actionButton != null)
            {
                actionButton.onClick.RemoveListener(HandleClick);
            }

            if (lockButton != null)
            {
                lockButton.onClick.RemoveListener(HandleLockClick);
            }
        }

        public void BindForSale(ItemDataSO itemData, int ownedCount, bool canBuy, Action<ItemDataSO> onBuy)
        {
            BindForSale(itemData, ownedCount, itemData != null ? itemData.cost : 0, canBuy, onBuy);
        }

        public void BindForSale(ItemDataSO itemData, int ownedCount, int saleCost, bool canBuy, Action<ItemDataSO> onBuy)
        {
            BindForSale(itemData, ownedCount, saleCost, canBuy, false, onBuy, null);
        }

        public void BindForSale(
            ItemDataSO itemData,
            int ownedCount,
            int saleCost,
            bool canBuy,
            bool isLocked,
            Action<ItemDataSO> onBuy,
            Action<ItemDataSO> onToggleLock)
        {
            currentItem = itemData;
            currentClickHandler = onBuy;
            currentLockHandler = onToggleLock;
            BindCommon(itemData, ownedCount, saleCost, true);

            bool isAvailable = itemData != null && canBuy;
            if (actionButton != null)
            {
                actionButton.interactable = isAvailable;
            }

            SetLockButtonState(itemData != null && onToggleLock != null, isLocked);
            SetAlpha(itemData != null ? 1f : disabledAlpha);
        }

        public void Clear()
        {
            currentItem = null;
            currentClickHandler = null;
            currentLockHandler = null;

            if (backgroundImage != null) backgroundImage.color = GetRarityBackgroundColor(ItemRarity.Common);
            if (nameText != null)
            {
                nameText.text = string.Empty;
                nameText.color = GetRarityNameColor(ItemRarity.Common);
            }
            if (descriptionText != null) descriptionText.text = string.Empty;
            if (costText != null) costText.text = string.Empty;
            if (purchaseLimitText != null) purchaseLimitText.text = string.Empty;
            if (iconImage != null)
            {
                iconImage.sprite = null;
                iconImage.enabled = false;
            }
            if (actionButton != null) actionButton.interactable = false;
            SetLockButtonState(false, false);

            SetAlpha(disabledAlpha);
        }

        private void BindCommon(ItemDataSO itemData, int ownedCount, int displayCost, bool showPurchaseLimit)
        {
            if (itemData == null)
            {
                Clear();
                return;
            }

            if (backgroundImage != null) backgroundImage.color = GetRarityBackgroundColor(itemData.rarity);
            if (nameText != null)
            {
                nameText.text = itemData.itemName;
                nameText.color = GetRarityNameColor(itemData.rarity);
            }
            if (descriptionText != null) descriptionText.text = BuildDescription(itemData);
            string limitText = BuildPurchaseLimitText(itemData, ownedCount, showPurchaseLimit);
            if (costText != null) costText.text = BuildCostText(displayCost, limitText);
            if (purchaseLimitText != null) purchaseLimitText.text = limitText;

            if (iconImage != null)
            {
                iconImage.sprite = itemData.icon;
                iconImage.enabled = itemData.icon != null;
            }
        }

        private string BuildDescription(ItemDataSO itemData)
        {
            if (itemData == null) return string.Empty;

            StringBuilder builder = new StringBuilder();
            List<string> effectLines = BuildEffectLines(itemData);
            string customDescription = BuildNonDuplicateDescription(itemData.description, effectLines);
            if (!string.IsNullOrWhiteSpace(customDescription))
            {
                builder.Append(customDescription);
            }

            bool wroteAnyEffect = false;
            for (int i = 0; i < effectLines.Count; i++)
            {
                AppendEffectLine(builder, ref wroteAnyEffect, effectLines[i]);
            }

            return builder.ToString();
        }

        private List<string> BuildEffectLines(ItemDataSO itemData)
        {
            List<string> effectLines = new List<string>();
            if (itemData == null)
            {
                return effectLines;
            }

            if (itemData.statModifiers != null)
            {
                for (int i = 0; i < itemData.statModifiers.Count; i++)
                {
                    AddEffectLine(effectLines, ItemEffectText.FormatModifier(itemData.statModifiers[i]));
                }
            }

            if (itemData.effects != null)
            {
                for (int i = 0; i < itemData.effects.Count; i++)
                {
                    ItemEffectSO effect = itemData.effects[i];
                    if (effect == null) continue;

                    AddEffectLine(effectLines, effect.GetEffectDescription());
                }
            }

            return effectLines;
        }

        private void AddEffectLine(List<string> effectLines, string effectText)
        {
            if (effectLines == null || string.IsNullOrWhiteSpace(effectText))
            {
                return;
            }

            effectLines.Add(effectText.Trim());
        }

        private string BuildNonDuplicateDescription(string description, List<string> effectLines)
        {
            if (string.IsNullOrWhiteSpace(description))
            {
                return string.Empty;
            }

            if (effectLines == null || effectLines.Count == 0)
            {
                return description.Trim();
            }

            string normalizedEffects = NormalizeDescription(string.Join(string.Empty, effectLines));
            string[] clauses = description.Split(new[] { '，', '；', ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            StringBuilder builder = new StringBuilder();

            for (int i = 0; i < clauses.Length; i++)
            {
                string clause = clauses[i].Trim();
                if (string.IsNullOrEmpty(clause))
                {
                    continue;
                }

                if (normalizedEffects.Contains(NormalizeDescription(clause)))
                {
                    continue;
                }

                if (builder.Length > 0)
                {
                    builder.Append('；');
                }

                builder.Append(clause);
            }

            return builder.ToString();
        }

        private string NormalizeDescription(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            return text
                .Replace(" ", string.Empty)
                .Replace("\t", string.Empty)
                .Replace("\n", string.Empty)
                .Replace("\r", string.Empty)
                .Replace("%", string.Empty)
                .Replace("·", string.Empty)
                .Replace("•", string.Empty)
                .Replace("最大生命值", "最大生命")
                .Replace("移动速度", "移速")
                .Replace("流转", "流速")
                .Replace("抵御", "防御")
                .Replace("对头目伤害", "对BOSS伤害")
                .Replace("水果的回复量", "水果回复");
        }

        private string BuildCostText(int displayCost, string limitText)
        {
            string costLine = displayCost > 0 ? displayCost.ToString() : string.Empty;
            if (purchaseLimitText != null || string.IsNullOrEmpty(limitText))
            {
                return costLine;
            }

            return string.IsNullOrEmpty(costLine) ? limitText : $"{costLine}\n{limitText}";
        }

        private Color GetRarityBackgroundColor(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common:
                    return new Color(1f, 1f, 1f, 0.18f);
                case ItemRarity.Rare:
                    return new Color(0.1f, 0.36f, 0.95f, 0.42f);
                case ItemRarity.Epic:
                    return new Color(0.55f, 0.18f, 0.9f, 0.42f);
                case ItemRarity.Legendary:
                    return new Color(1f, 0.63f, 0.08f, 0.48f);
                default:
                    return new Color(1f, 1f, 1f, 0.18f);
            }
        }

        private Color GetRarityNameColor(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common:
                    return Color.white;
                case ItemRarity.Rare:
                    return new Color(0.45f, 0.72f, 1f, 1f);
                case ItemRarity.Epic:
                    return new Color(0.82f, 0.55f, 1f, 1f);
                case ItemRarity.Legendary:
                    return new Color(1f, 0.78f, 0.18f, 1f);
                default:
                    return Color.white;
            }
        }

        private string BuildPurchaseLimitText(ItemDataSO itemData, int ownedCount, bool showPurchaseLimit)
        {
            if (!showPurchaseLimit || itemData == null)
            {
                return string.Empty;
            }

            if (itemData.isUnique)
            {
                return "唯一";
            }

            if (!itemData.ShouldShowPurchaseLimitInShop)
            {
                return string.Empty;
            }

            return $"{Mathf.Max(0, ownedCount)}/{itemData.MaxOwnedCount}";
        }

        private void AppendEffectLine(StringBuilder builder, ref bool wroteAnyEffect, string effectText)
        {
            if (builder == null || string.IsNullOrWhiteSpace(effectText))
            {
                return;
            }

            if (builder.Length > 0 || wroteAnyEffect)
            {
                builder.AppendLine();
            }

            builder.Append("<size=125%>·</size> ");
            builder.Append(effectText);
            wroteAnyEffect = true;
        }

        private void HandleClick()
        {
            if (currentItem != null)
            {
                currentClickHandler?.Invoke(currentItem);
            }
        }

        private void HandleLockClick()
        {
            if (currentItem != null)
            {
                currentLockHandler?.Invoke(currentItem);
            }
        }

        private void SetLockButtonState(bool visible, bool isLocked)
        {
            if (lockButton == null)
            {
                return;
            }

            lockButton.gameObject.SetActive(visible);
            lockButton.interactable = visible;

            if (lockButtonText != null)
            {
                lockButtonText.text = lockButtonLabel;
            }

            if (lockIconImage != null)
            {
                lockIconImage.enabled = visible && isLocked;
                //lockIconImage.color = new Color(0.125f, 0.125f, 0.125f, 1f);
            }

            if (lockButtonVisual == null)
            {
                lockButtonVisual = PrepPhaseSelectableVisual.Ensure(lockButton);
            }

            lockButtonVisual?.SetSelected(visible && isLocked);
        }

        private void SetAlpha(float alpha)
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null)
                {
                    canvasGroup = gameObject.AddComponent<CanvasGroup>();
                }
            }

            canvasGroup.alpha = alpha;
        }

    }
}
