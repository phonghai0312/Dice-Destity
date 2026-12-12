using System; // Thư viện lõi .NET (Action dùng cho sự kiện thay đổi cài đặt)
using UnityEngine; // Thư viện lõi của Unity (PlayerPrefs, Screen, Mathf, RuntimeInitializeOnLoadMethod)

/// <summary>
/// Lớp tĩnh nội bộ lưu trữ, nạp và đồng bộ các thiết lập người chơi (âm lượng, tắt tiếng, rung màn hình, toàn màn hình)
/// thông qua Unity PlayerPrefs, đồng thời thông báo cho các hệ thống liên quan mỗi khi có thay đổi.
/// </summary>
internal static class PlayerSettings
{
    /// <summary>Khóa PlayerPrefs lưu âm lượng tổng (Master Volume), kiểu string.</summary>
    private const string PrefMasterVol = "DD_MasterVolume";

    /// <summary>Khóa PlayerPrefs lưu âm lượng nhạc nền (BGM Volume), kiểu string.</summary>
    private const string PrefBgmVol = "DD_BgmVolume";

    /// <summary>Khóa PlayerPrefs lưu âm lượng hiệu ứng (SFX Volume), kiểu string.</summary>
    private const string PrefSfxVol = "DD_SfxVolume";

    /// <summary>Khóa PlayerPrefs lưu trạng thái tắt tiếng toàn cục (0 hoặc 1), kiểu string.</summary>
    private const string PrefMuted = "DD_Muted";

    /// <summary>Khóa PlayerPrefs lưu trạng thái bật/tắt rung màn hình (0 hoặc 1), kiểu string.</summary>
    private const string PrefScreenShake = "DD_ScreenShake";

    /// <summary>Khóa PlayerPrefs lưu trạng thái toàn màn hình (0 hoặc 1), kiểu string.</summary>
    private const string PrefFullscreen = "DD_Fullscreen";

    /// <summary>Giá trị âm lượng tổng hiện tại trong khoảng [0, 1] (mặc định 0.85), kiểu float.</summary>
    public static float MasterVolume { get; private set; } = 0.85f;

    /// <summary>Giá trị âm lượng nhạc nền hiện tại trong khoảng [0, 1] (mặc định 0.60), kiểu float.</summary>
    public static float BgmVolume { get; private set; } = 0.60f;

    /// <summary>Giá trị âm lượng hiệu ứng hiện tại trong khoảng [0, 1] (mặc định 0.90), kiểu float.</summary>
    public static float SfxVolume { get; private set; } = 0.90f;

    /// <summary>Cờ cho biết toàn bộ âm thanh có đang bị tắt hay không (mặc định false), kiểu bool.</summary>
    public static bool IsMuted { get; private set; } = false;

    /// <summary>Cờ cho biết hiệu ứng rung màn hình có đang bật hay không (mặc định true), kiểu bool.</summary>
    public static bool IsScreenShakeEnabled { get; private set; } = true;

    /// <summary>Cờ cho biết chế độ toàn màn hình có đang bật hay không (mặc định true), kiểu bool.</summary>
    public static bool IsFullscreen { get; private set; } = true;

    /// <summary>Sự kiện kích hoạt mỗi khi bất kỳ thuộc tính cài đặt nào bị thay đổi, kiểu Action.</summary>
    public static event Action OnSettingsChanged;

    /// <summary>Cờ đánh dấu có thay đổi trong bộ nhớ PlayerPrefs chưa được ghi cứng xuống đĩa (PlayerPrefs.Save), kiểu bool.</summary>
    private static bool hasPendingSave;

    /// <summary>
    /// Đặt lại trạng thái tĩnh khi Unity khởi tạo lại subsystem (hỗ trợ trường hợp tắt Domain Reload trong Editor).
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        OnSettingsChanged = null;
        hasPendingSave = false;
    }

    /// <summary>
    /// Đọc toàn bộ cài đặt người chơi từ PlayerPrefs và áp dụng chế độ toàn màn hình trên bản build desktop.
    /// </summary>
    internal static void Load()
    {
        // Đọc các giá trị âm lượng và tùy chọn, sử dụng giá trị mặc định nếu người chơi chạy lần đầu
        MasterVolume = PlayerPrefs.GetFloat(PrefMasterVol, 0.85f);
        BgmVolume = PlayerPrefs.GetFloat(PrefBgmVol, 0.60f);
        SfxVolume = PlayerPrefs.GetFloat(PrefSfxVol, 0.90f);
        IsMuted = PlayerPrefs.GetInt(PrefMuted, 0) == 1;
        IsScreenShakeEnabled = PlayerPrefs.GetInt(PrefScreenShake, 1) == 1;
        IsFullscreen = PlayerPrefs.GetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0) == 1;
#if !UNITY_EDITOR && !UNITY_ANDROID && !UNITY_IOS
        // Chỉ áp dụng trực tiếp Screen.fullScreen trên nền tảng máy tính (Standalone)
        Screen.fullScreen = IsFullscreen;
