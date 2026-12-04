using System;
using UnityEngine;

internal static class PlayerSettings
{
    private const string PrefMasterVol = "DD_MasterVolume";
    private const string PrefBgmVol = "DD_BgmVolume";
    private const string PrefSfxVol = "DD_SfxVolume";
    private const string PrefMuted = "DD_Muted";
    private const string PrefScreenShake = "DD_ScreenShake";
    private const string PrefFullscreen = "DD_Fullscreen";

    public static float MasterVolume { get; private set; } = 0.85f;
    public static float BgmVolume { get; private set; } = 0.60f;
    public static float SfxVolume { get; private set; } = 0.90f;
    public static bool IsMuted { get; private set; } = false;
    public static bool IsScreenShakeEnabled { get; private set; } = true;
    public static bool IsFullscreen { get; private set; } = true;

    public static event Action OnSettingsChanged;

    internal static void Load()
    {
        MasterVolume = PlayerPrefs.GetFloat(PrefMasterVol, 0.85f);
        BgmVolume = PlayerPrefs.GetFloat(PrefBgmVol, 0.60f);
        SfxVolume = PlayerPrefs.GetFloat(PrefSfxVol, 0.90f);
        IsMuted = PlayerPrefs.GetInt(PrefMuted, 0) == 1;
        IsScreenShakeEnabled = PlayerPrefs.GetInt(PrefScreenShake, 1) == 1;
        IsFullscreen = PlayerPrefs.GetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0) == 1;
#if !UNITY_EDITOR && !UNITY_ANDROID && !UNITY_IOS
        Screen.fullScreen = IsFullscreen;
#endif
    }

    private static void SaveSettings()
    {
        PlayerPrefs.SetFloat(PrefMasterVol, MasterVolume);
        PlayerPrefs.SetFloat(PrefBgmVol, BgmVolume);
        PlayerPrefs.SetFloat(PrefSfxVol, SfxVolume);
        PlayerPrefs.SetInt(PrefMuted, IsMuted ? 1 : 0);
        PlayerPrefs.SetInt(PrefScreenShake, IsScreenShakeEnabled ? 1 : 0);
        PlayerPrefs.SetInt(PrefFullscreen, IsFullscreen ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SetMasterVolume(float value)
    {
        MasterVolume = Mathf.Clamp01(value);
        SaveSettings();
        OnSettingsChanged?.Invoke();
    }

    public static void SetBgmVolume(float value)
    {
        BgmVolume = Mathf.Clamp01(value);
        SaveSettings();
        OnSettingsChanged?.Invoke();
    }

    public static void SetSfxVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        SaveSettings();
        OnSettingsChanged?.Invoke();
    }

    public static void SetMuted(bool muted)
    {
        IsMuted = muted;
        SaveSettings();
        OnSettingsChanged?.Invoke();
    }

    public static void SetScreenShake(bool enabled)
    {
        IsScreenShakeEnabled = enabled;
        SaveSettings();
        OnSettingsChanged?.Invoke();
    }

    public static void SetFullscreen(bool fullscreen)
    {
        IsFullscreen = fullscreen;
        Screen.fullScreen = fullscreen;
        SaveSettings();
        OnSettingsChanged?.Invoke();
    }

    public static void ResetToDefaults()
    {
        MasterVolume = 0.85f;
        BgmVolume = 0.60f;
        SfxVolume = 0.90f;
        IsMuted = false;
        IsScreenShakeEnabled = true;
        IsFullscreen = true;
#if !UNITY_EDITOR && !UNITY_ANDROID && !UNITY_IOS
        Screen.fullScreen = true;
#endif
        SaveSettings();
        OnSettingsChanged?.Invoke();
    }

}
