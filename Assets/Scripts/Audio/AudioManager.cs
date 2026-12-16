using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// AudioManager — Quản lý toàn bộ âm thanh (BGM & SFX) và cài đặt người chơi (Volume, Mute, Screen Shake).
/// Tự động tạo AudioClip dự phòng bằng tổng hợp âm thanh (procedural audio) nếu chưa có file âm thanh trong Resources/Audio.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public static float MasterVolume => PlayerSettings.MasterVolume;
    public static float BgmVolume => PlayerSettings.BgmVolume;
    public static float SfxVolume => PlayerSettings.SfxVolume;
    public static bool IsMuted => PlayerSettings.IsMuted;
    public static bool IsScreenShakeEnabled => PlayerSettings.IsScreenShakeEnabled;
    public static bool IsFullscreen => PlayerSettings.IsFullscreen;
    public static event Action OnSettingsChanged
    {
        add => PlayerSettings.OnSettingsChanged += value;
        remove => PlayerSettings.OnSettingsChanged -= value;
    }

    private AudioSource bgmSource;
    private AudioSource sfxSource;
    private AudioSource voiceSource;
    private AudioSource ultimateSource;

    private readonly AudioClipLibrary clips = new AudioClipLibrary();
    private string currentBgmKey = string.Empty;
    private float bgmDuckMultiplier = 1f;
    private Coroutine bgmDuckCoroutine;

    public static AudioManager ResolveInstance()
    {
        if (Instance != null) return Instance;
        Instance = FindAnyObjectByType<AudioManager>();
        if (Instance != null) return Instance;

        GameObject go = new GameObject("AudioManager");
        Instance = go.AddComponent<AudioManager>();
        DontDestroyOnLoad(go);
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        SetupAudioSources();
        PlayerSettings.Load();
        PlayerSettings.OnSettingsChanged += ApplyVolumes;
        ApplyVolumes();

        SceneManager.sceneLoaded += OnSceneLoaded;
        PlayBgmForScene(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            PlayerSettings.OnSettingsChanged -= ApplyVolumes;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void SetupAudioSources()
    {
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.spatialBlend = 0f;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        voiceSource = gameObject.AddComponent<AudioSource>();
        voiceSource.loop = false;
        voiceSource.playOnAwake = false;
        voiceSource.spatialBlend = 0f;

        ultimateSource = gameObject.AddComponent<AudioSource>();
        ultimateSource.loop = false;
        ultimateSource.playOnAwake = false;
        ultimateSource.spatialBlend = 0f;
    }

    private void ApplyVolumes()
    {
        float effectiveMaster = IsMuted ? 0f : MasterVolume;
        if (bgmSource != null)
        {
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
        AudioListener.volume = IsMuted ? 0f : 1f;
    }

    public void SetMasterVolume(float value) => PlayerSettings.SetMasterVolume(value);
    public void SetBgmVolume(float value) => PlayerSettings.SetBgmVolume(value);
    public void SetSfxVolume(float value) => PlayerSettings.SetSfxVolume(value);
    public void SetMuted(bool muted) => PlayerSettings.SetMuted(muted);
    public void SetScreenShake(bool enabled) => PlayerSettings.SetScreenShake(enabled);
    public void SetFullscreen(bool fullscreen) => PlayerSettings.SetFullscreen(fullscreen);
    public void ResetToDefaults() => PlayerSettings.ResetToDefaults();

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (ultimateSource != null && ultimateSource.isPlaying)
        {
            ultimateSource.Stop();
        }
        PlayBgmForScene(scene.name);
    }

    public void PlayBgmForScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;

        string key = "bgm_menu";
        if (sceneName.StartsWith(GameScenes.Combat, StringComparison.OrdinalIgnoreCase))
            key = ResolveCombatBgmKey(sceneName);
        else if (sceneName.Equals(GameScenes.Forge, StringComparison.OrdinalIgnoreCase))
            key = "bgm_forge";
        else if (sceneName.Equals(GameScenes.StageMap, StringComparison.OrdinalIgnoreCase))
            key = "bgm_map";

        PlayBgmByKey(key);
    }

    public void PlayCombatBgmForStage(int stageIndex, int totalStages = 3)
    {
        string activeScene = SceneManager.GetActiveScene().name;
        string key = ResolveCombatBgmKey(activeScene, stageIndex, totalStages);
        PlayBgmByKey(key);
    }

    private string ResolveCombatBgmKey(string sceneName = null, int stageOverride = -1, int totalStagesOverride = -1)
    {
        if (!string.IsNullOrEmpty(sceneName))
        {
            if (sceneName.EndsWith("Stage3", StringComparison.OrdinalIgnoreCase))
                return "bgm_boss";
            if (sceneName.EndsWith("Stage1", StringComparison.OrdinalIgnoreCase) ||
                sceneName.EndsWith("Stage2", StringComparison.OrdinalIgnoreCase))
                return "bgm_combat";
        }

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

    private void PlayBgmByKey(string key)
    {
        AudioClip clip = clips.GetOrCreateClip(key);
        if (bgmSource == null || clip == null) return;

        // Giữ nhạc phát liền mạch nếu chuyển giữa các màn dùng chung bản nhạc (như MainMenu <-> StageMap)
        if (bgmSource.clip == clip && bgmSource.isPlaying)
        {
            currentBgmKey = key;
            return;
        }

        currentBgmKey = key;
        bgmSource.clip = clip;
        bgmSource.loop = true;
        bgmSource.Play();
    }

    // ─── SFX Public API ───────────────────────────────────────────────────────────

    public void PlayButtonClick() => PlaySfx("sfx_click", 0.7f);
    public void PlayDiceRoll() => PlaySfx("sfx_dice_roll", 0.9f);
    public void PlayAttack() => PlaySfx("sfx_attack", 0.95f);
    public void PlayShield() => PlaySfx("sfx_shield", 0.85f);
    public void PlayFire() => PlaySfx("sfx_fire", 0.9f);
    public void PlayPoison() => PlaySfx("sfx_poison", 0.85f);
    public void PlayLightning() => PlaySfx("sfx_lightning", 0.95f);
    public void PlayThunderSlash() => PlaySfx("sfx_thunder_slash", 1.0f);
    public void PlayHeal() => PlaySfx("sfx_heal", 0.85f);
    public void PlayHit() => PlaySfx("sfx_hit", 0.85f);
    public void PlayForge() => PlaySfx("sfx_forge", 0.95f);
    public void PlayVictory() => PlaySfx("sfx_victory", 1.0f);
    public void PlayDefeat() => PlaySfx("sfx_defeat", 0.95f);

    /// <summary>
    /// Phát file âm thanh Kỹ năng Tối thượng (ultimateskill.mp3) trên kênh độc lập và trả về tổng thời lượng clip.
    /// </summary>
    public float PlayUltimateSkill()
    {
        AudioClip clip = clips.GetOrCreateClip("sfx_ultimate_skill");
        if (clip == null)
        {
            PlayThunderSlash();
            return 0f;
        }

        float duration = clip.length;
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

            if (bgmDuckCoroutine != null)
            {
                StopCoroutine(bgmDuckCoroutine);
            }
            bgmDuckCoroutine = StartCoroutine(DuckBgmTemporarilyCoroutine(0.22f, Mathf.Clamp(duration, 1.5f, 7.0f)));
        }

        return duration;
    }

    public void PlayFinishHim()
    {
        if (IsMuted || MasterVolume <= 0.001f || SfxVolume <= 0.001f) return;

        AudioClip clip = clips.GetOrCreateClip("sfx_finish_him");
        if (clip == null) return;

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

        if (bgmDuckCoroutine != null)
        {
            StopCoroutine(bgmDuckCoroutine);
        }
        bgmDuckCoroutine = StartCoroutine(DuckBgmTemporarilyCoroutine(0.35f, Mathf.Clamp(clip.length, 1.2f, 2.8f)));
    }

    private IEnumerator DuckBgmTemporarilyCoroutine(float duckFactor, float holdSeconds)
    {
        bgmDuckMultiplier = duckFactor;
        ApplyVolumes();

        yield return new WaitForSecondsRealtime(holdSeconds);

        float fadeDuration = 0.4f;
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            bgmDuckMultiplier = Mathf.Lerp(duckFactor, 1f, Mathf.Clamp01(elapsed / fadeDuration));
            ApplyVolumes();
            yield return null;
        }

        bgmDuckMultiplier = 1f;
        ApplyVolumes();
        bgmDuckCoroutine = null;
    }

    public void PlaySfx(string key, float volumeScale = 1f)
    {
        if (IsMuted || MasterVolume <= 0.001f || SfxVolume <= 0.001f) return;
        if (sfxSource == null) return;

        AudioClip clip = clips.GetOrCreateClip(key);
        if (clip != null)
        {
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }
    }

    // ─── Clip Loading & Procedural Fallback ───────────────────────────────────────
}
