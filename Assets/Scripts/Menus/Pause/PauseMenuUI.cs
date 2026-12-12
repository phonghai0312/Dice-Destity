using UnityEngine; // Thư viện lõi của Unity (MonoBehaviour, GameObject, Transform, RectTransform, Color, Vector2, Input, KeyCode, Time)
using UnityEngine.UI; // Thư viện UI của Unity (Button, Image, Outline, Selectable)
using UnityEngine.SceneManagement; // Thư viện quản lý Scene của Unity (SceneManager)
using TMPro; // Thư viện TextMeshPro hiển thị văn bản UI (TextMeshProUGUI, FontStyles, TextAlignmentOptions)

/// <summary>
/// PauseMenuUI — Menu Tạm Dừng (Pause Modal) &amp; Thanh Nút Truy Cập Nhanh (Bách Khoa / Cài Đặt / Menu [ESC])
/// ở góc phải trên màn hình cho CombatScene. Hỗ trợ phím tắt [ESC] đồng bộ với SettingsModalUI và DiceCodexModalUI.
/// </summary>
public class PauseMenuUI : MonoBehaviour
{
    /// <summary>GameObject chứa lớp phủ nền mờ và hộp thoại Tạm Dừng, kiểu GameObject.</summary>
    private GameObject pauseModalObject;

    /// <summary>Transform của Canvas gốc chứa PauseMenuUI để mở các modal đồng cấp (Settings, Codex), kiểu Transform.</summary>
    private Transform canvasTransform;

    /// <summary>Cho biết hộp thoại Tạm Dừng hiện có đang hiển thị trên màn hình hay không, kiểu bool.</summary>
    public bool IsPauseModalOpen => pauseModalObject != null && pauseModalObject.activeInHierarchy;

    /// <summary>
    /// Gắn PauseMenuUI (gồm thanh nút nhanh góc trên-phải và hộp thoại Tạm Dừng) vào Canvas cha,
    /// hoặc trả về thể hiện đã tồn tại nếu trước đó đã được gắn.
    /// </summary>
    /// <param name="parentCanvas">Transform của Canvas cha (nếu null sẽ tự động tìm Root Canvas).</param>
    /// <returns>Component PauseMenuUI đã gắn trên Canvas, hoặc null nếu không tìm thấy Canvas.</returns>
    public static PauseMenuUI AttachToCanvas(Transform parentCanvas)
    {
        // Tự động tìm Root Canvas nếu chưa truyền vào
        if (parentCanvas == null)
        {
            Canvas c = UIBuilder.FindRootCanvas();
            if (c != null) parentCanvas = c.transform;
        }
        if (parentCanvas == null) return null;

        // Trả về ngay nếu trên Canvas đã có PauseMenuUI
        PauseMenuUI existing = parentCanvas.GetComponentInChildren<PauseMenuUI>(true);
        if (existing != null) return existing;

        // Tạo GameObject host phủ toàn màn hình và dựng 2 phần: nút nhanh & hộp thoại Pause
        GameObject hostGo = new GameObject("PauseAndQuickBarUI", typeof(RectTransform));
        hostGo.transform.SetParent(parentCanvas, false);
        UIBuilder.FullFill(hostGo.GetComponent<RectTransform>());

        PauseMenuUI ui = hostGo.AddComponent<PauseMenuUI>();
        ui.canvasTransform = parentCanvas;
        ui.BuildTopRightQuickButtons();
        ui.BuildPauseModal();
        return ui;
    }

    /// <summary>
    /// Theo dõi phím Escape mỗi frame để bật/tắt menu Tạm Dừng, nhưng nhường quyền ưu tiên đóng
    /// nếu cửa sổ Settings hoặc Bách Khoa đang mở hoặc phím Escape đã được tiêu thụ trong cùng frame.
    /// </summary>
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (SettingsModalUI.WasEscapeConsumedThisFrame) return;

            // Nếu cửa sổ Settings hoặc Codex đang mở thì nhường quyền đóng cho các cửa sổ đó trước
            if (canvasTransform != null)
            {
                SettingsModalUI openSettings = canvasTransform.GetComponentInChildren<SettingsModalUI>(false);
                if (openSettings != null && openSettings.gameObject.activeInHierarchy) return;

                DiceCodexModalUI openCodex = canvasTransform.GetComponentInChildren<DiceCodexModalUI>(false);
                if (openCodex != null && openCodex.gameObject.activeInHierarchy) return;
            }

