using System; // Thư viện lõi .NET (Action, StringComparison)
using System.Collections; // Thư viện hỗ trợ IEnumerator cho các Coroutine Unity
using UnityEngine; // Thư viện lõi của Unity (MonoBehaviour, AudioSource, AudioClip, AudioListener, Mathf, Time)
using UnityEngine.SceneManagement; // Thư viện quản lý Scene của Unity (SceneManager, Scene, LoadSceneMode)

/// <summary>
/// AudioManager — Quản lý toàn bộ âm thanh (BGM, SFX, Voice, Ultimate) và làm cầu nối tới cài đặt người chơi (Volume, Mute, Screen Shake, Fullscreen).
/// Tự động tạo AudioClip dự phòng bằng tổng hợp âm thanh (procedural audio) nếu chưa có file âm thanh trong Resources/Audio.
/// Hoạt động theo mẫu Singleton tồn tại xuyên suốt các Scene (DontDestroyOnLoad).
/// </summary>
public class AudioManager : MonoBehaviour
{
    /// <summary>Thể hiện Singleton duy nhất của AudioManager trong toàn bộ ứng dụng, kiểu AudioManager.</summary>
    public static AudioManager Instance { get; private set; }

    /// <summary>Âm lượng tổng (0..1), chuyển tiếp từ PlayerSettings, kiểu float.</summary>
    public static float MasterVolume => PlayerSettings.MasterVolume;

    /// <summary>Âm lượng nhạc nền BGM (0..1), chuyển tiếp từ PlayerSettings, kiểu float.</summary>
    public static float BgmVolume => PlayerSettings.BgmVolume;

    /// <summary>Âm lượng hiệu ứng SFX (0..1), chuyển tiếp từ PlayerSettings, kiểu float.</summary>
    public static float SfxVolume => PlayerSettings.SfxVolume;

    /// <summary>Trạng thái tắt tiếng toàn bộ game, chuyển tiếp từ PlayerSettings, kiểu bool.</summary>
    public static bool IsMuted => PlayerSettings.IsMuted;

    /// <summary>Trạng thái bật/tắt rung màn hình, chuyển tiếp từ PlayerSettings, kiểu bool.</summary>
    public static bool IsScreenShakeEnabled => PlayerSettings.IsScreenShakeEnabled;

    /// <summary>Trạng thái toàn màn hình, chuyển tiếp từ PlayerSettings, kiểu bool.</summary>
    public static bool IsFullscreen => PlayerSettings.IsFullscreen;

    /// <summary>Sự kiện phát ra mỗi khi bất kỳ cài đặt nào thay đổi, ủy quyền cho PlayerSettings.OnSettingsChanged, kiểu Action.</summary>
    public static event Action OnSettingsChanged
    {
        add => PlayerSettings.OnSettingsChanged += value;
        remove => PlayerSettings.OnSettingsChanged -= value;
    }

    /// <summary>Nguồn phát nhạc nền BGM (lặp vô hạn), kiểu AudioSource.</summary>
    private AudioSource bgmSource;

    /// <summary>Nguồn phát hiệu ứng âm thanh ngắn (SFX) dạng PlayOneShot, kiểu AudioSource.</summary>
    private AudioSource sfxSource;

    /// <summary>Nguồn phát giọng nói đặc biệt (như câu hô Finish Him), kiểu AudioSource.</summary>
    private AudioSource voiceSource;

    /// <summary>Nguồn phát độc lập dành riêng cho âm thanh Kỹ năng Tối thượng (Ultimate Skill), kiểu AudioSource.</summary>
    private AudioSource ultimateSource;

    /// <summary>Thư viện quản lý nạp và cache AudioClip (từ Resources hoặc ProceduralAudio), kiểu AudioClipLibrary.</summary>
    private readonly AudioClipLibrary clips = new AudioClipLibrary();

    /// <summary>Hệ số giảm âm lượng tạm thời của BGM (audio ducking) khi có giọng nói hoặc chiêu cuối (mặc định 1f), kiểu float.</summary>
    private float bgmDuckMultiplier = 1f;

