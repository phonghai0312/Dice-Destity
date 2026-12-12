using UnityEngine; // Thư viện lõi của Unity (MonoBehaviour, AudioSource, AudioClip, GameObject, Canvas, Input, KeyCode, Debug, Application)
using UnityEngine.Events; // Thư viện sự kiện Unity (UnityAction, UnityEventCallState)
using UnityEngine.UI; // Thư viện UI của Unity (Button)

/// <summary>
/// MainMenuController — Điều phối Màn Hình Chính (MainMenu):
/// - Tự tìm và gắn sự kiện duy nhất (chống trùng lặp persistent + runtime listener) cho 4 nút chính
///   (Chơi mới, Tiếp tục, Cài đặt, Thoát game) và xử lý phím tắt Escape.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    /// <summary>Nguồn phát âm thanh cục bộ tùy chọn để phát tiếng click nút trên MainMenu, kiểu AudioSource.</summary>
    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;

    /// <summary>Clip âm thanh nhấn nút cục bộ tùy chọn (nếu không gán sẽ dùng AudioManager), kiểu AudioClip.</summary>
    [SerializeField] private AudioClip buttonClickSound;

    /// <summary>Panel cài đặt tùy chọn gán sẵn trong Inspector (nếu null sẽ mở SettingsModalUI động), kiểu GameObject.</summary>
    [Header("Panels / Modals (Optional)")]
    [SerializeField] private GameObject settingsPanel;

    /// <summary>Tham chiếu tới Canvas gốc của Scene MainMenu để gắn cửa sổ SettingsModalUI, kiểu Canvas.</summary>
    private Canvas rootCanvas;

    /// <summary>
    /// Tìm Root Canvas và tự động dò tìm, gán sự kiện duy nhất cho 4 nút chức năng chính trong Scene.
    /// </summary>
    private void Start()
    {
        rootCanvas = UIBuilder.FindRootCanvas();

        // 1. Tự tìm nút StartRunButton / NewGameButton và gán sự kiện Chơi Mới
        GameObject startGo = FindFirstButtonObject("StartRunButton", "NewGameButton");
        if (startGo != null)
        {
            BindButtonSingleListener(startGo.GetComponent<Button>(), OnNewGameClicked);
        }

        // 2. Tự tìm nút CONTINUE và gán sự kiện Tiếp Tục
        GameObject contGo = FindFirstButtonObject("ContinueButton");
        if (contGo != null)
        {
            BindButtonSingleListener(contGo.GetComponent<Button>(), OnContinueClicked);
        }

        // 3. Tự tìm nút SETTINGS và gán sự kiện mở Cài Đặt
        GameObject settingGo = FindFirstButtonObject("SettingButton", "SettingsButton", "CodexButton");
        if (settingGo != null)
        {
            BindButtonSingleListener(settingGo.GetComponent<Button>(), OnSettingClicked);
        }

        // 4. Tự tìm nút QUIT / EXIT và gán sự kiện Thoát Game
        GameObject exitGo = FindFirstButtonObject("ExitButton", "Exitbutton", "QuitButton");
        if (exitGo != null)
        {
            BindButtonSingleListener(exitGo.GetComponent<Button>(), OnExitClicked);
        }
    }

    /// <summary>
    /// Lắng nghe phím Escape mỗi frame để mở nhanh cửa sổ Cài Đặt nếu chưa có modal nào đang mở.
    /// </summary>
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // Bỏ qua nếu phím Escape vừa được modal khác dùng để tự đóng trong cùng frame
            if (SettingsModalUI.WasEscapeConsumedThisFrame || SettingsModalUI.IsAnyModalOpen)
            {
                return;
            }
            OnSettingClicked();
        }
    }

    /// <summary>
    /// Tắt toàn bộ persistent listeners có sẵn trong Inspector trước khi đăng ký runtime listener
    /// để ngăn lỗi gọi hàm 2 lần trong cùng 1 lần nhấp chuột.
    /// </summary>
    /// <param name="btn">Button cần gán lại sự kiện.</param>
    /// <param name="action">Hàm xử lý sẽ được gắn làm listener duy nhất.</param>
    private static void BindButtonSingleListener(Button btn, UnityAction action)
    {
        if (btn == null || action == null) return;

        // Vô hiệu hóa toàn bộ sự kiện kéo thả sẵn trong Inspector
        int persistentCount = btn.onClick.GetPersistentEventCount();
        for (int i = 0; i < persistentCount; i++)
        {
            btn.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
        }

        // Xóa listener runtime cũ và đăng ký listener duy nhất
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    /// <summary>
    /// Tìm GameObject đầu tiên tồn tại trong Scene khớp với một trong các tên nút ứng viên.
    /// </summary>
    /// <param name="names">Danh sách tên GameObject ưu tiên tìm lần lượt.</param>
    /// <returns>GameObject đầu tiên tìm thấy, hoặc null nếu không khớp tên nào.</returns>
    private static GameObject FindFirstButtonObject(params string[] names)
    {
        for (int i = 0; i < names.Length; i++)
        {
            GameObject found = GameObject.Find(names[i]);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    /// <summary>
    /// Phát âm thanh nhấn nút (ưu tiên audioSource/buttonClickSound gán tay nếu có, ngược lại dùng AudioManager).
    /// </summary>
    private void PlayClickSound()
    {
        if (audioSource != null && buttonClickSound != null)
        {
            if (AudioManager.IsMuted) return;
            // Tính âm lượng thực tế dựa trên MasterVolume và SfxVolume hiện tại
            float vol = Mathf.Clamp01(AudioManager.MasterVolume * AudioManager.SfxVolume);
            if (vol > 0.001f)
                audioSource.PlayOneShot(buttonClickSound, vol);
        }
        else
        {
            AudioManager.ResolveInstance().PlayButtonClick();
        }
    }

    /// <summary>
    /// Xử lý khi nhấn nút Chơi Mới (New Game): khởi tạo một lượt chơi mới hoàn toàn từ Ải 1.
    /// </summary>
    public void OnNewGameClicked()
    {
        PlayClickSound();
        Debug.Log("[MainMenu] Starting New Game / Run...");

        GameManager gameManager = GameManager.ResolveInstance();
        if (gameManager == null)
        {
            Debug.LogError("[MainMenu] No GameManager found in the active scene. Add the configured GameManager from MainMenu.unity.");
            return;
        }

        gameManager.StartNewRun();
    }

    /// <summary>
    /// Hàm tương thích ngược cho các liên kết cũ gọi OnStartRunClicked; chuyển tiếp sang OnNewGameClicked.
    /// </summary>
    public void OnStartRunClicked() => OnNewGameClicked();

    /// <summary>
    /// Xử lý khi nhấn nút Tiếp Tục (Continue): đưa người chơi trở lại Bản Đồ Ải hoặc Trận Đấu đang dang dở;
    /// nếu chưa có lượt chơi hợp lệ sẽ tự động bắt đầu lượt chơi mới.
    /// </summary>
    public void OnContinueClicked()
    {
        PlayClickSound();
        GameManager gameManager = GameManager.ResolveInstance();
        if (gameManager != null && gameManager.playerCurrentHP > 0 && gameManager.currentStageIndex > 0)
        {
            // Nếu đã vượt qua ít nhất 1 ải và chưa thắng trọn hành trình thì vào Bản Đồ Ải để chuẩn bị/rèn
            if (gameManager.lastClearedStageIndex > 0 && !gameManager.isRunVictory)
            {
                Debug.Log($"[MainMenu] Continuing current run at StageMap (Next Stage {gameManager.currentStageIndex}, HP: {gameManager.playerCurrentHP}/{gameManager.playerMaxHP})...");
                gameManager.LoadStageMapScene();
            }
            else
            {
                // Ngược lại vào thẳng Scene chiến đấu tại ải hiện hành
                Debug.Log($"[MainMenu] Continuing current run at Stage {gameManager.currentStageIndex} (HP: {gameManager.playerCurrentHP}/{gameManager.playerMaxHP})...");
                gameManager.LoadCombatScene();
            }
        }
        else if (gameManager != null)
        {
            // Chưa có tiến trình sống sót hợp lệ -> bắt đầu hành trình mới từ Ải 1
            Debug.Log("[MainMenu] Starting / Resuming Run at Stage 1...");
            gameManager.StartNewRun();
        }
    }

    /// <summary>
    /// Xử lý khi nhấn nút Cài Đặt (Settings): bật/tắt settingsPanel tùy chỉnh nếu có,
    /// hoặc mở hộp thoại SettingsModalUI chuẩn theo ngữ cảnh MainMenu.
    /// </summary>
    public void OnSettingClicked()
    {
        PlayClickSound();
        Debug.Log("[MainMenu] Settings button clicked!");
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(!settingsPanel.activeSelf);
            return;
        }

        if (rootCanvas == null) rootCanvas = UIBuilder.FindRootCanvas();
        SettingsModalUI.ToggleOrCreate(
            rootCanvas != null ? rootCanvas.transform : null,
            SettingsModalUI.SettingsContext.MainMenu);
    }

    /// <summary>
    /// Hàm tương thích ngược cho các liên kết cũ gọi OnSettingsClicked; chuyển tiếp sang OnSettingClicked.
    /// </summary>
    public void OnSettingsClicked() => OnSettingClicked();

    /// <summary>
    /// Xử lý khi nhấn nút Thoát Game (Exit): dừng Play Mode nếu đang trong Unity Editor, hoặc thoát ứng dụng ở bản build.
    /// </summary>
    public void OnExitClicked()
    {
        PlayClickSound();
        Debug.Log("[MainMenu] Quit game requested.");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>
    /// Hàm tương thích ngược cho các liên kết cũ gọi OnQuitClicked; chuyển tiếp sang OnExitClicked.
    /// </summary>
    public void OnQuitClicked() => OnExitClicked();
}
