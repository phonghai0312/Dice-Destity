using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// SettingsModalUI — Menu Cài Đặt Hệ Thống (Âm Thanh, Hiển Thị, Gameplay & Điều Hướng Nhanh)
/// dùng chung đồng bộ cho Màn Hình Chính (MainMenu), Trong Trận (CombatScene), Bản Đồ Ải (StageMap) và Lò Rèn (TheForge).
/// </summary>
public class SettingsModalUI : MonoBehaviour
{
    public enum SettingsContext
    {
        Auto,
        MainMenu,
        Combat,
        StageMap,
        Forge
    }

    private static int lastToggleFrame = -1;
    private static int lastEscapeConsumedFrame = -1;
    private static Sprite cachedGearSprite;

    public static bool WasEscapeConsumedThisFrame => lastEscapeConsumedFrame == Time.frameCount;

    public static void MarkEscapeConsumed()
    {
        lastEscapeConsumedFrame = Time.frameCount;
    }

    /// <summary>
    /// Kiểm tra xem có bất kỳ cửa sổ hệ thống nào (Settings, Pause, Codex) đang mở hay không
    /// để chặn phím tắt gameplay bên dưới.
    /// </summary>
    public static bool IsAnyModalOpen
    {
        get
        {
            SettingsModalUI settings = FindAnyObjectByType<SettingsModalUI>();
            if (settings != null && settings.gameObject.activeInHierarchy) return true;

            DiceCodexModalUI codex = FindAnyObjectByType<DiceCodexModalUI>();
            if (codex != null && codex.gameObject.activeInHierarchy) return true;

            PauseMenuUI pause = FindAnyObjectByType<PauseMenuUI>();
            if (pause != null && pause.IsPauseModalOpen) return true;

            return false;
        }
    }

    private Slider masterSlider;
    private Slider bgmSlider;
    private Slider sfxSlider;
    private TextMeshProUGUI masterValText;
    private TextMeshProUGUI bgmValText;
    private TextMeshProUGUI sfxValText;

    private Button muteBtn;
    private TextMeshProUGUI muteBtnText;
    private Image muteBtnImg;

    private Button shakeBtn;
    private TextMeshProUGUI shakeBtnText;
    private Image shakeBtnImg;

    private Button fullscreenBtn;
    private TextMeshProUGUI fullscreenBtnText;
    private Image fullscreenBtnImg;

    private SettingsContext activeContext = SettingsContext.MainMenu;
    private Action onClosedCallback;

    public static SettingsModalUI ToggleOrCreate(Transform parentCanvas, bool showCodexButton = false)
    {
        SettingsContext inferred = ResolveContextFromScene(showCodexButton);
        return ToggleOrCreate(parentCanvas, inferred, null);
    }

    public static SettingsModalUI ToggleOrCreate(
        Transform parentCanvas,
        SettingsContext context,
        Action onClosed = null)
    {
        // Chống lỗi double-trigger trong cùng 1 frame (ví dụ nút có cả persistent listener & runtime listener)
        if (lastToggleFrame == Time.frameCount)
        {
            return FindAnyObjectByType<SettingsModalUI>();
        }
        lastToggleFrame = Time.frameCount;

        if (parentCanvas == null)
        {
            Canvas c = FindRootCanvas();
            if (c != null) parentCanvas = c.transform;
        }
        if (parentCanvas == null) return null;

        SettingsContext resolvedContext = context == SettingsContext.Auto
            ? ResolveContextFromScene(false)
            : context;

        SettingsModalUI existing = parentCanvas.GetComponentInChildren<SettingsModalUI>(true);
        if (existing != null)
        {
            if (existing.activeContext != resolvedContext)
            {
                Destroy(existing.gameObject);
            }
            else
            {
                bool next = !existing.gameObject.activeSelf;
                existing.onClosedCallback = onClosed;
                existing.gameObject.SetActive(next);
                if (next)
                {
                    existing.transform.SetAsLastSibling();
                    existing.SyncFromAudioManager();
                }
                return existing;
            }
        }

        GameObject modalObj = new GameObject("SettingsModal", typeof(RectTransform), typeof(Image), typeof(Button));
        modalObj.transform.SetParent(parentCanvas, false);
        modalObj.transform.SetAsLastSibling();

        RectTransform modalRect = modalObj.GetComponent<RectTransform>();
        modalRect.anchorMin = Vector2.zero;
        modalRect.anchorMax = Vector2.one;
        modalRect.offsetMin = Vector2.zero;
        modalRect.offsetMax = Vector2.zero;

        Image backdropImg = modalObj.GetComponent<Image>();
        backdropImg.color = new Color(0.02f, 0.01f, 0.04f, 0.85f);

        SettingsModalUI ui = modalObj.AddComponent<SettingsModalUI>();
        ui.activeContext = resolvedContext;
        ui.onClosedCallback = onClosed;

        // Nhấp ra vùng nền tối bên ngoài hộp thoại sẽ đóng Settings
        Button backdropBtn = modalObj.GetComponent<Button>();
        backdropBtn.transition = Selectable.Transition.None;
        backdropBtn.onClick.AddListener(ui.CloseModal);

        ui.BuildUI();
        ui.SyncFromAudioManager();
        return ui;
    }

