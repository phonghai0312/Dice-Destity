using UnityEngine; // Thư viện lõi của Unity (GameObject, Transform, RectTransform, Vector2, Color)
using UnityEngine.UI; // Thư viện UI của Unity (Image, Button, Outline, Slider, Selectable)
using UnityEngine.SceneManagement; // Thư viện quản lý Scene của Unity (SceneManager)
using TMPro; // Thư viện TextMeshPro cho hiển thị văn bản UI (TextMeshProUGUI, FontStyles, TextAlignmentOptions)

/// <summary>
/// Phần dựng bố cục giao diện (Layout) của partial class SettingsModalUI:
/// khởi tạo toàn bộ hộp thoại Cài Đặt, 3 thanh trượt âm lượng, các nút bật/tắt và cụm nút điều hướng theo ngữ cảnh.
/// </summary>
public partial class SettingsModalUI
{
    /// <summary>
    /// Xây dựng toàn bộ cây UI bên trong cửa sổ Cài Đặt (DialogBox, tiêu đề, nút đóng, thanh trượt âm lượng,
    /// các nút chuyển đổi trạng thái và cụm nút điều hướng dưới cùng).
    /// </summary>
    private void BuildUI()
    {
        // Đảm bảo AudioManager đã được khởi tạo trước khi gán các sự kiện điều chỉnh
        AudioManager.ResolveInstance();

        // Hộp thoại chính (chặn click xuyên qua ra backdrop nhờ component Button không hiệu ứng)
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

        // Icon bánh răng vàng + Tiêu đề chính + Tiêu đề phụ theo ngữ cảnh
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

        // Nút [X] góc phải trên hộp thoại để đóng nhanh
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

        // --- 3 THANH TRƯỢT ÂM LƯỢNG (Master, BGM, SFX) ---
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

    /// <summary>
    /// Xây dựng cụm nút điều hướng phía dưới hộp thoại Cài Đặt tùy biến theo activeContext
    /// (MainMenu, Combat, StageMap hoặc Forge).
    /// </summary>
    /// <param name="boxParent">Transform của DialogBox chứa các nút footer.</param>
    private void BuildContextFooterButtons(Transform boxParent)
    {
        switch (activeContext)
        {
            case SettingsContext.MainMenu:
            {
                // Ngữ cảnh MainMenu: Nút mở Bách Khoa Xúc Xắc + Nút Đóng Cài Đặt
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
                // Ngữ cảnh Combat: dùng bố cục 4 nút trong lượt chơi
                BuildRunContextFooter(boxParent, "Combat", "BÁCH KHOA & TÚI XÚC XẮC", "TIẾP TỤC TRẬN ĐẤU [ESC]");
                break;

            case SettingsContext.StageMap:
                // Ngữ cảnh StageMap: dùng bố cục 4 nút trong lượt chơi
                BuildRunContextFooter(boxParent, "Map", "BÁCH KHOA (13 MẶT)", "TIẾP TỤC HÀNH TRÌNH [ESC]");
                break;

            default: // Forge
            {
                // Ngữ cảnh Lò Rèn: Về Bản Đồ Ải, Bách Khoa, Về Màn Hình Chính và Tiếp Tục Rèn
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
                    PlayerSettings.FlushToDisk();
                    onClosedCallback = null;
                    gameObject.SetActive(false);
                    GameManager gm = GameManager.ResolveInstance();
                    if (gm != null) gm.LoadStageMapScene();
                    else SceneManager.LoadScene(GameScenes.StageMap);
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

    /// <summary>
    /// Xây dựng cụm 4 nút điều hướng chuẩn cho các màn đang trong lượt chơi (Combat &amp; StageMap):
    /// Bách Khoa, Chơi Lại Từ Đầu, Về Màn Hình Chính và Tiếp Tục.
    /// </summary>
    /// <param name="boxParent">Transform của DialogBox cha.</param>
    /// <param name="prefix">Tiền tố đặt tên cho các GameObject nút (ví dụ "Combat", "Map").</param>
    /// <param name="codexLabel">Chuỗi nhãn hiển thị trên nút mở Bách Khoa.</param>
    /// <param name="resumeLabel">Chuỗi nhãn hiển thị trên nút Tiếp Tục.</param>
    private void BuildRunContextFooter(Transform boxParent, string prefix, string codexLabel, string resumeLabel)
    {
        // Nút mở Bách Khoa Xúc Xắc
        Button codexBtn = CreateActionButton(
            boxParent,
            prefix + "CodexButton",
            codexLabel,
            new Vector2(-139f, -176f),
            new Vector2(262f, 44f),
            new Color(0.14f, 0.28f, 0.48f, 1f),
            new Color(0.38f, 0.78f, 1f, 0.9f),
            14f,
            out _,
            out _);
        codexBtn.onClick.AddListener(OpenCodexFromSettings);

        // Nút Chơi Lại Từ Đầu (Ải 1)
        Button restartBtn = CreateActionButton(
            boxParent,
            prefix + "RestartRunButton",
            "CHƠI LẠI TỪ ĐẦU (ẢI 1)",
            new Vector2(139f, -176f),
            new Vector2(262f, 44f),
            new Color(0.46f, 0.25f, 0.08f, 1f),
            new Color(0.98f, 0.76f, 0.26f, 0.9f),
            14f,
            out _,
            out _);
        restartBtn.onClick.AddListener(RestartRunFromSettings);

        // Nút Về Màn Hình Chính
        Button mainMenuBtn = CreateActionButton(
            boxParent,
            prefix + "MainMenuButton",
            "VỀ MÀN HÌNH CHÍNH",
            new Vector2(-139f, -234f),
            new Vector2(262f, 48f),
            new Color(0.50f, 0.14f, 0.16f, 1f),
            new Color(1f, 0.45f, 0.45f, 0.9f),
            14.5f,
            out _,
            out _);
        mainMenuBtn.onClick.AddListener(ReturnToMainMenuFromSettings);

        // Nút Tiếp Tục (đóng modal)
        Button resumeBtn = CreateActionButton(
            boxParent,
            "Resume" + prefix + "Button",
            resumeLabel,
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
    }

    /// <summary>
    /// Tạo một đường kẻ ngang trang trí màu vàng đồng mảnh dùng để phân tách các khu vực trong hộp thoại.
    /// </summary>
    /// <param name="parent">Transform cha chứa đường kẻ.</param>
    /// <param name="name">Tên GameObject của đường kẻ.</param>
    /// <param name="yPos">Tọa độ Y neo theo tâm hộp thoại.</param>
    private void CreateDivider(Transform parent, string name, float yPos)
    {
        UIBuilder.CreatePanel(parent, name, new Color(0.75f, 0.60f, 0.24f, 0.45f), new Vector2(560f, 2f), new Vector2(0f, yPos));
    }

    /// <summary>
    /// Tạo một hàng thanh trượt điều chỉnh âm lượng hoàn chỉnh gồm nhãn tên bên trái, nhãn phần trăm bên phải
    /// và thanh Unity UI Slider (Background, Fill Area, Handle Slide Area) ở phía dưới.
    /// </summary>
    /// <param name="parent">Transform cha chứa hàng thanh trượt.</param>
    /// <param name="label">Tiêu đề mô tả của thanh trượt.</param>
    /// <param name="yPos">Tọa độ Y trung tâm của hàng.</param>
    /// <param name="slider">Tham số đầu ra trả về component Slider vừa tạo.</param>
    /// <param name="valueTmp">Tham số đầu ra trả về nhãn phần trăm TextMeshProUGUI.</param>
    /// <param name="onChanged">Callback thực thi mỗi khi giá trị thanh trượt thay đổi.</param>
    private void CreateSliderRow(Transform parent, string label, float yPos, out Slider slider, out TextMeshProUGUI valueTmp, UnityEngine.Events.UnityAction<float> onChanged)
    {
        // Tạo tiêu đề bên trái và nhãn phần trăm bên phải
        CreateLabel(parent, label + "_Label", label, new Vector2(-110f, yPos + 15f), new Vector2(320f, 24f), 15.5f, FontStyles.Bold, new Color(0.92f, 0.90f, 0.86f, 1f), TextAlignmentOptions.Left);
        valueTmp = CreateLabel(parent, label + "_Value", "100%", new Vector2(225f, yPos + 15f), new Vector2(90f, 24f), 15.5f, FontStyles.Bold, new Color(0.96f, 0.80f, 0.34f, 1f), TextAlignmentOptions.Right);

        // Khởi tạo đối tượng gốc Slider
        GameObject sliderGo = new GameObject(label + "_Slider", typeof(RectTransform), typeof(Slider));
        sliderGo.transform.SetParent(parent, false);
        RectTransform sRt = sliderGo.GetComponent<RectTransform>();
        sRt.anchoredPosition = new Vector2(0f, yPos - 10f);
        sRt.sizeDelta = new Vector2(540f, 22f);

        // Thanh nền tối (Background)
        GameObject bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgGo.transform.SetParent(sliderGo.transform, false);
        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.25f);
        bgRt.anchorMax = new Vector2(1f, 0.75f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        bgGo.GetComponent<Image>().color = new Color(0.18f, 0.16f, 0.25f, 1f);

        // Vùng tô màu tiến trình (Fill Area + Fill)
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

        // Vùng trượt và tay nắm kéo (Handle Slide Area + Handle)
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

        // Liên kết các thành phần vào Slider và đăng ký sự kiện thay đổi giá trị
        slider = sliderGo.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.fillRect = fillRt;
        slider.handleRect = hRt;
        slider.targetGraphic = handleGo.GetComponent<Image>();
        slider.onValueChanged.AddListener(onChanged);
    }

    /// <summary>
    /// Hàm trợ giúp tạo nhãn văn bản TextMeshProUGUI tại vị trí và kích thước cụ thể.
    /// </summary>
    /// <param name="parent">Transform cha chứa nhãn.</param>
    /// <param name="name">Tên GameObject của nhãn.</param>
    /// <param name="text">Nội dung văn bản hiển thị.</param>
    /// <param name="pos">Vị trí neo (anchoredPosition).</param>
    /// <param name="size">Kích thước khung chữ (width, height).</param>
    /// <param name="fontSize">Cỡ chữ.</param>
    /// <param name="style">Kiểu chữ (Bold, Normal...).</param>
    /// <param name="color">Màu chữ.</param>
    /// <param name="align">Cách căn lề văn bản.</param>
    /// <returns>Component TextMeshProUGUI vừa tạo.</returns>
    private TextMeshProUGUI CreateLabel(Transform parent, string name, string text, Vector2 pos, Vector2 size, float fontSize, FontStyles style, Color color, TextAlignmentOptions align)
    {
        TextMeshProUGUI tmp = UIBuilder.CreateTMP(parent, name, text, fontSize, color, align, style);
        RectTransform rt = tmp.rectTransform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return tmp;
    }

    /// <summary>
    /// Hàm trợ giúp tạo nút bấm có viền và trả về thêm Image nền cùng nhãn chữ để cập nhật trạng thái động.
    /// </summary>
    /// <param name="parent">Transform cha chứa nút.</param>
    /// <param name="name">Tên GameObject của nút.</param>
    /// <param name="label">Nội dung chữ trên nút.</param>
    /// <param name="pos">Vị trí neo (anchoredPosition).</param>
    /// <param name="size">Kích thước nút (width, height).</param>
    /// <param name="bgColor">Màu nền nút.</param>
    /// <param name="borderColor">Màu viền Outline của nút.</param>
    /// <param name="fontSize">Cỡ chữ nhãn nút.</param>
    /// <param name="bgImg">Tham số đầu ra trả về Image nền của nút.</param>
    /// <param name="labelTmp">Tham số đầu ra trả về TextMeshProUGUI nhãn nút.</param>
    /// <returns>Component Button vừa tạo.</returns>
    private Button CreateActionButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, Color borderColor, float fontSize, out Image bgImg, out TextMeshProUGUI labelTmp)
    {
        Button btn = UIBuilder.CreateButton(parent, name, label, pos, size, bgColor, borderColor, Color.white, fontSize, null, out labelTmp);
        bgImg = btn.GetComponent<Image>();
        return btn;
    }
}
