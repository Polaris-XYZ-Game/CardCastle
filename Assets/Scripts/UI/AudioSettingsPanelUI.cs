using UnityEngine;
using UnityEngine.UI;

public class AudioSettingsPanelUI : MonoBehaviour
{
    public AudioClip backgroundMusic;
    public AudioClip coinPickupSound;

    [Header("Panel")]
    public GameObject panelRoot;
    public Button openButton;
    public Button saveButton;
    public bool hidePanelOnAwake = true;

    [Header("Sliders")]
    public Slider musicVolumeSlider;
    public Slider soundVolumeSlider;

    private CanvasGroup panelCanvasGroup;

    private void Awake()
    {
        EnsurePanelCanvasGroup();
        ConfigureSliderRange(musicVolumeSlider);
        ConfigureSliderRange(soundVolumeSlider);
        LoadSavedValuesToSliders();

        GameAudioManager.Ensure(backgroundMusic, coinPickupSound);

        if (hidePanelOnAwake)
        {
            SetPanelVisible(false);
        }
    }

    private void OnEnable()
    {
        if (openButton != null) openButton.onClick.AddListener(OpenPanel);
        if (saveButton != null) saveButton.onClick.AddListener(SaveAndClose);
        if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.AddListener(PreviewVolumes);
        if (soundVolumeSlider != null) soundVolumeSlider.onValueChanged.AddListener(PreviewVolumes);
    }

    private void OnDisable()
    {
        if (openButton != null) openButton.onClick.RemoveListener(OpenPanel);
        if (saveButton != null) saveButton.onClick.RemoveListener(SaveAndClose);
        if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.RemoveListener(PreviewVolumes);
        if (soundVolumeSlider != null) soundVolumeSlider.onValueChanged.RemoveListener(PreviewVolumes);
    }

    public void OpenPanel()
    {
        LoadSavedValuesToSliders();
        SetPanelVisible(true);
    }

    public void SaveAndClose()
    {
        float musicVolume = musicVolumeSlider != null ? musicVolumeSlider.value : AudioSettingsService.MusicVolume;
        float soundVolume = soundVolumeSlider != null ? soundVolumeSlider.value : AudioSettingsService.SoundVolume;

        AudioSettingsService.SaveVolumes(musicVolume, soundVolume);
        if (GameAudioManager.Instance != null)
        {
            GameAudioManager.Instance.ApplySavedVolumes();
        }

        SetPanelVisible(false);
    }

    private void PreviewVolumes(float _)
    {
        if (GameAudioManager.Instance == null) return;

        float musicVolume = musicVolumeSlider != null ? musicVolumeSlider.value : AudioSettingsService.MusicVolume;
        float soundVolume = soundVolumeSlider != null ? soundVolumeSlider.value : AudioSettingsService.SoundVolume;
        GameAudioManager.Instance.ApplyVolumes(musicVolume, soundVolume);
    }

    private void LoadSavedValuesToSliders()
    {
        if (musicVolumeSlider != null) musicVolumeSlider.SetValueWithoutNotify(AudioSettingsService.MusicVolume);
        if (soundVolumeSlider != null) soundVolumeSlider.SetValueWithoutNotify(AudioSettingsService.SoundVolume);
    }

    private void SetPanelVisible(bool visible)
    {
        if (panelCanvasGroup == null) return;

        panelCanvasGroup.alpha = visible ? 1f : 0f;
        panelCanvasGroup.interactable = visible;
        panelCanvasGroup.blocksRaycasts = visible;
    }

    private void EnsurePanelCanvasGroup()
    {
        if (panelRoot == null) return;

        panelCanvasGroup = panelRoot.GetComponent<CanvasGroup>();
        if (panelCanvasGroup == null)
        {
            panelCanvasGroup = panelRoot.AddComponent<CanvasGroup>();
        }
    }

    private static void ConfigureSliderRange(Slider slider)
    {
        if (slider == null) return;

        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
    }

}