            AudioManager.ResolveInstance().PlayButtonClick();
            TogglePauseModal();
        }
    }

    /// <summary>
    /// Đảm bảo khôi phục Time.timeScale về 1f khi PauseMenuUI bị hủy (phòng trường hợp thời gian game đang bị dừng).
    /// </summary>
    private void OnDestroy()
    {
        if (Time.timeScale == 0f)
        {
            Time.timeScale = 1f;
        }
    }

    /// <summary>
    /// Đảo trạng thái ẩn/hiện của hộp thoại Tạm Dừng và đưa lên lớp hiển thị trên cùng khi mở.
    /// </summary>
    public void TogglePauseModal()
    {
        if (pauseModalObject == null) return;
        bool nextState = !pauseModalObject.activeSelf;
        pauseModalObject.SetActive(nextState);
        if (nextState)
        {
            // Đưa host và modal lên cuối danh sách con để vẽ đè lên toàn bộ UI trận đấu
            transform.SetAsLastSibling();
            pauseModalObject.transform.SetAsLastSibling();
        }
    }

    /// <summary>
    /// Ẩn hộp thoại Tạm Dừng (nếu đang mở) và mở trực tiếp cửa sổ Cài Đặt theo ngữ cảnh Combat.
    /// </summary>
    public void OpenSettingsDirect()
    {
        AudioManager.ResolveInstance().PlayButtonClick();
        if (pauseModalObject != null) pauseModalObject.SetActive(false);
        SettingsModalUI.ToggleOrCreate(canvasTransform, SettingsModalUI.SettingsContext.Combat);
    }

    /// <summary>
    /// Ẩn hộp thoại Tạm Dừng (nếu đang mở) và mở cửa sổ Bách Khoa Xúc Xắc (DiceCodexModalUI).
    /// </summary>
    public void OpenCodex()
    {
        AudioManager.ResolveInstance().PlayButtonClick();
        if (pauseModalObject != null) pauseModalObject.SetActive(false);
        DiceCodexModalUI.ToggleOrCreate(canvasTransform);
    }

    /// <summary>
    /// Xây dựng cụm 3 nút truy cập nhanh ở góc phải trên màn hình chiến đấu:
    /// Bách Khoa, Cài Đặt (kèm icon bánh răng) và Menu Tạm Dừng [ESC].
    /// </summary>
    private void BuildTopRightQuickButtons()
    {
        // 1. Nút mở Bách Khoa Xúc Xắc (Codex)
        Button codexBtn = CreateButton(
            transform,
            "QuickCodexButton",
            "BÁCH KHOA",
            new Vector2(510f, 498f),
            new Vector2(156f, 38f),
            new Color(0.12f, 0.22f, 0.38f, 0.94f),
            new Color(0.38f, 0.78f, 1f, 0.85f),
            13.5f);
        codexBtn.onClick.AddListener(OpenCodex);

        // 2. Nút mở trực tiếp Cài Đặt (Settings) ngay trong trận
        Button settingsBtn = CreateButton(
            transform,
            "QuickSettingsButton",
            "CÀI ĐẶT",
            new Vector2(676f, 498f),
            new Vector2(152f, 38f),
            new Color(0.20f, 0.15f, 0.32f, 0.95f),
            new Color(0.92f, 0.74f, 0.28f, 0.90f),
            13.5f,
            leftTextPadding: 18f);
        SettingsModalUI.AttachGearIconToButton(settingsBtn, new Color(0.98f, 0.82f, 0.34f, 1f), 17f, 14f);
        settingsBtn.onClick.AddListener(OpenSettingsDirect);

        // 3. Nút Menu Tạm Dừng [ESC]
        Button pauseBtn = CreateButton(
            transform,
            "QuickPauseButton",
            "MENU [ESC]",
            new Vector2(842f, 498f),
            new Vector2(156f, 38f),
            new Color(0.16f, 0.14f, 0.24f, 0.94f),
            new Color(0.85f, 0.68f, 0.25f, 0.85f),
            13.5f);
        pauseBtn.onClick.AddListener(() =>
        {
            AudioManager.ResolveInstance().PlayButtonClick();
            TogglePauseModal();
        });
    }

    /// <summary>
    /// Xây dựng lớp phủ tối toàn màn hình và hộp thoại Tạm Dừng gồm 5 nút chức năng:
    /// Tiếp tục chiến đấu, Cài đặt, Bách khoa, Chơi lại từ đầu và Về Màn Hình Chính.
    /// </summary>
    private void BuildPauseModal()
    {
        // Lớp phủ nền tối (nhấp ra ngoài hộp thoại sẽ tự đóng)
        pauseModalObject = new GameObject("PauseModalOverlay", typeof(RectTransform), typeof(Image), typeof(Button));
        pauseModalObject.transform.SetParent(transform, false);
        UIBuilder.FullFill(pauseModalObject.GetComponent<RectTransform>());

        pauseModalObject.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.05f, 0.82f);

        Button overlayCloseBtn = pauseModalObject.GetComponent<Button>();
        overlayCloseBtn.transition = Selectable.Transition.None;
        overlayCloseBtn.onClick.AddListener(() =>
        {
            AudioManager.ResolveInstance().PlayButtonClick();
            pauseModalObject.SetActive(false);
        });

        // Hộp thoại chính ở giữa màn hình (Button không chuyển màu dùng để chặn click xuyên ra nền)
        GameObject box = new GameObject("PauseDialog", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
        box.transform.SetParent(pauseModalObject.transform, false);
        RectTransform boxRt = box.GetComponent<RectTransform>();
        boxRt.anchorMin = new Vector2(0.5f, 0.5f);
        boxRt.anchorMax = new Vector2(0.5f, 0.5f);
        boxRt.sizeDelta = new Vector2(500f, 500f);
        boxRt.anchoredPosition = Vector2.zero;

        box.GetComponent<Image>().color = new Color(0.08f, 0.07f, 0.13f, 0.98f);
        Button boxBlockBtn = box.GetComponent<Button>();
        boxBlockBtn.transition = Selectable.Transition.None;

        Outline ol = box.GetComponent<Outline>();
        ol.effectColor = new Color(0.92f, 0.75f, 0.25f, 0.95f);
        ol.effectDistance = new Vector2(2f, -2f);

        // Tiêu đề hộp thoại Tạm Dừng
        GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGo.transform.SetParent(box.transform, false);
        RectTransform tRt = titleGo.GetComponent<RectTransform>();
        tRt.anchoredPosition = new Vector2(0f, 195f);
        tRt.sizeDelta = new Vector2(440f, 44f);
        TextMeshProUGUI tTmp = titleGo.GetComponent<TextMeshProUGUI>();
        tTmp.text = "TẠM DỪNG TRÒ CHƠI";
        tTmp.fontSize = 26f;
        tTmp.fontStyle = FontStyles.Bold;
        tTmp.alignment = TextAlignmentOptions.Center;
        tTmp.color = new Color(1f, 0.86f, 0.32f, 1f);
        tTmp.raycastTarget = false;

        // 1. Nút Tiếp tục chiến đấu
        Button resumeBtn = CreateButton(
            box.transform,
            "ResumeButton",
            "TIẾP TỤC CHIẾN ĐẤU [ESC]",
            new Vector2(0f, 120f),
            new Vector2(380f, 48f),
            new Color(0.14f, 0.38f, 0.24f, 0.98f),
            new Color(0.35f, 0.92f, 0.58f, 0.9f),
            15.5f);
        resumeBtn.onClick.AddListener(() =>
        {
            AudioManager.ResolveInstance().PlayButtonClick();
            TogglePauseModal();
        });

        // 2. Nút mở Cài đặt Âm thanh & Hiển thị
        Button settingsBtn = CreateButton(
            box.transform,
            "SettingsInPauseButton",
            "CÀI ĐẶT ÂM THANH & HIỂN THỊ",
            new Vector2(0f, 56f),
            new Vector2(380f, 48f),
            new Color(0.24f, 0.18f, 0.38f, 0.98f),
            new Color(0.88f, 0.72f, 0.30f, 0.92f),
            15f,
            leftTextPadding: 18f);
        SettingsModalUI.AttachGearIconToButton(settingsBtn, new Color(0.98f, 0.82f, 0.34f, 1f), 19f, 18f);
        settingsBtn.onClick.AddListener(OpenSettingsDirect);

        // 3. Nút xem Bách Khoa Xúc Xắc & Túi Đồ
        Button codexBtn = CreateButton(
            box.transform,
            "CodexInPauseButton",
            "BÁCH KHOA 13 MẶT & TÚI XÚC XẮC",
            new Vector2(0f, -8f),
            new Vector2(380f, 48f),
            new Color(0.14f, 0.26f, 0.46f, 0.98f),
            new Color(0.38f, 0.78f, 1f, 0.9f),
            15f);
        codexBtn.onClick.AddListener(OpenCodex);

        // 4. Nút Chơi lại từ đầu (Restart Run)
        Button restartBtn = CreateButton(
            box.transform,
            "RestartRunButton",
            "CHƠI LẠI HÀNH TRÌNH MỚI (ẢI 1)",
            new Vector2(0f, -72f),
            new Vector2(380f, 48f),
            new Color(0.48f, 0.26f, 0.08f, 0.98f),
            new Color(1f, 0.78f, 0.25f, 0.9f),
            15f);
        restartBtn.onClick.AddListener(() =>
        {
            AudioManager.ResolveInstance().PlayButtonClick();
            pauseModalObject.SetActive(false);
            GameManager gm = GameManager.ResolveInstance();
            if (gm != null) gm.StartNewRun();
            else SceneManager.LoadScene(SceneNames.CombatScene);
        });

        // 5. Nút Về Menu Chính
        Button mainMenuBtn = CreateButton(
            box.transform,
            "ReturnMainMenuButton",
            "VỀ MÀN HÌNH CHÍNH (MAIN MENU)",
            new Vector2(0f, -136f),
            new Vector2(380f, 48f),
            new Color(0.52f, 0.14f, 0.16f, 0.98f),
            new Color(1f, 0.45f, 0.45f, 0.9f),
            15f);
        mainMenuBtn.onClick.AddListener(() =>
        {
            AudioManager.ResolveInstance().PlayButtonClick();
            pauseModalObject.SetActive(false);
            GameManager gm = GameManager.ResolveInstance();
            if (gm != null) gm.LoadMainMenu();
            else SceneManager.LoadScene(SceneNames.MainMenu);
        });

        // Mặc định ẩn hộp thoại Pause sau khi khởi tạo xong
        pauseModalObject.SetActive(false);
    }

    /// <summary>
    /// Hàm trợ giúp tạo nút bấm có viền và hỗ trợ đệm lề trái cho chữ (khi nút có gắn icon bên trái).
    /// </summary>
    /// <param name="parent">Transform cha chứa nút.</param>
    /// <param name="name">Tên GameObject của nút.</param>
    /// <param name="label">Nội dung chữ hiển thị trên nút.</param>
    /// <param name="anchoredPos">Vị trí neo (anchoredPosition).</param>
    /// <param name="size">Kích thước nút (width, height).</param>
    /// <param name="bgColor">Màu nền nút.</param>
    /// <param name="borderColor">Màu viền Outline của nút.</param>
    /// <param name="fontSize">Cỡ chữ của nhãn.</param>
    /// <param name="leftTextPadding">Khoảng đệm lề trái cộng thêm cho nhãn chữ (mặc định 0f).</param>
    /// <returns>Component Button vừa tạo.</returns>
    private Button CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 anchoredPos,
        Vector2 size,
        Color bgColor,
        Color borderColor,
        float fontSize,
        float leftTextPadding = 0f)
    {
        Button btn = UIBuilder.CreateButton(parent, name, label, anchoredPos, size, bgColor, borderColor, Color.white, fontSize, null, out TextMeshProUGUI tmp);
        if (leftTextPadding > 0f && tmp != null)
        {
            // Dịch vùng chữ sang phải để chừa chỗ cho biểu tượng bánh răng
            tmp.rectTransform.offsetMin = new Vector2(6f + leftTextPadding, 3f);
        }
        return btn;
    }
}