    public static SettingsContext ResolveContextFromScene(bool fallbackShowCodex = false)
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (!string.IsNullOrEmpty(sceneName))
        {
            if (sceneName.StartsWith("CombatScene", StringComparison.OrdinalIgnoreCase))
                return SettingsContext.Combat;
            if (sceneName.Equals("StageMap", StringComparison.OrdinalIgnoreCase))
                return SettingsContext.StageMap;
            if (sceneName.Equals("TheForge", StringComparison.OrdinalIgnoreCase))
                return SettingsContext.Forge;
            if (sceneName.Equals("MainMenu", StringComparison.OrdinalIgnoreCase))
                return SettingsContext.MainMenu;
        }
        return fallbackShowCodex ? SettingsContext.MainMenu : SettingsContext.Combat;
    }

    private static Canvas FindRootCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>();
        Canvas fallback = null;
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas c = canvases[i];
            if (c == null || !c.isActiveAndEnabled) continue;
            if (c.isRootCanvas) return c;
            if (fallback == null) fallback = c;
        }
        return fallback;
    }

    private void OnEnable()
    {
        AudioManager.OnSettingsChanged += SyncFromAudioManager;
    }

    private void OnDisable()
    {
        AudioManager.OnSettingsChanged -= SyncFromAudioManager;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            lastEscapeConsumedFrame = Time.frameCount;
            AudioManager.ResolveInstance().PlayButtonClick();
            CloseModal();
        }
    }

    public void CloseModal()
    {
        gameObject.SetActive(false);
        Action cb = onClosedCallback;
        onClosedCallback = null;
        cb?.Invoke();
    }

    private void BuildUI()
    {
        AudioManager.ResolveInstance();

        // Hộp thoại chính (chặn click xuyên qua ra backdrop)
        GameObject boxObj = new GameObject("DialogBox", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
        boxObj.transform.SetParent(transform, false);
        RectTransform boxRect = boxObj.GetComponent<RectTransform>();
        boxRect.anchorMin = new Vector2(0.5f, 0.5f);
        boxRect.anchorMax = new Vector2(0.5f, 0.5f);
        boxRect.sizeDelta = new Vector2(640f, 580f);
        boxRect.anchoredPosition = Vector2.zero;

        Image boxBg = boxObj.GetComponent<Image>();
        boxBg.color = new Color(0.08f, 0.07f, 0.14f, 0.98f);

        Button boxBlockBtn = boxObj.GetComponent<Button>();
        boxBlockBtn.transition = Selectable.Transition.None;

        Outline outline = boxObj.GetComponent<Outline>();
        outline.effectColor = new Color(0.90f, 0.72f, 0.28f, 0.96f);
        outline.effectDistance = new Vector2(2f, -2f);

        // Icon bánh răng vàng + Tiêu đề
        GameObject gearGo = new GameObject("HeaderGearIcon", typeof(RectTransform), typeof(Image));
        gearGo.transform.SetParent(boxObj.transform, false);
        RectTransform gearRt = gearGo.GetComponent<RectTransform>();
        gearRt.anchoredPosition = new Vector2(-168f, 244f);
        gearRt.sizeDelta = new Vector2(28f, 28f);
        Image gearImg = gearGo.GetComponent<Image>();
        gearImg.sprite = GetGearIconSprite();
        gearImg.color = new Color(0.98f, 0.82f, 0.34f, 1f);
        gearImg.raycastTarget = false;

        CreateLabel(
            boxObj.transform,
            "TitleText",
            "CÀI ĐẶT HỆ THỐNG",
            new Vector2(16f, 244f),
            new Vector2(380f, 40f),
            26f,
            FontStyles.Bold,
            new Color(0.98f, 0.82f, 0.34f, 1f),
            TextAlignmentOptions.Center);

        CreateLabel(
            boxObj.transform,
            "ContextSubtitle",
            GetContextSubtitle(),
            new Vector2(0f, 212f),
            new Vector2(520f, 24f),
            13.5f,
            FontStyles.Normal,
            new Color(0.72f, 0.76f, 0.86f, 0.92f),
            TextAlignmentOptions.Center);

        // Nút [X] góc phải trên hộp thoại
        Button topCloseBtn = CreateActionButton(
            boxObj.transform,
            "TopCloseButton",
            "X",
            new Vector2(282f, 244f),
            new Vector2(38f, 38f),
            new Color(0.42f, 0.14f, 0.16f, 0.96f),
            new Color(0.95f, 0.42f, 0.42f, 0.9f),
            16f,
            out _,
            out _);
        topCloseBtn.onClick.AddListener(() =>
        {
            AudioManager.ResolveInstance().PlayButtonClick();
            CloseModal();
        });

        CreateDivider(boxObj.transform, "TopDivider", 192f);

        // --- 3 THANH TRƯỢT ÂM LƯỢNG ---
        CreateSliderRow(boxObj.transform, "Âm lượng tổng (Master)", 150f, out masterSlider, out masterValText, val =>
        {
            AudioManager.ResolveInstance().SetMasterVolume(val);
        });

        CreateSliderRow(boxObj.transform, "Nhạc nền (Music / BGM)", 86f, out bgmSlider, out bgmValText, val =>
        {
            AudioManager.ResolveInstance().SetBgmVolume(val);
        });

        CreateSliderRow(boxObj.transform, "Hiệu ứng âm thanh (SFX)", 22f, out sfxSlider, out sfxValText, val =>
        {
            AudioManager.ResolveInstance().SetSfxVolume(val);
        });

        // --- HÀNG NÚT BẬT/TẮT 1: MUTE & RUNG MÀN HÌNH ---
        muteBtn = CreateActionButton(
            boxObj.transform,
            "MuteToggleButton",
            "ÂM THANH: ĐANG BẬT",
            new Vector2(-139f, -44f),
            new Vector2(262f, 44f),
            new Color(0.16f, 0.24f, 0.36f, 1f),
            new Color(0.45f, 0.70f, 0.95f, 0.9f),
            14.5f,
            out muteBtnImg,
            out muteBtnText);
        muteBtn.onClick.AddListener(() =>
        {
            AudioManager mgr = AudioManager.ResolveInstance();
            mgr.SetMuted(!AudioManager.IsMuted);
            if (!AudioManager.IsMuted) mgr.PlayButtonClick();
        });

        shakeBtn = CreateActionButton(
            boxObj.transform,
            "ShakeToggleButton",
            "RUNG MÀN HÌNH: BẬT",
            new Vector2(139f, -44f),
            new Vector2(262f, 44f),
            new Color(0.14f, 0.36f, 0.22f, 1f),
            new Color(0.40f, 0.88f, 0.56f, 0.9f),
            14.5f,
            out shakeBtnImg,
            out shakeBtnText);
        shakeBtn.onClick.AddListener(() =>
        {
            AudioManager mgr = AudioManager.ResolveInstance();
            mgr.SetScreenShake(!AudioManager.IsScreenShakeEnabled);
            mgr.PlayButtonClick();
        });

        // --- HÀNG NÚT BẬT/TẮT 2: TOÀN MÀN HÌNH + THỬ ÂM THANH + MẶC ĐỊNH ---
        fullscreenBtn = CreateActionButton(
            boxObj.transform,
            "FullscreenToggleButton",
            "HIỂN THỊ: TOÀN MÀN HÌNH",
            new Vector2(-139f, -98f),
            new Vector2(262f, 42f),
            new Color(0.18f, 0.22f, 0.34f, 1f),
            new Color(0.52f, 0.68f, 0.92f, 0.88f),
            13.5f,
            out fullscreenBtnImg,
            out fullscreenBtnText);
        fullscreenBtn.onClick.AddListener(() =>
        {
            AudioManager mgr = AudioManager.ResolveInstance();
            mgr.SetFullscreen(!AudioManager.IsFullscreen);
            mgr.PlayButtonClick();
        });

        Button testBtn = CreateActionButton(
            boxObj.transform,
            "TestSfxButton",
            "THỬ ÂM",
            new Vector2(71f, -98f),
            new Vector2(126f, 42f),
            new Color(0.24f, 0.20f, 0.38f, 1f),
            new Color(0.72f, 0.56f, 0.96f, 0.9f),
            13.5f,
            out _,
            out _);
        testBtn.onClick.AddListener(() => AudioManager.ResolveInstance().PlayForge());

        Button resetBtn = CreateActionButton(
            boxObj.transform,
            "ResetSettingsButton",
            "MẶC ĐỊNH",
            new Vector2(207f, -98f),
            new Vector2(126f, 42f),
            new Color(0.36f, 0.24f, 0.12f, 1f),
            new Color(0.92f, 0.70f, 0.30f, 0.9f),
            13.5f,
            out _,
            out _);
        resetBtn.onClick.AddListener(() =>
        {
            AudioManager mgr = AudioManager.ResolveInstance();
            mgr.ResetToDefaults();
            mgr.PlayButtonClick();
        });

        CreateDivider(boxObj.transform, "BottomDivider", -136f);

        // --- CỤM NÚT ĐIỀU HƯỚNG DƯỚI CÙNG THEO NGỮ CẢNH MÀN HÌNH ---
        BuildContextFooterButtons(boxObj.transform);
    }

    private void BuildContextFooterButtons(Transform boxParent)
    {
        switch (activeContext)
        {
            case SettingsContext.MainMenu:
            {
                Button codexBtn = CreateActionButton(
                    boxParent,
                    "OpenCodexButton",
                    "BÁCH KHOA XÚC XẮC (13 MẶT)",
                    new Vector2(0f, -176f),
                    new Vector2(540f, 44f),
                    new Color(0.14f, 0.28f, 0.48f, 1f),
                    new Color(0.38f, 0.78f, 1f, 0.9f),
                    15f,
                    out _,
                    out _);
                codexBtn.onClick.AddListener(OpenCodexFromSettings);

                Button closeBtn = CreateActionButton(
                    boxParent,
                    "CloseSettingsButton",
                    "ĐÓNG CÀI ĐẶT [ESC]",
                    new Vector2(0f, -234f),
                    new Vector2(320f, 48f),
                    new Color(0.55f, 0.16f, 0.16f, 1f),
                    new Color(1f, 0.48f, 0.45f, 0.92f),
                    15.5f,
                    out _,
                    out _);
                closeBtn.onClick.AddListener(() =>
                {
                    AudioManager.ResolveInstance().PlayButtonClick();
                    CloseModal();
                });
                break;
            }

            case SettingsContext.Combat:
            {
                Button codexBtn = CreateActionButton(
                    boxParent,
                    "CombatCodexButton",
                    "BÁCH KHOA & TÚI XÚC XẮC",
                    new Vector2(-139f, -176f),
                    new Vector2(262f, 44f),
                    new Color(0.14f, 0.28f, 0.48f, 1f),
                    new Color(0.38f, 0.78f, 1f, 0.9f),
                    14f,
                    out _,
                    out _);
                codexBtn.onClick.AddListener(OpenCodexFromSettings);

                Button restartBtn = CreateActionButton(
                    boxParent,
                    "CombatRestartRunButton",
                    "CHƠI LẠI TỪ ĐẦU (ẢI 1)",
                    new Vector2(139f, -176f),
                    new Vector2(262f, 44f),
                    new Color(0.46f, 0.25f, 0.08f, 1f),
                    new Color(0.98f, 0.76f, 0.26f, 0.9f),
                    14f,
                    out _,
                    out _);
                restartBtn.onClick.AddListener(RestartRunFromSettings);

                Button mainMenuBtn = CreateActionButton(
                    boxParent,
                    "CombatMainMenuButton",
                    "VỀ MÀN HÌNH CHÍNH",
                    new Vector2(-139f, -234f),
                    new Vector2(262f, 48f),
                    new Color(0.50f, 0.14f, 0.16f, 1f),
                    new Color(1f, 0.45f, 0.45f, 0.9f),
                    14.5f,
                    out _,
                    out _);
                mainMenuBtn.onClick.AddListener(ReturnToMainMenuFromSettings);

                Button resumeBtn = CreateActionButton(
                    boxParent,
                    "ResumeCombatButton",
                    "TIẾP TỤC TRẬN ĐẤU [ESC]",
                    new Vector2(139f, -234f),
                    new Vector2(262f, 48f),
                    new Color(0.14f, 0.40f, 0.24f, 1f),
                    new Color(0.38f, 0.94f, 0.58f, 0.95f),
                    14.5f,
                    out _,
                    out _);
                resumeBtn.onClick.AddListener(() =>
                {
                    AudioManager.ResolveInstance().PlayButtonClick();
                    CloseModal();
                });
                break;
            }

            case SettingsContext.StageMap:
            {
                Button codexBtn = CreateActionButton(
                    boxParent,
                    "MapCodexInSettingsButton",
                    "BÁCH KHOA (13 MẶT)",
                    new Vector2(-139f, -176f),
                    new Vector2(262f, 44f),
                    new Color(0.14f, 0.28f, 0.48f, 1f),
                    new Color(0.38f, 0.78f, 1f, 0.9f),
                    14f,
                    out _,
                    out _);
                codexBtn.onClick.AddListener(OpenCodexFromSettings);

                Button restartBtn = CreateActionButton(
                    boxParent,
                    "MapRestartRunButton",
                    "CHƠI LẠI TỪ ĐẦU (ẢI 1)",
                    new Vector2(139f, -176f),
                    new Vector2(262f, 44f),
                    new Color(0.46f, 0.25f, 0.08f, 1f),
                    new Color(0.98f, 0.76f, 0.26f, 0.9f),
                    14f,
                    out _,
                    out _);
                restartBtn.onClick.AddListener(RestartRunFromSettings);

                Button mainMenuBtn = CreateActionButton(
                    boxParent,
                    "MapMainMenuButton",
                    "VỀ MÀN HÌNH CHÍNH",
                    new Vector2(-139f, -234f),
                    new Vector2(262f, 48f),
                    new Color(0.50f, 0.14f, 0.16f, 1f),
                    new Color(1f, 0.45f, 0.45f, 0.9f),
                    14.5f,
                    out _,
                    out _);
                mainMenuBtn.onClick.AddListener(ReturnToMainMenuFromSettings);

                Button resumeMapBtn = CreateActionButton(
                    boxParent,
                    "ResumeMapButton",
                    "TIẾP TỤC HÀNH TRÌNH [ESC]",
                    new Vector2(139f, -234f),
                    new Vector2(262f, 48f),
                    new Color(0.14f, 0.40f, 0.24f, 1f),
                    new Color(0.38f, 0.94f, 0.58f, 0.95f),
                    14.5f,
                    out _,
                    out _);
                resumeMapBtn.onClick.AddListener(() =>
                {
                    AudioManager.ResolveInstance().PlayButtonClick();
                    CloseModal();
                });
                break;
            }

            default: // Forge
            {
                Button backMapBtn = CreateActionButton(
                    boxParent,
                    "ForgeBackMapButton",
                    "VỀ BẢN ĐỒ ẢI",
                    new Vector2(-139f, -176f),
                    new Vector2(262f, 44f),
                    new Color(0.16f, 0.28f, 0.46f, 1f),
                    new Color(0.42f, 0.80f, 1f, 0.9f),
                    14f,
                    out _,
                    out _);
                backMapBtn.onClick.AddListener(() =>
                {
                    AudioManager.ResolveInstance().PlayButtonClick();
                    gameObject.SetActive(false);
                    GameManager gm = GameManager.ResolveInstance();
                    if (gm != null) gm.LoadStageMapScene();
                    else SceneManager.LoadScene("StageMap");
                });

                Button codexBtn = CreateActionButton(
                    boxParent,
                    "ForgeCodexButton",
                    "BÁCH KHOA (13 MẶT)",
                    new Vector2(139f, -176f),
                    new Vector2(262f, 44f),
                    new Color(0.24f, 0.20f, 0.38f, 1f),
                    new Color(0.70f, 0.58f, 0.96f, 0.9f),
                    14f,
                    out _,
                    out _);
                codexBtn.onClick.AddListener(OpenCodexFromSettings);

                Button mainMenuBtn = CreateActionButton(
                    boxParent,
                    "ForgeMainMenuButton",
                    "VỀ MÀN HÌNH CHÍNH",
                    new Vector2(-139f, -234f),
                    new Vector2(262f, 48f),
                    new Color(0.50f, 0.14f, 0.16f, 1f),
                    new Color(1f, 0.45f, 0.45f, 0.9f),
                    14.5f,
                    out _,
                    out _);
                mainMenuBtn.onClick.AddListener(ReturnToMainMenuFromSettings);

                Button resumeForgeBtn = CreateActionButton(
                    boxParent,
                    "ResumeForgeButton",
                    "TIẾP TỤC RÈN [ESC]",
                    new Vector2(139f, -234f),
                    new Vector2(262f, 48f),
                    new Color(0.14f, 0.40f, 0.24f, 1f),
                    new Color(0.38f, 0.94f, 0.58f, 0.95f),
                    14.5f,
                    out _,
                    out _);
                resumeForgeBtn.onClick.AddListener(() =>
                {
                    AudioManager.ResolveInstance().PlayButtonClick();
                    CloseModal();
                });
                break;
            }
        }
    }

    private string GetContextSubtitle()
    {
        switch (activeContext)
        {
            case SettingsContext.MainMenu:
                return "Màn Hình Chính • Tùy chỉnh âm thanh & hiển thị";
            case SettingsContext.Combat:
                return "Trong Trận Đấu • Tạm dừng thao tác bàn đấu";
            case SettingsContext.StageMap:
                return "Bản Đồ Hành Trình • Cài đặt & quản lý lượt chơi";
            case SettingsContext.Forge:
                return "Lò Rèn Huyền Thuật • Cài đặt & điều hướng";
            default:
                return "Tùy chỉnh âm thanh & trải nghiệm";
        }
    }

    private void OpenCodexFromSettings()
    {
        AudioManager.ResolveInstance().PlayButtonClick();
        Transform parentTr = transform.parent;
        gameObject.SetActive(false);
        DiceCodexModalUI.ToggleOrCreate(parentTr);
    }

    private void RestartRunFromSettings()
    {
        AudioManager.ResolveInstance().PlayButtonClick();
        gameObject.SetActive(false);
        GameManager gm = GameManager.ResolveInstance();
        if (gm != null) gm.StartNewRun();
        else SceneManager.LoadScene("CombatScene");
    }

    private void ReturnToMainMenuFromSettings()
    {
        AudioManager.ResolveInstance().PlayButtonClick();
        gameObject.SetActive(false);
        GameManager gm = GameManager.ResolveInstance();
        if (gm != null) gm.LoadMainMenu();
        else SceneManager.LoadScene("MainMenu");
    }

    private void SyncFromAudioManager()
    {
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(AudioManager.MasterVolume);
        if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(AudioManager.BgmVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(AudioManager.SfxVolume);

        if (masterValText != null) masterValText.text = Mathf.RoundToInt(AudioManager.MasterVolume * 100f) + "%";
        if (bgmValText != null) bgmValText.text = Mathf.RoundToInt(AudioManager.BgmVolume * 100f) + "%";
        if (sfxValText != null) sfxValText.text = Mathf.RoundToInt(AudioManager.SfxVolume * 100f) + "%";

        if (muteBtnText != null && muteBtnImg != null)
        {
            muteBtnText.text = AudioManager.IsMuted ? "TẮT TIẾNG: ĐANG BẬT" : "ÂM THANH: ĐANG BẬT";
            muteBtnImg.color = AudioManager.IsMuted
                ? new Color(0.52f, 0.16f, 0.18f, 1f)
                : new Color(0.16f, 0.24f, 0.36f, 1f);
        }

        if (shakeBtnText != null && shakeBtnImg != null)
        {
            shakeBtnText.text = AudioManager.IsScreenShakeEnabled ? "RUNG MÀN HÌNH: BẬT" : "RUNG MÀN HÌNH: TẮT";
            shakeBtnImg.color = AudioManager.IsScreenShakeEnabled
                ? new Color(0.14f, 0.36f, 0.22f, 1f)
                : new Color(0.26f, 0.22f, 0.28f, 1f);
        }

        if (fullscreenBtnText != null && fullscreenBtnImg != null)
        {
            fullscreenBtnText.text = AudioManager.IsFullscreen ? "HIỂN THỊ: TOÀN MÀN HÌNH" : "HIỂN THỊ: CỬA SỔ";
            fullscreenBtnImg.color = AudioManager.IsFullscreen
                ? new Color(0.18f, 0.28f, 0.44f, 1f)
                : new Color(0.24f, 0.22f, 0.30f, 1f);
        }
    }

    private void CreateDivider(Transform parent, string name, float yPos)
    {
        GameObject divGo = new GameObject(name, typeof(RectTransform), typeof(Image));
        divGo.transform.SetParent(parent, false);
        RectTransform rt = divGo.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, yPos);
        rt.sizeDelta = new Vector2(560f, 2f);
        Image img = divGo.GetComponent<Image>();
        img.color = new Color(0.75f, 0.60f, 0.24f, 0.45f);
        img.raycastTarget = false;
    }

    private void CreateSliderRow(Transform parent, string label, float yPos, out Slider slider, out TextMeshProUGUI valueTmp, UnityEngine.Events.UnityAction<float> onChanged)
    {
        CreateLabel(parent, label + "_Label", label, new Vector2(-110f, yPos + 15f), new Vector2(320f, 24f), 15.5f, FontStyles.Bold, new Color(0.92f, 0.90f, 0.86f, 1f), TextAlignmentOptions.Left);
        valueTmp = CreateLabel(parent, label + "_Value", "100%", new Vector2(225f, yPos + 15f), new Vector2(90f, 24f), 15.5f, FontStyles.Bold, new Color(0.96f, 0.80f, 0.34f, 1f), TextAlignmentOptions.Right);

        GameObject sliderGo = new GameObject(label + "_Slider", typeof(RectTransform), typeof(Slider));
        sliderGo.transform.SetParent(parent, false);
        RectTransform sRt = sliderGo.GetComponent<RectTransform>();
        sRt.anchoredPosition = new Vector2(0f, yPos - 10f);
        sRt.sizeDelta = new Vector2(540f, 22f);

        // Background
        GameObject bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(sliderGo.transform, false);
        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.25f);
        bgRt.anchorMax = new Vector2(1f, 0.75f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        bgGo.GetComponent<Image>().color = new Color(0.18f, 0.16f, 0.25f, 1f);

        // Fill Area
        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderGo.transform, false);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.25f);
        faRt.anchorMax = new Vector2(1f, 0.75f);
        faRt.offsetMin = new Vector2(4f, 0f);
        faRt.offsetMax = new Vector2(-4f, 0f);

        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(fillArea.transform, false);
        RectTransform fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        fillGo.GetComponent<Image>().color = new Color(0.92f, 0.72f, 0.24f, 1f);

        // Handle Slide Area
        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderGo.transform, false);
        RectTransform haRt = handleArea.GetComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(10f, 0f);
        haRt.offsetMax = new Vector2(-10f, 0f);

        GameObject handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleGo.transform.SetParent(handleArea.transform, false);
        RectTransform hRt = handleGo.GetComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(22f, 22f);
        handleGo.GetComponent<Image>().color = new Color(1f, 0.90f, 0.48f, 1f);

        slider = sliderGo.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.fillRect = fillRt;
        slider.handleRect = hRt;
        slider.targetGraphic = handleGo.GetComponent<Image>();
        slider.onValueChanged.AddListener(onChanged);
    }

    private TextMeshProUGUI CreateLabel(Transform parent, string name, string text, Vector2 pos, Vector2 size, float fontSize, FontStyles style, Color color, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    private Button CreateActionButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, Color borderColor, float fontSize, out Image bgImg, out TextMeshProUGUI labelTmp)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        bgImg = go.GetComponent<Image>();
        bgImg.color = bgColor;

        Outline ol = go.GetComponent<Outline>();
        ol.effectColor = borderColor;
        ol.effectDistance = new Vector2(1.5f, -1.5f);

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = bgImg;

        GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(go.transform, false);
        RectTransform txtRt = txtGo.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(6f, 2f);
        txtRt.offsetMax = new Vector2(-6f, -2f);

        labelTmp = txtGo.GetComponent<TextMeshProUGUI>();
        labelTmp.text = label;
        labelTmp.fontSize = fontSize;
        labelTmp.fontStyle = FontStyles.Bold;
        labelTmp.alignment = TextAlignmentOptions.Center;
        labelTmp.color = Color.white;
        labelTmp.raycastTarget = false;

        return btn;
    }

    /// <summary>
    /// Sinh icon bánh răng (Gear) sắc nét bằng code để gắn lên các nút Cài Đặt mà không bị lỗi ô vuông font chữ.
    /// </summary>
    public static Sprite GetGearIconSprite()
    {
        if (cachedGearSprite != null) return cachedGearSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float center = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - center) / center;
                float dy = (y - center) / center;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx);

                // 8 răng cưa đều quanh vành bánh răng
                float toothWave = Mathf.Cos(angle * 8f);
                float outerRadius = 0.72f + Mathf.Clamp01(toothWave * 2.2f) * 0.20f;
                float innerHole = 0.30f;

                float outerAlpha = Mathf.Clamp01((outerRadius - r) * 18f);
                float innerAlpha = Mathf.Clamp01((r - innerHole) * 18f);
                float alpha = outerAlpha * innerAlpha;

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        cachedGearSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        return cachedGearSprite;
    }

    /// <summary>
    /// Gắn icon bánh răng nhỏ gọn vào bên trái một Button để hiển thị đồng bộ trên mọi màn hình.
    /// </summary>
    public static void AttachGearIconToButton(Button btn, Color iconColor, float iconSize = 18f, float leftOffset = 14f)
    {
        if (btn == null) return;
        Transform existing = btn.transform.Find("GearIcon");
        if (existing != null) return;

        GameObject iconGo = new GameObject("GearIcon", typeof(RectTransform), typeof(Image));
        iconGo.transform.SetParent(btn.transform, false);
        RectTransform rt = iconGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(leftOffset, 0f);
        rt.sizeDelta = new Vector2(iconSize, iconSize);

        Image img = iconGo.GetComponent<Image>();
        img.sprite = GetGearIconSprite();
        img.color = iconColor;
        img.raycastTarget = false;
    }
}
