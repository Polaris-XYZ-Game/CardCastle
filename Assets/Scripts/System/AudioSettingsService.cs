using UnityEngine;

public static class AudioSettingsService
{
    public const float DefaultMusicVolume = 0.2f;
    public const float DefaultSoundVolume = 0.2f;

    private const string MusicVolumeKey = "Audio.MusicVolume";
    private const string SoundVolumeKey = "Audio.SoundVolume";

    public static float MusicVolume => PlayerPrefs.GetFloat(MusicVolumeKey, DefaultMusicVolume);
    public static float SoundVolume => PlayerPrefs.GetFloat(SoundVolumeKey, DefaultSoundVolume);

    public static void SaveVolumes(float musicVolume, float soundVolume)
    {
        PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(musicVolume));
        PlayerPrefs.SetFloat(SoundVolumeKey, Mathf.Clamp01(soundVolume));
        PlayerPrefs.Save();
    }
}