#endif
    }

    /// <summary>
    /// Ghi toàn bộ giá trị cài đặt hiện tại vào bộ đệm PlayerPrefs và tùy chọn ghi ngay xuống ổ đĩa.
    /// </summary>
    /// <param name="flushImmediately">True để gọi PlayerPrefs.Save() ngay lập tức; false để trì hoãn (dùng khi kéo thanh trượt liên tục).</param>
    private static void WritePrefs(bool flushImmediately)
    {
        PlayerPrefs.SetFloat(PrefMasterVol, MasterVolume);
        PlayerPrefs.SetFloat(PrefBgmVol, BgmVolume);
        PlayerPrefs.SetFloat(PrefSfxVol, SfxVolume);
        PlayerPrefs.SetInt(PrefMuted, IsMuted ? 1 : 0);
        PlayerPrefs.SetInt(PrefScreenShake, IsScreenShakeEnabled ? 1 : 0);
        PlayerPrefs.SetInt(PrefFullscreen, IsFullscreen ? 1 : 0);
        if (flushImmediately)
        {
            // Ghi cứng xuống đĩa ngay và xóa cờ chờ lưu
            PlayerPrefs.Save();
            hasPendingSave = false;
        }
        else
        {
            // Đánh dấu cần flush sau (khi đóng modal, tạm dừng hoặc thoát game)
            hasPendingSave = true;
        }
    }

    /// <summary>
    /// Ghi cứng các thay đổi PlayerPrefs đang chờ xuống đĩa nếu có.
    /// </summary>
    internal static void FlushToDisk()
    {
        if (!hasPendingSave) return;
        PlayerPrefs.Save();
        hasPendingSave = false;
    }

    /// <summary>
    /// Thiết lập âm lượng tổng, kẹp giá trị trong đoạn [0, 1], ghi bộ đệm và phát sự kiện OnSettingsChanged.
    /// </summary>
    /// <param name="value">Giá trị âm lượng mong muốn.</param>
    public static void SetMasterVolume(float value)
    {
        MasterVolume = Mathf.Clamp01(value);
        WritePrefs(false);
        OnSettingsChanged?.Invoke();
    }

    /// <summary>
    /// Thiết lập âm lượng nhạc nền, kẹp giá trị trong đoạn [0, 1], ghi bộ đệm và phát sự kiện OnSettingsChanged.
    /// </summary>
    /// <param name="value">Giá trị âm lượng mong muốn.</param>
    public static void SetBgmVolume(float value)
    {
        BgmVolume = Mathf.Clamp01(value);
        WritePrefs(false);
        OnSettingsChanged?.Invoke();
    }

    /// <summary>
    /// Thiết lập âm lượng hiệu ứng SFX, kẹp giá trị trong đoạn [0, 1], ghi bộ đệm và phát sự kiện OnSettingsChanged.
    /// </summary>
    /// <param name="value">Giá trị âm lượng mong muốn.</param>
    public static void SetSfxVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        WritePrefs(false);
        OnSettingsChanged?.Invoke();
    }

    /// <summary>
    /// Bật hoặc tắt chế độ im lặng toàn bộ game, lưu ngay xuống đĩa và thông báo thay đổi.
    /// </summary>
    /// <param name="muted">True để tắt tiếng, false để bật tiếng.</param>
    public static void SetMuted(bool muted)
    {
        IsMuted = muted;
        WritePrefs(true);
        OnSettingsChanged?.Invoke();
    }

    /// <summary>
    /// Bật hoặc tắt hiệu ứng rung màn hình, lưu ngay xuống đĩa và thông báo thay đổi.
    /// </summary>
    /// <param name="enabled">True để bật rung màn hình, false để tắt.</param>
    public static void SetScreenShake(bool enabled)
    {
        IsScreenShakeEnabled = enabled;
        WritePrefs(true);
        OnSettingsChanged?.Invoke();
    }

    /// <summary>
    /// Thiết lập chế độ toàn màn hình (áp dụng ngay trên bản build desktop), lưu xuống đĩa và thông báo thay đổi.
    /// </summary>
    /// <param name="fullscreen">True cho toàn màn hình, false cho chế độ cửa sổ.</param>
    public static void SetFullscreen(bool fullscreen)
    {
        IsFullscreen = fullscreen;
#if !UNITY_EDITOR && !UNITY_ANDROID && !UNITY_IOS
        Screen.fullScreen = fullscreen;
#endif
        WritePrefs(true);
        OnSettingsChanged?.Invoke();
    }

    /// <summary>
    /// Đặt lại toàn bộ cài đặt về giá trị mặc định, áp dụng chế độ toàn màn hình trên desktop, lưu xuống đĩa và phát sự kiện.
    /// </summary>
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
        WritePrefs(true);
        OnSettingsChanged?.Invoke();
    }

}
