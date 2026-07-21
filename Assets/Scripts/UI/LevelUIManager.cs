using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelUIManager : MonoBehaviour
{
    public Image expProgressBar;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI coinText;

    private void OnEnable()
    {
        EventBus.Subscribe<ExpChangedEvent>(OnExpChanged);
        EventBus.Subscribe<LevelUpEvent>(OnLevelUp);
        EventBus.Subscribe<CoinChangedEvent>(OnCoinChanged);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<ExpChangedEvent>(OnExpChanged);
        EventBus.Unsubscribe<LevelUpEvent>(OnLevelUp);
        EventBus.Unsubscribe<CoinChangedEvent>(OnCoinChanged);
    }

    private void OnExpChanged(ExpChangedEvent evt)
    {
        expProgressBar.fillAmount = (float)evt.currentExp / evt.expToNextLevel;
    }

    private void OnLevelUp(LevelUpEvent evt)
    {
        levelText.text = $"Lv. {evt.newLevel}";
    }

    private void OnCoinChanged(CoinChangedEvent evt)
    {
        coinText.text = $"金币: {evt.currentCoins}";
    }
}
