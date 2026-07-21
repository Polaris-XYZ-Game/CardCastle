using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CardCastle.UI.Battle
{
    public class BattleCardSlotUI : MonoBehaviour
    {
        [Header("Slot")]
        public int slotIndex;

        [Header("UI References")]
        public Image backgroundImage;
        public Image nameBackgroundImage;
        public Image timeBadgeImage;
        public Image cardIcon;
        public Image cooldownFill;
        public TextMeshProUGUI cardNameText;
        public TextMeshProUGUI autoReleaseTimeText;

        [Header("Rarity Backgrounds")]
        public Sprite commonBackground;
        public Sprite rareBackground;
        public Sprite legendaryBackground;

        [Header("Rarity Name Backgrounds")]
        public Sprite commonNameBackground;
        public Sprite rareNameBackground;
        public Sprite legendaryNameBackground;

        [Header("Rarity Time Badges")]
        public Sprite commonTimeBadge;
        public Sprite rareTimeBadge;
        public Sprite legendaryTimeBadge;

        [Header("Colors")]
        public Color drawPhaseColor = new Color(0.3f, 0.6f, 1f, 0.6f);
        public Color releasePhaseColor = new Color(1f, 0.55f, 0.12f, 0.75f);
        public Color emptyIconColor = new Color(1f, 1f, 1f, 0f);

        private CardDataSO currentCard;

        public void SetSlotIndex(int index)
        {
            slotIndex = index;
        }

        public void BindCard(CardDataSO card)
        {
            currentCard = card;

            if (cardIcon != null)
            {
                cardIcon.enabled = card != null && card.cardIcon != null;
                cardIcon.sprite = card != null ? card.cardIcon : null;
                cardIcon.color = card != null ? Color.white : emptyIconColor;
            }

            if (cardNameText != null)
            {
                cardNameText.text = card != null ? card.cardName : string.Empty;
            }

            SetAutoReleaseTimeText(card);
            ApplyRarityVisuals(card);
        }

        public void ClearSlot()
        {
            currentCard = null;

            if (cardIcon != null)
            {
                cardIcon.sprite = null;
                cardIcon.color = emptyIconColor;
                cardIcon.enabled = true;
            }

            if (cardNameText != null)
            {
                cardNameText.text = string.Empty;
            }

            SetAutoReleaseTimeText(null);
            ApplyRarityVisuals(null);
        }

        public void RefreshFromSlot(HandCardSlot slot, float progress)
        {
            if (slot == null)
            {
                ClearSlot();
                SetCooldown(0f, drawPhaseColor);
                return;
            }

            bool hasCard = !slot.isEmpty && slot.cardData != null;
            bool waitingToRelease = slot.isWaitingToFire && slot.cardData != null;

            if (hasCard)
            {
                if (currentCard != slot.cardData)
                {
                    BindCard(slot.cardData);
                }
            }
            else
            {
                ClearSlot();
            }

            Color phaseColor = waitingToRelease ? releasePhaseColor : drawPhaseColor;
            SetCooldown(1f - Mathf.Clamp01(progress), phaseColor);
        }

        private void SetCooldown(float fillAmount, Color color)
        {
            if (cooldownFill == null) return;

            cooldownFill.fillAmount = Mathf.Clamp01(fillAmount);
            cooldownFill.color = color;
        }

        private void SetAutoReleaseTimeText(CardDataSO card)
        {
            if (autoReleaseTimeText == null) return;

            autoReleaseTimeText.text = card != null ? card.BuildAutoReleaseDelayText() : string.Empty;
        }

        private void ApplyRarityVisuals(CardDataSO card)
        {
            if (card == null)
            {
                ApplySprite(backgroundImage, null, emptyIconColor);
                ApplySprite(nameBackgroundImage, null, emptyIconColor);
                ApplySprite(timeBadgeImage, null, emptyIconColor);
                return;
            }

            Color fallbackColor = GetRarityBackgroundColor(card.rarity);
            ApplySprite(backgroundImage, GetRarityBackground(card.rarity), fallbackColor);
            ApplySprite(nameBackgroundImage, GetRarityNameBackground(card.rarity), fallbackColor);
            ApplySprite(timeBadgeImage, GetRarityTimeBadge(card.rarity), fallbackColor);
        }

        private void ApplySprite(Image target, Sprite sprite, Color fallbackColor)
        {
            if (target == null) return;

            target.sprite = sprite;
            target.color = sprite != null ? Color.white : fallbackColor;
        }

        private Sprite GetRarityBackground(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Common:
                    return commonBackground;
                case CardRarity.Rare:
                    return rareBackground;
                case CardRarity.Legendary:
                    return legendaryBackground;
                default:
                    return null;
            }
        }

        private Color GetRarityBackgroundColor(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Common:
                    return new Color(0.25f, 0.45f, 1f, 0.42f);
                case CardRarity.Rare:
                    return new Color(0.55f, 0.25f, 0.9f, 0.42f);
                case CardRarity.Legendary:
                    return new Color(0.85f, 0.58f, 0.12f, 0.5f);
                default:
                    return emptyIconColor;
            }
        }

        private Sprite GetRarityNameBackground(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Common:
                    return commonNameBackground;
                case CardRarity.Rare:
                    return rareNameBackground;
                case CardRarity.Legendary:
                    return legendaryNameBackground;
                default:
                    return null;
            }
        }

        private Sprite GetRarityTimeBadge(CardRarity rarity)
        {
            switch (rarity)
            {
                case CardRarity.Common:
                    return commonTimeBadge;
                case CardRarity.Rare:
                    return rareTimeBadge;
                case CardRarity.Legendary:
                    return legendaryTimeBadge;
                default:
                    return null;
            }
        }

    }
}
