using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public partial class SettingsModalUI
{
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
}
