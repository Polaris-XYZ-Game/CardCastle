using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class CardViewUI : MonoBehaviour
{
    [Header("UI References")]
    public Image backgroundImage;
    public Image nameBackgroundImage;
    public Image descriptionBackgroundImage;
    public Image timeBadgeImage;
    public Image iconImage;
    public TextMeshProUGUI nameText;
    [FormerlySerializedAs("tagText")]
    public TextMeshProUGUI infoText;
    public TextMeshProUGUI autoReleaseTimeText;
    public TextMeshProUGUI descriptionText;

    [Header("Rarity Backgrounds")]
    public Sprite commonBackground;
    public Sprite rareBackground;
    public Sprite legendaryBackground;

    [Header("Rarity Name Backgrounds")]
    public Sprite commonNameBackground;
    public Sprite rareNameBackground;
    public Sprite legendaryNameBackground;

    [Header("Rarity Description Backgrounds")]
    public Sprite commonDescriptionBackground;
    public Sprite rareDescriptionBackground;
    public Sprite legendaryDescriptionBackground;

    [Header("Rarity Time Badges")]
    public Sprite commonTimeBadge;
    public Sprite rareTimeBadge;
    public Sprite legendaryTimeBadge;

    [Tooltip("Used when no card is bound.")]
    public Color fallbackBackgroundColor = new Color(0.22f, 0.2f, 0.2f, 1f);

    public void Bind(CardDataSO cardData, PlayerController player = null)
    {
        if (cardData == null)
        {
            Clear();
            return;
        }

        if (nameText != null)
        {
            nameText.text = cardData.cardName;
        }

        if (iconImage != null)
        {
            iconImage.enabled = cardData.cardIcon != null;
            iconImage.sprite = cardData.cardIcon;
        }

        if (infoText != null)
        {
            infoText.text = BuildInfoText(cardData);
        }

        SetAutoReleaseTimeText(cardData);

        if (descriptionText != null)
        {
            descriptionText.text = cardData.GetDynamicDescription(player);
        }

        ApplyRarityVisuals(cardData);
    }

    public void Clear()
    {
        if (nameText != null) nameText.text = string.Empty;
        if (infoText != null) infoText.text = string.Empty;
        if (autoReleaseTimeText != null) autoReleaseTimeText.text = string.Empty;
        if (descriptionText != null) descriptionText.text = string.Empty;

        if (iconImage != null)
        {
            iconImage.sprite = null;
            iconImage.enabled = false;
        }

        ApplyRarityVisuals(null);
    }

    private void ApplyRarityVisuals(CardDataSO cardData)
    {
        if (cardData == null)
        {
            ApplySprite(backgroundImage, null);
            ApplySprite(nameBackgroundImage, null);
            ApplySprite(descriptionBackgroundImage, null);
            ApplySprite(timeBadgeImage, null);
            return;
        }

        ApplySprite(backgroundImage, GetRarityBackground(cardData.rarity));
        ApplySprite(nameBackgroundImage, GetRarityNameBackground(cardData.rarity));
        ApplySprite(descriptionBackgroundImage, GetRarityDescriptionBackground(cardData.rarity));
        ApplySprite(timeBadgeImage, GetRarityTimeBadge(cardData.rarity));
    }

    private void ApplySprite(Image target, Sprite sprite)
    {
        if (target == null) return;

        target.sprite = sprite;
        target.color = sprite != null ? Color.white : fallbackBackgroundColor;
    }

    private string BuildInfoText(CardDataSO cardData)
    {
        if (cardData == null) return string.Empty;

        string singleUseText = cardData.isSingleUse ? " | \u4e00\u6b21\u6027" : string.Empty;
        return $"{cardData.BuildAutoReleaseDelayText()}\u79d2 | {cardData.BuildDamageSummary()}{singleUseText}";
    }

    private void SetAutoReleaseTimeText(CardDataSO cardData)
    {
        if (autoReleaseTimeText == null) return;

        autoReleaseTimeText.text = cardData != null ? cardData.BuildAutoReleaseDelayText() : string.Empty;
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

    private Sprite GetRarityDescriptionBackground(CardRarity rarity)
    {
        switch (rarity)
        {
            case CardRarity.Common:
                return commonDescriptionBackground;
            case CardRarity.Rare:
                return rareDescriptionBackground;
            case CardRarity.Legendary:
                return legendaryDescriptionBackground;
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
