using System; // Thư viện lõi .NET (Action, StringComparison)
using UnityEngine; // Thư viện lõi của Unity (MonoBehaviour, GameObject, Transform, RectTransform, Color, Vector2, Input, KeyCode, Time, Sprite)
using UnityEngine.UI; // Thư viện UI của Unity (Slider, Button, Image, Selectable)
using UnityEngine.SceneManagement; // Thư viện quản lý Scene của Unity (SceneManager)
using TMPro; // Thư viện TextMeshPro cho văn bản UI (TextMeshProUGUI)

/// <summary>
/// SettingsModalUI — Menu Cài Đặt Hệ Thống (Âm Thanh, Hiển Thị, Gameplay &amp; Điều Hướng Nhanh)
/// dùng chung đồng bộ cho Màn Hình Chính (MainMenu), Trong Trận (CombatScene), Bản Đồ Ải (StageMap) và Lò Rèn (TheForge).
/// Đây là phần logic điều khiển của partial class (phần dựng giao diện nằm ở SettingsModalUI.Layout.cs).
/// </summary>
public partial class SettingsModalUI : MonoBehaviour
{
    /// <summary>
    /// Ngữ cảnh màn hình nơi cửa sổ Cài Đặt được mở, dùng để quyết định tiêu đề phụ và cụm nút điều hướng phía dưới.
    /// </summary>
    public enum SettingsContext
    {
        /// <summary>Tự động suy luận ngữ cảnh dựa trên tên Scene đang hoạt động.</summary>
        Auto,
        /// <summary>Mở từ Màn Hình Chính (MainMenu).</summary>
        MainMenu,
        /// <summary>Mở trong Trận Đấu (CombatScene).</summary>
        Combat,
        /// <summary>Mở từ Bản Đồ Ải (StageMap).</summary>
        StageMap,
        /// <summary>Mở từ Lò Rèn (TheForge).</summary>
        Forge
    }

    /// <summary>Chỉ số frame gần nhất đã gọi ToggleOrCreate, dùng chống kích hoạt trùng trong cùng 1 frame, kiểu int.</summary>
    private static int lastToggleFrame = -1;

    /// <summary>Chỉ số frame gần nhất mà phím Escape đã được tiêu thụ để đóng modal, tránh mở lại Pause/Settings cùng frame, kiểu int.</summary>
    private static int lastEscapeConsumedFrame = -1;

