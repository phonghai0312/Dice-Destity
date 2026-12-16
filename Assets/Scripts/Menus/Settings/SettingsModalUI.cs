using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// SettingsModalUI — Menu Cài Đặt Hệ Thống (Âm Thanh, Hiển Thị, Gameplay & Điều Hướng Nhanh)
/// dùng chung đồng bộ cho Màn Hình Chính (MainMenu), Trong Trận (CombatScene), Bản Đồ Ải (StageMap) và Lò Rèn (TheForge).
/// </summary>
public partial class SettingsModalUI : MonoBehaviour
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
            if (sceneName.StartsWith(GameScenes.Combat, StringComparison.OrdinalIgnoreCase))
                return SettingsContext.Combat;
            if (sceneName.Equals(GameScenes.StageMap, StringComparison.OrdinalIgnoreCase))
                return SettingsContext.StageMap;
            if (sceneName.Equals(GameScenes.Forge, StringComparison.OrdinalIgnoreCase))
                return SettingsContext.Forge;
            if (sceneName.Equals(GameScenes.MainMenu, StringComparison.OrdinalIgnoreCase))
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
        else SceneManager.LoadScene(GameScenes.Combat);
    }

    private void ReturnToMainMenuFromSettings()
    {
        AudioManager.ResolveInstance().PlayButtonClick();
        gameObject.SetActive(false);
        GameManager gm = GameManager.ResolveInstance();
        if (gm != null) gm.LoadMainMenu();
        else SceneManager.LoadScene(GameScenes.MainMenu);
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