    /// <summary>Tham chiếu tới Coroutine đang thực hiện hiệu ứng giảm và hồi âm lượng BGM, kiểu Coroutine.</summary>
    private Coroutine bgmDuckCoroutine;

    /// <summary>
    /// Tìm hoặc tự động tạo mới thể hiện AudioManager nếu chưa tồn tại trong Scene.
    /// </summary>
    /// <returns>Thể hiện AudioManager hợp lệ duy nhất.</returns>
    public static AudioManager ResolveInstance()
    {
        if (Instance != null) return Instance;
        // Tìm AudioManager sẵn có trong Scene trước khi tạo mới
        Instance = FindAnyObjectByType<AudioManager>();
        if (Instance != null) return Instance;

        // Khởi tạo GameObject mới chứa AudioManager và đánh dấu không bị hủy khi chuyển Scene
        GameObject go = new GameObject("AudioManager");
        Instance = go.AddComponent<AudioManager>();
        DontDestroyOnLoad(go);
        return Instance;
    }

    /// <summary>
    /// Khởi tạo Singleton, cấu hình các AudioSource, tải cài đặt người chơi, lắng nghe sự kiện chuyển Scene và phát nhạc nền mở đầu.
    /// </summary>
    private void Awake()
    {
        // Đảm bảo chỉ có một AudioManager duy nhất tồn tại
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Tạo 4 kênh AudioSource và áp dụng cấu hình âm lượng từ PlayerSettings
        SetupAudioSources();
        PlayerSettings.Load();
        PlayerSettings.OnSettingsChanged += ApplyVolumes;
        ApplyVolumes();

        // Đăng ký sự kiện chuyển Scene và phát BGM cho Scene hiện tại
        SceneManager.sceneLoaded += OnSceneLoaded;
        PlayBgmForScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>
    /// Lưu các thay đổi cài đặt xuống đĩa, hủy đăng ký sự kiện và giải phóng tài nguyên âm thanh khi đối tượng bị hủy.
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this)
        {
            PlayerSettings.FlushToDisk();
            PlayerSettings.OnSettingsChanged -= ApplyVolumes;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            clips.Dispose();
            Instance = null;
        }
    }

    /// <summary>
    /// Ghi cài đặt đang chờ xuống đĩa khi ứng dụng bị tạm dừng (đưa xuống nền).
    /// </summary>
    /// <param name="paused">True nếu ứng dụng vừa chuyển sang trạng thái tạm dừng.</param>
    private void OnApplicationPause(bool paused)
    {
        if (paused) PlayerSettings.FlushToDisk();
    }

    /// <summary>
    /// Ghi cài đặt đang chờ xuống đĩa ngay trước khi ứng dụng thoát hẳn.
    /// </summary>
    private void OnApplicationQuit()
    {
        PlayerSettings.FlushToDisk();
    }

    /// <summary>
    /// Khởi tạo và cấu hình 4 kênh AudioSource 2D (BGM, SFX, Voice, Ultimate) trên cùng GameObject.
    /// </summary>
    private void SetupAudioSources()
    {
        // Kênh nhạc nền (BGM) chạy lặp liên tục
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.spatialBlend = 0f;

        // Kênh hiệu ứng ngắn (SFX) phát một lần
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        // Kênh giọng nói thông báo (Voice)
        voiceSource = gameObject.AddComponent<AudioSource>();
        voiceSource.loop = false;
        voiceSource.playOnAwake = false;
        voiceSource.spatialBlend = 0f;

        // Kênh âm thanh Kỹ năng Tối thượng
        ultimateSource = gameObject.AddComponent<AudioSource>();
        ultimateSource.loop = false;
        ultimateSource.playOnAwake = false;
        ultimateSource.spatialBlend = 0f;
    }

    /// <summary>
    /// Tính toán và cập nhật âm lượng thực tế cho tất cả AudioSource và AudioListener dựa trên PlayerSettings và hệ số ducking.
    /// </summary>
    private void ApplyVolumes()
    {
        // Âm lượng tổng thực tế bằng 0 nếu đang bật chế độ tắt tiếng
        float effectiveMaster = IsMuted ? 0f : MasterVolume;
        if (bgmSource != null)
        {
            // BGM được giảm nhẹ 0.60x để không lấn át SFX và nhân thêm hệ số ducking tạm thời
            bgmSource.volume = effectiveMaster * BgmVolume * 0.60f * bgmDuckMultiplier;
        }
        if (sfxSource != null)
        {
            sfxSource.volume = effectiveMaster * SfxVolume;
        }
        if (voiceSource != null)
        {
            voiceSource.volume = Mathf.Clamp01(effectiveMaster * SfxVolume);
        }
        if (ultimateSource != null)
        {
            ultimateSource.volume = Mathf.Clamp01(effectiveMaster * SfxVolume);
        }
        // Cập nhật âm lượng tổng của AudioListener toàn hệ thống
        AudioListener.volume = IsMuted ? 0f : 1f;
    }

    /// <summary>Cập nhật âm lượng tổng (Master Volume).</summary>
    /// <param name="value">Giá trị âm lượng trong khoảng [0, 1].</param>
    public void SetMasterVolume(float value) => PlayerSettings.SetMasterVolume(value);

    /// <summary>Cập nhật âm lượng nhạc nền (BGM Volume).</summary>
    /// <param name="value">Giá trị âm lượng trong khoảng [0, 1].</param>
    public void SetBgmVolume(float value) => PlayerSettings.SetBgmVolume(value);

    /// <summary>Cập nhật âm lượng hiệu ứng (SFX Volume).</summary>
    /// <param name="value">Giá trị âm lượng trong khoảng [0, 1].</param>
    public void SetSfxVolume(float value) => PlayerSettings.SetSfxVolume(value);

    /// <summary>Bật hoặc tắt chế độ im lặng toàn bộ game.</summary>
    /// <param name="muted">True để tắt tiếng, false để bật lại.</param>
    public void SetMuted(bool muted) => PlayerSettings.SetMuted(muted);

    /// <summary>Bật hoặc tắt hiệu ứng rung màn hình.</summary>
    /// <param name="enabled">True để bật rung màn hình, false để tắt.</param>
    public void SetScreenShake(bool enabled) => PlayerSettings.SetScreenShake(enabled);

    /// <summary>Chuyển đổi chế độ hiển thị toàn màn hình / cửa sổ.</summary>
    /// <param name="fullscreen">True cho toàn màn hình, false cho cửa sổ.</param>
    public void SetFullscreen(bool fullscreen) => PlayerSettings.SetFullscreen(fullscreen);

    /// <summary>Khôi phục toàn bộ cài đặt về giá trị mặc định ban đầu.</summary>
    public void ResetToDefaults() => PlayerSettings.ResetToDefaults();

    /// <summary>
    /// Xử lý khi một Scene mới được tải xong: dừng các âm thanh đặc biệt còn sót lại,
    /// khôi phục hệ số ducking của BGM và chuyển sang bản nhạc nền phù hợp với Scene mới.
    /// </summary>
    /// <param name="scene">Scene vừa được tải.</param>
    /// <param name="mode">Chế độ tải Scene (Single hoặc Additive).</param>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Dừng ngay âm thanh chiêu cuối hoặc giọng nói từ Scene trước nếu còn đang phát
        if (ultimateSource != null && ultimateSource.isPlaying)
            ultimateSource.Stop();
        if (voiceSource != null && voiceSource.isPlaying)
            voiceSource.Stop();
        // Hủy hiệu ứng hạ âm lượng BGM nếu đang chạy dở
        if (bgmDuckCoroutine != null)
        {
            StopCoroutine(bgmDuckCoroutine);
            bgmDuckCoroutine = null;
        }
        bgmDuckMultiplier = 1f;
        ApplyVolumes();

        // Phát bản nhạc nền tương ứng với Scene mới
        PlayBgmForScene(scene.name);
    }

    /// <summary>
    /// Xác định và phát bản nhạc nền (BGM) phù hợp dựa theo tên Scene hiện tại.
    /// </summary>
    /// <param name="sceneName">Tên Scene cần phát nhạc nền.</param>
    public void PlayBgmForScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        // Mặc định dùng nhạc menu; phân loại theo Combat, TheForge hoặc StageMap
        string key = "bgm_menu";
        if (sceneName.StartsWith(SceneNames.CombatScene, StringComparison.OrdinalIgnoreCase))
            key = ResolveCombatBgmKey(sceneName);
        else if (sceneName.Equals(SceneNames.TheForge, StringComparison.OrdinalIgnoreCase))
            key = "bgm_forge";
        else if (sceneName.Equals(SceneNames.StageMap, StringComparison.OrdinalIgnoreCase))
            key = "bgm_map";

        PlayBgmByKey(key);
    }

    /// <summary>
    /// Phát nhạc nền chiến đấu tương ứng với chỉ số ải cụ thể (nhạc thường cho ải đầu, nhạc Boss cho ải cuối).
    /// </summary>
    /// <param name="stageIndex">Chỉ số ải hiện tại (bắt đầu từ 1).</param>
    /// <param name="totalStages">Tổng số ải trong lượt chơi (mặc định 3).</param>
    public void PlayCombatBgmForStage(int stageIndex, int totalStages = 3)
    {
        string activeScene = SceneManager.GetActiveScene().name;
        string key = ResolveCombatBgmKey(activeScene, stageIndex, totalStages);
        PlayBgmByKey(key);
    }

    /// <summary>
    /// Xác định khóa nhạc chiến đấu ("bgm_combat" hoặc "bgm_boss") dựa trên tên Scene hoặc chỉ số ải hiện tại.
    /// </summary>
    /// <param name="sceneName">Tên Scene chiến đấu (có thể chứa hậu tố Stage1/Stage2/Stage3).</param>
    /// <param name="stageOverride">Chỉ số ải ghi đè (truyền giá trị dương để ưu tiên thay vì đọc GameManager).</param>
    /// <param name="totalStagesOverride">Tổng số ải ghi đè (truyền giá trị dương để ưu tiên).</param>
    /// <returns>Chuỗi khóa nhạc nền chiến đấu ("bgm_boss" hoặc "bgm_combat").</returns>
    private string ResolveCombatBgmKey(string sceneName = null, int stageOverride = -1, int totalStagesOverride = -1)
    {
        // Ưu tiên kiểm tra hậu tố tên Scene nếu có chỉ định rõ ải
        if (!string.IsNullOrEmpty(sceneName))
        {
            if (sceneName.EndsWith("Stage3", StringComparison.OrdinalIgnoreCase))
                return "bgm_boss";
            if (sceneName.EndsWith("Stage1", StringComparison.OrdinalIgnoreCase) ||
                sceneName.EndsWith("Stage2", StringComparison.OrdinalIgnoreCase))
                return "bgm_combat";
        }

        // Lấy thông tin ải hiện tại và tổng số ải từ tham số ghi đè hoặc GameManager
        int stage = stageOverride > 0
            ? stageOverride
            : (GameManager.Instance != null ? GameManager.Instance.currentStageIndex : 1);
        int totalStages = totalStagesOverride > 0
            ? totalStagesOverride
            : (GameManager.Instance != null ? GameManager.Instance.GetTotalStages() : 3);

        // Boss cuối (ải cuối cùng / từ ải 3 trở đi) dùng Conquer The Battle, 2 ải quái đầu dùng Strings Attached
        if ((totalStages >= 3 && stage >= totalStages) || stage >= 3)
            return "bgm_boss";

        return "bgm_combat";
    }

    /// <summary>
    /// Nạp và phát AudioClip nhạc nền theo khóa; bỏ qua nếu bản nhạc đó đang phát sẵn để tránh bị ngắt quãng.
    /// </summary>
    /// <param name="key">Khóa định danh bản nhạc nền cần phát.</param>
    private void PlayBgmByKey(string key)
    {
        AudioClip clip = clips.GetOrCreateClip(key);
        if (bgmSource == null || clip == null) return;

        // Giữ nhạc phát liền mạch nếu chuyển giữa các màn dùng chung bản nhạc (như MainMenu <-> StageMap)
        if (bgmSource.clip == clip && bgmSource.isPlaying)
            return;

        bgmSource.clip = clip;
        bgmSource.loop = true;
        bgmSource.Play();
    }

    // ─── SFX Public API ───────────────────────────────────────────────────────────

    /// <summary>Phát âm thanh nhấn nút UI.</summary>
    public void PlayButtonClick() => PlaySfx("sfx_click", 0.7f);

    /// <summary>Phát âm thanh tung xúc xắc.</summary>
    public void PlayDiceRoll() => PlaySfx("sfx_dice_roll", 0.9f);

    /// <summary>Phát âm thanh đòn tấn công vật lý.</summary>
    public void PlayAttack() => PlaySfx("sfx_attack", 0.95f);

    /// <summary>Phát âm thanh tạo khiên/giáp phòng thủ.</summary>
    public void PlayShield() => PlaySfx("sfx_shield", 0.85f);

    /// <summary>Phát âm thanh hiệu ứng nguyên tố Lửa.</summary>
    public void PlayFire() => PlaySfx("sfx_fire", 0.9f);

    /// <summary>Phát âm thanh hiệu ứng Độc.</summary>
    public void PlayPoison() => PlaySfx("sfx_poison", 0.85f);

    /// <summary>Phát âm thanh hiệu ứng Sét.</summary>
    public void PlayLightning() => PlaySfx("sfx_lightning", 0.95f);

    /// <summary>Phát âm thanh chém Sét (Thunder Slash).</summary>
    public void PlayThunderSlash() => PlaySfx("sfx_thunder_slash", 1.0f);

    /// <summary>Phát âm thanh hồi máu (Heal).</summary>
    public void PlayHeal() => PlaySfx("sfx_heal", 0.85f);

    /// <summary>Phát âm thanh trúng đòn / nhận sát thương.</summary>
    public void PlayHit() => PlaySfx("sfx_hit", 0.85f);

    /// <summary>Phát âm thanh rèn xúc xắc tại Lò Rèn.</summary>
    public void PlayForge() => PlaySfx("sfx_forge", 0.95f);

    /// <summary>Phát âm thanh chiến thắng trận đấu.</summary>
    public void PlayVictory() => PlaySfx("sfx_victory", 1.0f);

    /// <summary>Phát âm thanh thất bại trận đấu.</summary>
    public void PlayDefeat() => PlaySfx("sfx_defeat", 0.95f);

    /// <summary>
    /// Phát file âm thanh Kỹ năng Tối thượng (ultimateskill.mp3) trên kênh độc lập,
    /// đồng thời tạm thời hạ nhỏ nhạc nền (BGM ducking) và trả về tổng thời lượng clip.
    /// </summary>
    /// <returns>Thời lượng clip tính bằng giây, hoặc 0f nếu không tìm thấy clip và phải dùng âm thanh dự phòng.</returns>
    public float PlayUltimateSkill()
    {
        AudioClip clip = clips.GetOrCreateClip("sfx_ultimate_skill");
        if (clip == null)
        {
            // Nếu thiếu clip chiêu cuối thì phát âm thanh chém sét dự phòng
            PlayThunderSlash();
            return 0f;
        }

        float duration = clip.length;
        // Chỉ phát và hạ nhạc nền khi game không bị tắt tiếng và âm lượng SFX đang lớn hơn 0
        if (!IsMuted && MasterVolume > 0.001f && SfxVolume > 0.001f)
        {
            if (ultimateSource != null)
            {
                ultimateSource.Stop();
                ultimateSource.clip = clip;
                ultimateSource.Play();
            }
            else if (sfxSource != null)
            {
                sfxSource.PlayOneShot(clip, 1.0f);
            }

            // Hạ âm lượng BGM xuống 22% trong khoảng thời lượng clip (giới hạn 1.5s - 7.0s)
            if (bgmDuckCoroutine != null)
            {
                StopCoroutine(bgmDuckCoroutine);
            }
            bgmDuckCoroutine = StartCoroutine(DuckBgmTemporarilyCoroutine(0.22f, Mathf.Clamp(duration, 1.5f, 7.0f)));
        }

        return duration;
    }

    /// <summary>
    /// Phát câu thoại "Finish Him" trên kênh voice độc lập và tạm thời hạ nhỏ âm lượng nhạc nền.
    /// </summary>
    public void PlayFinishHim()
    {
        if (IsMuted || MasterVolume <= 0.001f || SfxVolume <= 0.001f) return;

        AudioClip clip = clips.GetOrCreateClip("sfx_finish_him");
        if (clip == null) return;

        // Ưu tiên phát trên kênh voiceSource riêng; nếu không có thì fallback sang sfxSource
        if (voiceSource != null)
        {
            voiceSource.Stop();
            voiceSource.clip = clip;
            voiceSource.Play();
        }
        else if (sfxSource != null)
        {
            sfxSource.PlayOneShot(clip, 1.0f);
        }

        // Hạ nhạc nền xuống 35% trong suốt thời lượng câu thoại (giới hạn 1.2s - 2.8s)
        if (bgmDuckCoroutine != null)
        {
            StopCoroutine(bgmDuckCoroutine);
        }
        bgmDuckCoroutine = StartCoroutine(DuckBgmTemporarilyCoroutine(0.35f, Mathf.Clamp(clip.length, 1.2f, 2.8f)));
    }

    /// <summary>
    /// Coroutine giảm tạm thời âm lượng BGM xuống hệ số duckFactor trong một khoảng thời gian thực,
    /// sau đó tăng dần mượt mà về lại mức bình thường (1f).
    /// </summary>
    /// <param name="duckFactor">Hệ số âm lượng BGM khi bị hạ (ví dụ 0.22f hoặc 0.35f).</param>
    /// <param name="holdSeconds">Thời gian giữ mức âm lượng thấp theo thời gian thực (giây).</param>
    /// <returns>IEnumerator điều khiển tiến trình Coroutine.</returns>
    private IEnumerator DuckBgmTemporarilyCoroutine(float duckFactor, float holdSeconds)
    {
        // Áp dụng ngay hệ số giảm âm lượng và giữ trong holdSeconds (không bị ảnh hưởng bởi Time.timeScale)
        bgmDuckMultiplier = duckFactor;
        ApplyVolumes();

        yield return new WaitForSecondsRealtime(holdSeconds);

        // Tăng dần âm lượng BGM trở về mức 100% trong 0.4 giây
        float fadeDuration = 0.4f;
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            bgmDuckMultiplier = Mathf.Lerp(duckFactor, 1f, Mathf.Clamp01(elapsed / fadeDuration));
            ApplyVolumes();
            yield return null;
        }

        // Đảm bảo khôi phục chính xác về 1f và giải phóng tham chiếu Coroutine
        bgmDuckMultiplier = 1f;
        ApplyVolumes();
        bgmDuckCoroutine = null;
    }

    /// <summary>
    /// Phát một hiệu ứng âm thanh (SFX) bất kỳ theo khóa định danh trên kênh sfxSource với tỷ lệ âm lượng tùy chọn.
    /// </summary>
    /// <param name="key">Khóa định danh SFX cần phát.</param>
    /// <param name="volumeScale">Tỷ lệ âm lượng cục bộ trong khoảng [0, 1] (mặc định 1f).</param>
    public void PlaySfx(string key, float volumeScale = 1f)
    {
        // Bỏ qua nếu game đang tắt tiếng hoặc âm lượng quá nhỏ
        if (IsMuted || MasterVolume <= 0.001f || SfxVolume <= 0.001f) return;
        if (sfxSource == null) return;

        AudioClip clip = clips.GetOrCreateClip(key);
        if (clip != null)
        {
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }
    }
}