    /// <summary>
    /// Đặt lại các biến tĩnh theo dõi frame khi Unity khởi tạo lại subsystem (hỗ trợ tắt Domain Reload trong Editor).
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        lastToggleFrame = -1;
        lastEscapeConsumedFrame = -1;
    }

    /// <summary>Cho biết phím Escape đã được một cửa sổ modal tiêu thụ trong frame hiện tại hay chưa, kiểu bool.</summary>
    public static bool WasEscapeConsumedThisFrame => lastEscapeConsumedFrame == Time.frameCount;

    /// <summary>
    /// Đánh dấu phím Escape đã được xử lý trong frame hiện tại để các controller khác bỏ qua phím này.
    /// </summary>
    public static void MarkEscapeConsumed()
    {
        lastEscapeConsumedFrame = Time.frameCount;
    }

    /// <summary>
    /// Kiểm tra xem có bất kỳ cửa sổ hệ thống nào (Settings, Pause, Codex) đang mở hay không
    /// để chặn phím tắt gameplay bên dưới, kiểu bool.
    /// </summary>
    public static bool IsAnyModalOpen
    {
        get
        {
            // Kiểm tra cửa sổ Cài đặt
            SettingsModalUI settings = FindAnyObjectByType<SettingsModalUI>();
            if (settings != null && settings.gameObject.activeInHierarchy) return true;

            // Kiểm tra cửa sổ Bách Khoa Xúc Xắc
            DiceCodexModalUI codex = FindAnyObjectByType<DiceCodexModalUI>();
            if (codex != null && codex.gameObject.activeInHierarchy) return true;

            // Kiểm tra cửa sổ Tạm Dừng (Pause)
            PauseMenuUI pause = FindAnyObjectByType<PauseMenuUI>();
            if (pause != null && pause.IsPauseModalOpen) return true;

            return false;
        }
    }

    /// <summary>Thanh trượt điều chỉnh âm lượng tổng (Master), kiểu Slider.</summary>
    private Slider masterSlider;

    /// <summary>Thanh trượt điều chỉnh âm lượng nhạc nền (BGM), kiểu Slider.</summary>
    private Slider bgmSlider;

    /// <summary>Thanh trượt điều chỉnh âm lượng hiệu ứng (SFX), kiểu Slider.</summary>
    private Slider sfxSlider;

    /// <summary>Nhãn hiển thị phần trăm âm lượng tổng, kiểu TextMeshProUGUI.</summary>
    private TextMeshProUGUI masterValText;

    /// <summary>Nhãn hiển thị phần trăm âm lượng nhạc nền, kiểu TextMeshProUGUI.</summary>
    private TextMeshProUGUI bgmValText;

    /// <summary>Nhãn hiển thị phần trăm âm lượng hiệu ứng, kiểu TextMeshProUGUI.</summary>
    private TextMeshProUGUI sfxValText;

    /// <summary>Nút bật/tắt chế độ im lặng (Mute), kiểu Button.</summary>
    private Button muteBtn;

    /// <summary>Nhãn chữ trên nút Mute, kiểu TextMeshProUGUI.</summary>
    private TextMeshProUGUI muteBtnText;

    /// <summary>Ảnh nền nút Mute (đổi màu theo trạng thái bật/tắt), kiểu Image.</summary>
    private Image muteBtnImg;

    /// <summary>Nút bật/tắt hiệu ứng rung màn hình (Screen Shake), kiểu Button.</summary>
    private Button shakeBtn;

    /// <summary>Nhãn chữ trên nút Rung Màn Hình, kiểu TextMeshProUGUI.</summary>
    private TextMeshProUGUI shakeBtnText;

    /// <summary>Ảnh nền nút Rung Màn Hình (đổi màu theo trạng thái bật/tắt), kiểu Image.</summary>
    private Image shakeBtnImg;

    /// <summary>Nút chuyển đổi chế độ toàn màn hình / cửa sổ, kiểu Button.</summary>
    private Button fullscreenBtn;

    /// <summary>Nhãn chữ trên nút Toàn Màn Hình, kiểu TextMeshProUGUI.</summary>
    private TextMeshProUGUI fullscreenBtnText;

    /// <summary>Ảnh nền nút Toàn Màn Hình (đổi màu theo trạng thái), kiểu Image.</summary>
    private Image fullscreenBtnImg;

    /// <summary>Ngữ cảnh màn hình hiện tại mà hộp thoại Settings đang hiển thị, kiểu SettingsContext.</summary>
    private SettingsContext activeContext = SettingsContext.MainMenu;

    /// <summary>Hàm callback tùy chọn sẽ được gọi khi người chơi đóng cửa sổ Settings, kiểu Action.</summary>
    private Action onClosedCallback;

    /// <summary>
    /// Bật/tắt hoặc tạo mới cửa sổ Cài Đặt bằng cách tự động suy luận ngữ cảnh từ Scene hiện tại.
    /// </summary>
    /// <param name="parentCanvas">Transform của Canvas cha (có thể null để tự tìm Root Canvas).</param>
    /// <param name="showCodexButton">Cờ dự phòng dùng để chọn ngữ cảnh MainMenu hay Combat nếu không nhận diện được tên Scene.</param>
    /// <returns>Thể hiện SettingsModalUI hiện tại, hoặc null nếu không tìm thấy Canvas.</returns>
    public static SettingsModalUI ToggleOrCreate(Transform parentCanvas, bool showCodexButton = false)
    {
        SettingsContext inferred = ResolveContextFromScene(showCodexButton);
        return ToggleOrCreate(parentCanvas, inferred, null);
    }

    /// <summary>
    /// Bật/tắt cửa sổ Cài Đặt sẵn có trên Canvas cha, hoặc tạo mới nếu chưa tồn tại (hoặc khi ngữ cảnh thay đổi).
    /// </summary>
    /// <param name="parentCanvas">Transform của Canvas cha chứa modal (tự tìm Root Canvas nếu null).</param>
    /// <param name="context">Ngữ cảnh màn hình mong muốn (truyền Auto để tự nhận diện theo Scene).</param>
    /// <param name="onClosed">Callback tùy chọn chạy khi cửa sổ đóng lại.</param>
    /// <returns>Thể hiện SettingsModalUI vừa bật/tắt hoặc tạo mới, hoặc null nếu không có Canvas.</returns>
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

        // Tự động tìm Root Canvas nếu người gọi chưa truyền vào
        if (parentCanvas == null)
        {
            Canvas c = UIBuilder.FindRootCanvas();
            if (c != null) parentCanvas = c.transform;
        }
        if (parentCanvas == null) return null;

        // Xác định ngữ cảnh thực tế từ tham số hoặc tên Scene
        SettingsContext resolvedContext = context == SettingsContext.Auto
            ? ResolveContextFromScene(false)
            : context;

        // Kiểm tra xem trên Canvas đã có SettingsModalUI nào tồn tại chưa
        SettingsModalUI existing = parentCanvas.GetComponentInChildren<SettingsModalUI>(true);
        if (existing != null)
        {
            if (existing.activeContext != resolvedContext)
            {
                // Nếu khác ngữ cảnh (ví dụ chuyển từ Combat sang Forge) thì hủy modal cũ để dựng lại đúng nút footer
                existing.gameObject.SetActive(false);
                existing.transform.SetParent(null, false);
                Destroy(existing.gameObject);
            }
            else
            {
                // Đảo trạng thái ẩn/hiện của modal hiện có và đồng bộ dữ liệu âm thanh hoặc lưu đĩa
                bool next = !existing.gameObject.activeSelf;
                existing.onClosedCallback = onClosed;
                existing.gameObject.SetActive(next);
                if (next)
                {
                    existing.transform.SetAsLastSibling();
                    existing.SyncFromAudioManager();
                }
                else
                {
                    PlayerSettings.FlushToDisk();
                }
                return existing;
            }
        }

        // Khởi tạo GameObject modal mới phủ toàn màn hình làm lớp nền tối (backdrop)
        GameObject modalObj = new GameObject("SettingsModal", typeof(RectTransform), typeof(Image), typeof(Button));
        modalObj.transform.SetParent(parentCanvas, false);
        modalObj.transform.SetAsLastSibling();

        UIBuilder.FullFill(modalObj.GetComponent<RectTransform>());

        Image backdropImg = modalObj.GetComponent<Image>();
        backdropImg.color = new Color(0.02f, 0.01f, 0.04f, 0.85f);

        // Gắn component SettingsModalUI và lưu ngữ cảnh cùng callback
        SettingsModalUI ui = modalObj.AddComponent<SettingsModalUI>();
        ui.activeContext = resolvedContext;
        ui.onClosedCallback = onClosed;

        // Nhấp ra vùng nền tối bên ngoài hộp thoại sẽ đóng Settings
        Button backdropBtn = modalObj.GetComponent<Button>();
        backdropBtn.transition = Selectable.Transition.None;
        backdropBtn.onClick.AddListener(ui.CloseModal);

        // Dựng toàn bộ bố cục UI bên trong và đồng bộ giá trị hiển thị từ AudioManager
        ui.BuildUI();
        ui.SyncFromAudioManager();
        return ui;
    }

    /// <summary>
    /// Suy luận ngữ cảnh SettingsContext tương ứng dựa trên tên Scene đang hoạt động.
    /// </summary>
    /// <param name="fallbackShowCodex">Giá trị dự phòng khi tên Scene không khớp các Scene chuẩn (true -> MainMenu, false -> Combat).</param>
    /// <returns>Giá trị SettingsContext phù hợp với Scene hiện tại.</returns>
    public static SettingsContext ResolveContextFromScene(bool fallbackShowCodex = false)
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (!string.IsNullOrEmpty(sceneName))
        {
            if (sceneName.StartsWith(SceneNames.CombatScene, StringComparison.OrdinalIgnoreCase))
                return SettingsContext.Combat;
            if (sceneName.Equals(SceneNames.StageMap, StringComparison.OrdinalIgnoreCase))
                return SettingsContext.StageMap;
            if (sceneName.Equals(SceneNames.TheForge, StringComparison.OrdinalIgnoreCase))
                return SettingsContext.Forge;
            if (sceneName.Equals(SceneNames.MainMenu, StringComparison.OrdinalIgnoreCase))
                return SettingsContext.MainMenu;
        }
        return fallbackShowCodex ? SettingsContext.MainMenu : SettingsContext.Combat;
    }

    /// <summary>
    /// Đăng ký lắng nghe sự kiện thay đổi cài đặt từ AudioManager khi cửa sổ được bật.
    /// </summary>
    private void OnEnable()
    {
        AudioManager.OnSettingsChanged += SyncFromAudioManager;
    }

    /// <summary>
    /// Hủy đăng ký sự kiện thay đổi cài đặt khi cửa sổ bị tắt để tránh rò rỉ tham chiếu.
    /// </summary>
    private void OnDisable()
    {
        AudioManager.OnSettingsChanged -= SyncFromAudioManager;
    }

    /// <summary>
    /// Kiểm tra phím Escape mỗi frame khi cửa sổ đang mở để đóng Settings và đánh dấu đã tiêu thụ phím Escape.
    /// </summary>
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            lastEscapeConsumedFrame = Time.frameCount;
            AudioManager.ResolveInstance().PlayButtonClick();
            CloseModal();
        }
    }

    /// <summary>
    /// Lưu mọi thay đổi cài đặt đang chờ xuống đĩa, ẩn cửa sổ Settings và gọi callback onClosedCallback (nếu có).
    /// </summary>
    public void CloseModal()
    {
        PlayerSettings.FlushToDisk();
        gameObject.SetActive(false);
        // Sao lưu và xóa callback trước khi gọi để tránh lỗi đệ quy nếu callback lại thao tác trên modal
        Action cb = onClosedCallback;
        onClosedCallback = null;
        cb?.Invoke();
    }

    /// <summary>
    /// Lấy chuỗi tiêu đề phụ mô tả ngữ cảnh hoạt động hiện tại hiển thị ngay dưới tiêu đề chính.
    /// </summary>
    /// <returns>Chuỗi mô tả ngữ cảnh bằng tiếng Việt.</returns>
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

    /// <summary>
    /// Đóng cửa sổ Cài Đặt hiện tại và mở ngay cửa sổ Bách Khoa Xúc Xắc (DiceCodexModalUI) trên cùng Canvas cha.
    /// </summary>
    private void OpenCodexFromSettings()
    {
        AudioManager.ResolveInstance().PlayButtonClick();
        PlayerSettings.FlushToDisk();
        Transform parentTr = transform.parent;
        onClosedCallback = null;
        gameObject.SetActive(false);
        DiceCodexModalUI.ToggleOrCreate(parentTr);
    }

    /// <summary>
    /// Đóng cửa sổ Cài Đặt và khởi động lại hành trình mới từ Ải 1 thông qua GameManager (hoặc tải thẳng CombatScene).
    /// </summary>
    private void RestartRunFromSettings()
    {
        AudioManager.ResolveInstance().PlayButtonClick();
        PlayerSettings.FlushToDisk();
        onClosedCallback = null;
        gameObject.SetActive(false);
        GameManager gm = GameManager.ResolveInstance();
        if (gm != null) gm.StartNewRun();
        else SceneManager.LoadScene(SceneNames.CombatScene);
    }

    /// <summary>
    /// Đóng cửa sổ Cài Đặt và quay về Màn Hình Chính (MainMenu) thông qua GameManager (hoặc tải thẳng Scene MainMenu).
    /// </summary>
    private void ReturnToMainMenuFromSettings()
    {
        AudioManager.ResolveInstance().PlayButtonClick();
        PlayerSettings.FlushToDisk();
        onClosedCallback = null;
        gameObject.SetActive(false);
        GameManager gm = GameManager.ResolveInstance();
        if (gm != null) gm.LoadMainMenu();
        else SceneManager.LoadScene(SceneNames.MainMenu);
    }

    /// <summary>
    /// Đồng bộ hóa toàn bộ trạng thái hiển thị của các thanh trượt, nhãn phần trăm và nút bật/tắt
    /// theo giá trị hiện hành trong AudioManager/PlayerSettings.
    /// </summary>
    private void SyncFromAudioManager()
    {
        // Cập nhật giá trị thanh trượt không kích hoạt ngược sự kiện onValueChanged
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(AudioManager.MasterVolume);
        if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(AudioManager.BgmVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(AudioManager.SfxVolume);

        // Cập nhật nhãn phần trăm (0% - 100%)
        if (masterValText != null) masterValText.text = Mathf.RoundToInt(AudioManager.MasterVolume * 100f) + "%";
        if (bgmValText != null) bgmValText.text = Mathf.RoundToInt(AudioManager.BgmVolume * 100f) + "%";
        if (sfxValText != null) sfxValText.text = Mathf.RoundToInt(AudioManager.SfxVolume * 100f) + "%";

        // Cập nhật chữ và màu nền nút Tắt Tiếng (Mute)
        if (muteBtnText != null && muteBtnImg != null)
        {
            muteBtnText.text = AudioManager.IsMuted ? "TẮT TIẾNG: ĐANG BẬT" : "ÂM THANH: ĐANG BẬT";
            muteBtnImg.color = AudioManager.IsMuted
                ? new Color(0.52f, 0.16f, 0.18f, 1f)
                : new Color(0.16f, 0.24f, 0.36f, 1f);
        }

        // Cập nhật chữ và màu nền nút Rung Màn Hình (Screen Shake)
        if (shakeBtnText != null && shakeBtnImg != null)
        {
            shakeBtnText.text = AudioManager.IsScreenShakeEnabled ? "RUNG MÀN HÌNH: BẬT" : "RUNG MÀN HÌNH: TẮT";
            shakeBtnImg.color = AudioManager.IsScreenShakeEnabled
                ? new Color(0.14f, 0.36f, 0.22f, 1f)
                : new Color(0.26f, 0.22f, 0.28f, 1f);
        }

        // Cập nhật chữ và màu nền nút Chế Độ Hiển Thị (Fullscreen / Windowed)
        if (fullscreenBtnText != null && fullscreenBtnImg != null)
        {
            fullscreenBtnText.text = AudioManager.IsFullscreen ? "HIỂN THỊ: TOÀN MÀN HÌNH" : "HIỂN THỊ: CỬA SỔ";
            fullscreenBtnImg.color = AudioManager.IsFullscreen
                ? new Color(0.18f, 0.28f, 0.44f, 1f)
                : new Color(0.24f, 0.22f, 0.30f, 1f);
        }
    }

    /// <summary>
    /// Trả về Sprite biểu tượng bánh răng dùng chung cho nút Cài Đặt.
    /// </summary>
    /// <returns>Sprite bánh răng lấy từ ProceduralUISprites.</returns>
    public static Sprite GetGearIconSprite() => ProceduralUISprites.GetGearSprite();

    /// <summary>
    /// Gắn icon bánh răng nhỏ gọn vào bên trái một Button để hiển thị đồng bộ trên mọi màn hình.
    /// </summary>
    /// <param name="btn">Button đích cần gắn biểu tượng bánh răng.</param>
    /// <param name="iconColor">Màu sắc của biểu tượng bánh răng.</param>
    /// <param name="iconSize">Kích thước cạnh (width = height) của icon tính theo pixel (mặc định 18f).</param>
    /// <param name="leftOffset">Khoảng cách lùi từ mép trái nút vào (mặc định 14f).</param>
    public static void AttachGearIconToButton(Button btn, Color iconColor, float iconSize = 18f, float leftOffset = 14f)
    {
        if (btn == null) return;
        // Tránh gắn trùng lặp nếu nút đã có GearIcon từ trước
        Transform existing = btn.transform.Find("GearIcon");
        if (existing != null) return;

        // Tạo GameObject con neo ở mép trái giữa theo chiều dọc của nút
        GameObject iconGo = new GameObject("GearIcon", typeof(RectTransform), typeof(Image));
        iconGo.transform.SetParent(btn.transform, false);
        RectTransform rt = iconGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(leftOffset, 0f);
        rt.sizeDelta = new Vector2(iconSize, iconSize);

        // Gắn sprite bánh răng, tô màu và tắt raycastTarget để không cản thao tác click nút
        Image img = iconGo.GetComponent<Image>();
        img.sprite = GetGearIconSprite();
        img.color = iconColor;
        img.raycastTarget = false;
    }
}
