using CardCastle.Entity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardCastle.UI.PrepPhase
{
    public class PlayerInventoryItemSlotUI : MonoBehaviour
    {
        [Header("UI References")]
        public Image backgroundImage;
        public Image iconImage;
        public TextMeshProUGUI countText;
        public TextMeshProUGUI nameText;

        [Range(0f, 1f)] public float disabledAlpha = 0.45f;

        public ItemDataSO CurrentItem { get; private set; }
        public int CurrentCount { get; private set; }

        private CanvasGroup canvasGroup;

        public void Bind(ItemDataSO itemData, int ownedCount)
        {
            CurrentItem = itemData;
            CurrentCount = Mathf.Max(0, ownedCount);

            if (itemData == null || CurrentCount <= 0)
            {
                Clear();
                return;
            }

            if (backgroundImage != null) backgroundImage.color = GetRarityBackgroundColor(itemData.rarity);
            if (iconImage != null)
            {
                iconImage.sprite = itemData.icon;
                iconImage.enabled = itemData.icon != null;
                iconImage.preserveAspect = true;
            }
            if (countText != null) countText.text = CurrentCount > 1 ? $"\u00D7{CurrentCount}" : string.Empty;
            if (nameText != null) nameText.text = itemData.itemName;

            SetAlpha(1f);
        }

        public void Clear()
        {
            CurrentItem = null;
            CurrentCount = 0;

            if (backgroundImage != null) backgroundImage.color = GetRarityBackgroundColor(ItemRarity.Common);
            if (iconImage != null)
            {
                iconImage.sprite = null;
                iconImage.enabled = false;
            }
            if (countText != null) countText.text = string.Empty;
            if (nameText != null) nameText.text = string.Empty;

            SetAlpha(disabledAlpha);
        }

        private Color GetRarityBackgroundColor(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common:
                    return new Color(0.78f, 0.78f, 0.78f, 1f);
                case ItemRarity.Rare:
                    return new Color(0.2f, 0.48f, 1f, 1f);
                case ItemRarity.Epic:
                    return new Color(0.72f, 0.32f, 1f, 1f);
                case ItemRarity.Legendary:
                    return new Color(1f, 0.68f, 0.16f, 1f);
                default:
                    return new Color(0.78f, 0.78f, 0.78f, 1f);
            }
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
