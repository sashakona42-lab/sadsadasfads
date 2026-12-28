using UnityEngine;

public static class TrainSurfSettings
{
    private const string SensitivityKey = "trainsurf.mouseSensitivity";
    private const string VolumeKey = "trainsurf.masterVolume";

    public const float MinSensitivity = 0.2f;
    public const float MaxSensitivity = 4f;
    public const float DefaultSensitivity = 1.5f;
    public const float DefaultVolume = 0.8f;

    private static float mouseSensitivity = DefaultSensitivity;
    private static float masterVolume = DefaultVolume;
    private static bool loaded;

    public static float MouseSensitivity
    {
        get
        {
            EnsureLoaded();
            return mouseSensitivity;
        }
        set
        {
            EnsureLoaded();
            mouseSensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
            AudioListener.volume = masterVolume;
        }
    }

    public static float MasterVolume
    {
        get
        {
            EnsureLoaded();
            return masterVolume;
        }
        set
        {
            EnsureLoaded();
            masterVolume = Mathf.Clamp01(value);
            AudioListener.volume = masterVolume;
        }
    }

    public static void EnsureLoaded()
    {
        if (loaded)
        {
            return;
        }

        loaded = true;
        mouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, DefaultSensitivity), MinSensitivity, MaxSensitivity);
        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume));
        AudioListener.volume = masterVolume;
    }

    public static void Save()
    {
        EnsureLoaded();
        PlayerPrefs.SetFloat(SensitivityKey, mouseSensitivity);
        PlayerPrefs.SetFloat(VolumeKey, masterVolume);
        PlayerPrefs.Save();
    }
}
