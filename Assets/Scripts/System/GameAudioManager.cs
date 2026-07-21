using UnityEngine;

public class GameAudioManager : MonoBehaviour
{
    private static GameAudioManager instance;

    private AudioSource musicSource;
    private AudioSource soundSource;
    private AudioClip backgroundMusic;
    private AudioClip coinPickupSound;

    public static GameAudioManager Instance => instance;

    public static GameAudioManager Ensure(AudioClip musicClip, AudioClip coinClip)
    {
        if (instance == null)
        {
            GameObject audioObject = new GameObject("GameAudioManager");
            instance = audioObject.AddComponent<GameAudioManager>();
        }

        instance.ConfigureClips(musicClip, coinClip);
        instance.ApplySavedVolumes();
        instance.PlayBackgroundMusic();
        return instance;
    }

    public static void PlayCoinPickupSound()
    {
        if (instance == null) return;
        instance.PlaySound(instance.coinPickupSound);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureSources();
    }

    private void ConfigureClips(AudioClip musicClip, AudioClip coinClip)
    {
        if (musicClip != null) backgroundMusic = musicClip;
        if (coinClip != null) coinPickupSound = coinClip;
    }

    public void ApplySavedVolumes()
    {
        ApplyVolumes(AudioSettingsService.MusicVolume, AudioSettingsService.SoundVolume);
    }

    public void ApplyVolumes(float musicVolume, float soundVolume)
    {
        EnsureSources();

        musicSource.volume = Mathf.Clamp01(musicVolume);
        soundSource.volume = Mathf.Clamp01(soundVolume);
    }

    private void PlayBackgroundMusic()
    {
        EnsureSources();
        if (backgroundMusic == null) return;

        if (musicSource.clip == backgroundMusic && musicSource.isPlaying) return;

        musicSource.clip = backgroundMusic;
        musicSource.loop = true;
        musicSource.Play();
    }

    private void PlaySound(AudioClip clip)
    {
        EnsureSources();
        if (clip == null) return;

        soundSource.PlayOneShot(clip, 1f);
    }

    private void EnsureSources()
    {
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
        }

        if (soundSource == null)
        {
            soundSource = gameObject.AddComponent<AudioSource>();
            soundSource.playOnAwake = false;
            soundSource.loop = false;
            soundSource.spatialBlend = 0f;
        }
    }
}
