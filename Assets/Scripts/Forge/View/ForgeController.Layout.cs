using static ForgeCardStyle;
using static ForgeWidgets;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public partial class ForgeController
{
    private void HideLegacyUIElements()
    {
        string[] legacyNames = new string[]
        {
            "RewardsContainer", "CurrentDiceContainer", "CurrentDiceBox",
            "ConfirmButton", "ConfirmHint", "GoldDivider", "RewardLabel",
            "PickLabel", "Rarity_0", "Rarity_1", "Rarity_2", "Desc_0",
            "Desc_1", "Desc_2", "ForgeHeader", "ForgeSub", "CurDiceLabel",
            "DiceCount", "BackToMapButton", "SkillForgeUpgradeBar", "DiceSelectorTabs"
        };

        foreach (string n in legacyNames)
        {
            GameObject obj = GameObject.Find(n);
            if (obj != null)
            {
                obj.SetActive(false);
            }
        }
    }

    private void BuildNewForgeLayout()
    {
        rootCanvas = FindAnyObjectByType<Canvas>();
        if (rootCanvas == null)
        {
            Debug.LogError("[ForgeController] Không tìm thấy Canvas trong Scene TheForge!");
            return;
        }

        Transform existingRoot = rootCanvas.transform.Find("NewForgeRoot");
        if (existingRoot != null)
        {
            Destroy(existingRoot.gameObject);
        }

        forgeRootGo = new GameObject("NewForgeRoot", typeof(RectTransform));
        forgeRootGo.transform.SetParent(rootCanvas.transform, false);
        forgeRootGo.transform.SetAsLastSibling();

        RectTransform rRt = forgeRootGo.GetComponent<RectTransform>();
        rRt.anchorMin = Vector2.zero;
        rRt.anchorMax = Vector2.one;
        rRt.offsetMin = Vector2.zero;
        rRt.offsetMax = Vector2.zero;

        BuildHeader(forgeRootGo.transform);
        BuildLeftPoolPanel(forgeRootGo.transform);
        BuildRightDicePanel(forgeRootGo.transform);
        BuildBottomSkillBar(forgeRootGo.transform);
        BuildConfirmationModal(forgeRootGo.transform);
    }

    // =========================================================================
    // 1. HEADER (Title, Back Button, Toast Status)
    // =========================================================================
    private void BuildHeader(Transform parent)
    {
        // Nút Về Bản Đồ (Góc trên bên trái)
        GameObject backBtnGo = new GameObject("BackButton", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
        backBtnGo.transform.SetParent(parent, false);
        RectTransform bRt = backBtnGo.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0f, 1f);
        bRt.anchorMax = new Vector2(0f, 1f);
        bRt.pivot = new Vector2(0f, 1f);
        bRt.anchoredPosition = new Vector2(35f, -22f);
        bRt.sizeDelta = new Vector2(230f, 46f);

        Image bImg = backBtnGo.GetComponent<Image>();
        bImg.color = new Color(0.14f, 0.12f, 0.22f, 0.98f);
        Outline bOl = backBtnGo.GetComponent<Outline>();
        bOl.effectColor = new Color(0.85f, 0.65f, 0.25f, 0.9f);
        bOl.effectDistance = new Vector2(1.5f, -1.5f);

        Button bBtn = backBtnGo.GetComponent<Button>();
        bBtn.targetGraphic = bImg;
        bBtn.onClick.AddListener(() =>
        {
            GameManager gm = GameManager.ResolveInstance();
            if (gm != null) gm.LoadStageMapScene();
            else SceneManager.LoadScene(GameScenes.StageMap);
        });

        TextMeshProUGUI bLabel = CreateTMP(backBtnGo.transform, "Label", Vector2.zero, new Vector2(210f, 40f), 15f, new Color(1f, 0.88f, 0.45f, 1f));
        bLabel.text = "<- VỀ BẢN ĐỒ ẢI";
        bLabel.fontStyle = FontStyles.Bold;

        // Nút Cài Đặt [ESC] (Góc trên bên phải Lò Rèn)
        GameObject setBtnGo = new GameObject("ForgeSettingsButton", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
        setBtnGo.transform.SetParent(parent, false);
        RectTransform setRt = setBtnGo.GetComponent<RectTransform>();
        setRt.anchorMin = new Vector2(1f, 1f);
        setRt.anchorMax = new Vector2(1f, 1f);
        setRt.pivot = new Vector2(1f, 1f);
        setRt.anchoredPosition = new Vector2(-35f, -22f);
        setRt.sizeDelta = new Vector2(185f, 46f);

        Image setImg = setBtnGo.GetComponent<Image>();
        setImg.color = new Color(0.16f, 0.13f, 0.26f, 0.98f);
        Outline setOl = setBtnGo.GetComponent<Outline>();
        setOl.effectColor = new Color(0.92f, 0.74f, 0.28f, 0.92f);
        setOl.effectDistance = new Vector2(1.5f, -1.5f);

        Button setBtn = setBtnGo.GetComponent<Button>();
        setBtn.targetGraphic = setImg;
        SettingsModalUI.AttachGearIconToButton(setBtn, new Color(0.98f, 0.82f, 0.34f, 1f), 18f, 15f);
        setBtn.onClick.AddListener(() =>
        {
            AudioManager.ResolveInstance().PlayButtonClick();
            SettingsModalUI.ToggleOrCreate(
                rootCanvas != null ? rootCanvas.transform : null,
                SettingsModalUI.SettingsContext.Forge);
        });

        TextMeshProUGUI setLabel = CreateTMP(setBtnGo.transform, "Label", new Vector2(10f, 0f), new Vector2(160f, 40f), 14.5f, new Color(1f, 0.90f, 0.65f, 1f));
        setLabel.text = "CÀI ĐẶT [ESC]";
        setLabel.fontStyle = FontStyles.Bold;

        // Tiêu đề Lò Rèn
        TextMeshProUGUI titleTmp = CreateTMP(parent, "ForgeTitle", new Vector2(0f, 480f), new Vector2(700f, 44f), 28f, new Color(1f, 0.86f, 0.28f, 1f));
        titleTmp.text = "LÒ RÈN HUYỀN THUẬT (THE MYSTIC FORGE)";
        titleTmp.fontStyle = FontStyles.Bold;

        // Hộp thông báo trạng thái Toast
        GameObject toastGo = new GameObject("StatusToastBox", typeof(RectTransform), typeof(Image), typeof(Outline));
        toastGo.transform.SetParent(parent, false);
        RectTransform tRt = toastGo.GetComponent<RectTransform>();
        tRt.anchoredPosition = new Vector2(0f, 435f);
        tRt.sizeDelta = new Vector2(980f, 36f);

        Image tImg = toastGo.GetComponent<Image>();
        tImg.color = new Color(0.08f, 0.08f, 0.14f, 0.95f);
        Outline tOl = toastGo.GetComponent<Outline>();
        tOl.effectColor = new Color(0.45f, 0.55f, 0.85f, 0.8f);
        tOl.effectDistance = new Vector2(1.2f, -1.2f);

        statusToastText = CreateTMP(toastGo.transform, "ToastLabel", Vector2.zero, new Vector2(960f, 32f), 14.5f, new Color(0.92f, 0.96f, 1f, 1f));
        statusToastText.fontStyle = FontStyles.Bold;
    }

    // =========================================================================
    // 2. LEFT PANEL: TÚI MẶT XÚC XẮC DỰ TRỮ (POOL GRID & COMBINE BAR)
    // =========================================================================
    private void BuildLeftPoolPanel(Transform parent)
    {
        GameObject panel = new GameObject("LeftPanel_FacePool", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(parent, false);
        RectTransform pRt = panel.GetComponent<RectTransform>();
        pRt.anchorMin = new Vector2(0.5f, 0.5f);
        pRt.anchorMax = new Vector2(0.5f, 0.5f);
        pRt.anchoredPosition = new Vector2(-460f, -25f);
        pRt.sizeDelta = new Vector2(860f, 680f);

        Image pImg = panel.GetComponent<Image>();
        pImg.color = new Color(0.07f, 0.06f, 0.12f, 0.96f);
        Outline pOl = panel.GetComponent<Outline>();
        pOl.effectColor = new Color(0.35f, 0.45f, 0.75f, 0.8f);
        pOl.effectDistance = new Vector2(2f, -2f);

        // Header Panel Pool
        GameObject head = new GameObject("PoolHeader", typeof(RectTransform), typeof(Image));
        head.transform.SetParent(panel.transform, false);
        RectTransform hRt = head.GetComponent<RectTransform>();
        hRt.anchoredPosition = new Vector2(0f, 310f);
        hRt.sizeDelta = new Vector2(840f, 44f);
        head.GetComponent<Image>().color = new Color(0.12f, 0.10f, 0.20f, 0.98f);

        TextMeshProUGUI hTitle = CreateTMP(head.transform, "Title", new Vector2(-140f, 0f), new Vector2(500f, 36f), 17f, new Color(0.92f, 0.85f, 0.35f, 1f));
        hTitle.text = "TÚI MẶT XÚC XẮC DỰ TRỮ (POOL)";
        hTitle.fontStyle = FontStyles.Bold;
        hTitle.alignment = TextAlignmentOptions.Left;

        poolCountText = CreateTMP(head.transform, "Count", new Vector2(260f, 0f), new Vector2(260f, 36f), 14.5f, new Color(0.6f, 0.85f, 1f, 1f));
        poolCountText.text = "Số lượng: 0 mặt";
        poolCountText.alignment = TextAlignmentOptions.Right;

        // Thanh thao tác Cường Hóa / Hướng dẫn (Combine Action Bar)
        combineActionBarGo = new GameObject("CombineActionBar", typeof(RectTransform), typeof(Image), typeof(Outline));
        combineActionBarGo.transform.SetParent(panel.transform, false);
        RectTransform cbRt = combineActionBarGo.GetComponent<RectTransform>();
        cbRt.anchoredPosition = new Vector2(0f, 268f);
        cbRt.sizeDelta = new Vector2(830f, 40f);

        Image cbImg = combineActionBarGo.GetComponent<Image>();
        cbImg.color = new Color(0.10f, 0.08f, 0.18f, 0.95f);
        Outline cbOl = combineActionBarGo.GetComponent<Outline>();
        cbOl.effectColor = new Color(0.4f, 0.35f, 0.65f, 0.6f);
        cbOl.effectDistance = new Vector2(1.2f, -1.2f);

        combineGuideText = CreateTMP(combineActionBarGo.transform, "GuideText", Vector2.zero, new Vector2(810f, 32f), 13f, new Color(0.85f, 0.88f, 0.96f, 0.9f));
        combineGuideText.text = "<i>Nhấp 1 mặt để gán vào xúc xắc • Nhấp 2 mặt giống nhau để KẾT HỢP CƯỜNG HÓA</i>";

        // Nút Kết Hợp Cường Hóa (ẩn khi chưa chọn 2 mặt giống nhau)
        combineExecuteBtn = CreateSimpleButton(combineActionBarGo.transform, "CombineExecuteBtn", Vector2.zero, new Vector2(620f, 36f),
            new Color(0.48f, 0.28f, 0.06f, 1f), new Color(1f, 0.85f, 0.25f, 1f), out combineExecuteBtnText);
        combineExecuteBtn.onClick.AddListener(OnCombineExecuteButtonClicked);
        combineExecuteBtn.gameObject.SetActive(false);

        // Scroll Area for Pool Cards
        GameObject scrollGo = new GameObject("PoolScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
        scrollGo.transform.SetParent(panel.transform, false);
        RectTransform sRt = scrollGo.GetComponent<RectTransform>();
        sRt.anchoredPosition = new Vector2(0f, -32f);
        sRt.sizeDelta = new Vector2(830f, 540f);

        Image sImg = scrollGo.GetComponent<Image>();
        sImg.color = new Color(0.04f, 0.04f, 0.07f, 0.85f);
        Mask mask = scrollGo.GetComponent<Mask>();
        mask.showMaskGraphic = true;

        ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;

        GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
        contentGo.transform.SetParent(scrollGo.transform, false);
        poolGridContent = contentGo.transform;

        RectTransform cRt = contentGo.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f);
        cRt.anchoredPosition = Vector2.zero;
        cRt.sizeDelta = new Vector2(0f, 600f);

        GridLayoutGroup grid = contentGo.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(150f, 185f);
        grid.spacing = new Vector2(12f, 14f);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;

        ContentSizeFitter csf = contentGo.GetComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        sr.content = cRt;
    }

    // =========================================================================
    // 3. RIGHT PANEL: 3 VIÊN XÚC XẮC & 6 Ô MẶT
    // =========================================================================
    private void BuildRightDicePanel(Transform parent)
    {
        GameObject panel = new GameObject("RightPanel_DiceBag", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(parent, false);
        RectTransform pRt = panel.GetComponent<RectTransform>();
        pRt.anchorMin = new Vector2(0.5f, 0.5f);
        pRt.anchorMax = new Vector2(0.5f, 0.5f);
        pRt.anchoredPosition = new Vector2(460f, -25f);
        pRt.sizeDelta = new Vector2(860f, 680f);

        Image pImg = panel.GetComponent<Image>();
        pImg.color = new Color(0.07f, 0.06f, 0.12f, 0.96f);
        Outline pOl = panel.GetComponent<Outline>();
        pOl.effectColor = new Color(0.85f, 0.65f, 0.25f, 0.8f);
        pOl.effectDistance = new Vector2(2f, -2f);

        // 3 Tabs chọn Xúc Xắc trên đỉnh
        GameObject tabsGo = new GameObject("DiceTabs", typeof(RectTransform));
        tabsGo.transform.SetParent(panel.transform, false);
        RectTransform tbRt = tabsGo.GetComponent<RectTransform>();
        tbRt.anchoredPosition = new Vector2(0f, 310f);
        tbRt.sizeDelta = new Vector2(840f, 44f);

        diceTabButtons.Clear();
        diceTabLabels.Clear();

        string[] tabNames = new string[] { "VIÊN 1: CHIẾN BINH", "VIÊN 2: HỘ VỆ", "VIÊN 3: CÂN BẰNG" };
        float[] tabX = new float[] { -280f, 0f, 280f };

        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            GameObject tabBtnGo = new GameObject($"Tab_{i}", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
            tabBtnGo.transform.SetParent(tabsGo.transform, false);
            RectTransform tRt = tabBtnGo.GetComponent<RectTransform>();
            tRt.anchoredPosition = new Vector2(tabX[i], 0f);
            tRt.sizeDelta = new Vector2(265f, 40f);

            Image tImg = tabBtnGo.GetComponent<Image>();
            tImg.color = new Color(0.14f, 0.12f, 0.20f, 0.95f);
            Outline tOl = tabBtnGo.GetComponent<Outline>();
            tOl.effectColor = new Color(0.6f, 0.5f, 0.25f, 0.7f);
            tOl.effectDistance = new Vector2(1.2f, -1.2f);

            Button btn = tabBtnGo.GetComponent<Button>();
            btn.targetGraphic = tImg;
            btn.onClick.AddListener(() =>
            {
                selectedDiceIndex = idx;
                RefreshRightDiceUI();
                ShowToast($"Đã chuyển sang {tabNames[idx]}.");
            });

            TextMeshProUGUI tLabel = CreateTMP(tabBtnGo.transform, "Label", Vector2.zero, new Vector2(250f, 34f), 13.5f, Color.white);
            tLabel.text = tabNames[i];
            tLabel.fontStyle = FontStyles.Bold;

            diceTabButtons.Add(btn);
            diceTabLabels.Add(tLabel);
        }

        // Thông tin tóm tắt về Viên Xúc Xắc đang chọn
        dieSummaryTitleText = CreateTMP(panel.transform, "DieTitle", new Vector2(0f, 268f), new Vector2(820f, 28f), 16f, new Color(1f, 0.88f, 0.35f, 1f));
        dieSummaryTitleText.fontStyle = FontStyles.Bold;

        dieSummaryRuleText = CreateTMP(panel.transform, "DieRule", new Vector2(0f, 240f), new Vector2(820f, 24f), 12.5f, new Color(0.85f, 0.88f, 0.95f, 0.9f));

        // Khung hiển thị 6 Ô Mặt Xúc Xắc (2 hàng x 3 cột)
        GameObject slotsGo = new GameObject("DieSlotsGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        slotsGo.transform.SetParent(panel.transform, false);
        dieSlotsContainer = slotsGo.transform;

        RectTransform slRt = slotsGo.GetComponent<RectTransform>();
        slRt.anchoredPosition = new Vector2(0f, -40f);
        slRt.sizeDelta = new Vector2(820f, 480f);

        GridLayoutGroup slGrid = slotsGo.GetComponent<GridLayoutGroup>();
        slGrid.cellSize = new Vector2(250f, 220f);
        slGrid.spacing = new Vector2(24f, 20f);
        slGrid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        slGrid.startAxis = GridLayoutGroup.Axis.Horizontal;
        slGrid.childAlignment = TextAnchor.MiddleCenter;
        slGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        slGrid.constraintCount = 3;
    }

    // =========================================================================
    // 4. BOTTOM BAR: NÂNG CẤP KỸ NĂNG NHÂN VẬT (GDD 3.2)
    // =========================================================================
    private void BuildBottomSkillBar(Transform parent)
    {
        skillBarGo = new GameObject("SkillForgeBar", typeof(RectTransform), typeof(Image), typeof(Outline));
        skillBarGo.transform.SetParent(parent, false);
        RectTransform bRt = skillBarGo.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0.5f, 0f);
        bRt.anchorMax = new Vector2(0.5f, 0f);
        bRt.anchoredPosition = new Vector2(0f, 32f);
        bRt.sizeDelta = new Vector2(1100f, 48f);

        Image img = skillBarGo.GetComponent<Image>();
        img.color = new Color(0.08f, 0.07f, 0.14f, 0.95f);
        Outline ol = skillBarGo.GetComponent<Outline>();
        ol.effectColor = new Color(0.5f, 0.45f, 0.7f, 0.7f);
        ol.effectDistance = new Vector2(1.2f, -1.2f);

        pendingUpgradesBadgeText = CreateTMP(skillBarGo.transform, "Badge", new Vector2(-380f, 0f), new Vector2(300f, 40f), 13.5f, new Color(1f, 0.85f, 0.35f, 1f));
        pendingUpgradesBadgeText.alignment = TextAlignmentOptions.Left;
        pendingUpgradesBadgeText.fontStyle = FontStyles.Bold;

        // Nút nâng cấp Kỹ Năng Thường
        upgradeNormalSkillBtn = CreateSimpleButton(skillBarGo.transform, "NormalSkillBtn", new Vector2(20f, 0f), new Vector2(290f, 38f),
            new Color(0.12f, 0.32f, 0.20f, 0.95f), new Color(0.35f, 0.85f, 0.5f, 0.9f), out upgradeNormalSkillText);
        upgradeNormalSkillBtn.onClick.AddListener(() =>
        {
            GameManager gm = GameManager.ResolveInstance();
            if (gm != null && gm.pendingForgeUpgrades > 0)
            {
                gm.UpgradeNormalSkill();
                gm.ConsumeForgeUpgrade();
                AudioManager.ResolveInstance().PlayForge();
                RefreshAllUI();
                ShowToast($"[CẢI TIẾN] Đã nâng cấp Kỹ năng Thường lên Cấp {gm.normalSkillLevel} (+{gm.GetNormalSkillDamage()} ST)!");
            }
            else
            {
                ShowToast("[CHÚ Ý] Bạn không còn Lượt Rèn khả dụng để nâng cấp Kỹ Năng.");
            }
        });

        // Nút nâng cấp Kỹ Năng Tối Thượng
        upgradeUltimateSkillBtn = CreateSimpleButton(skillBarGo.transform, "UltSkillBtn", new Vector2(340f, 0f), new Vector2(320f, 38f),
            new Color(0.42f, 0.22f, 0.08f, 0.95f), new Color(1f, 0.75f, 0.25f, 0.9f), out upgradeUltimateSkillText);
        upgradeUltimateSkillBtn.onClick.AddListener(() =>
        {
            GameManager gm = GameManager.ResolveInstance();
            if (gm != null && gm.pendingForgeUpgrades > 0)
            {
                gm.UpgradeUltimateSkill();
                gm.ConsumeForgeUpgrade();
                AudioManager.ResolveInstance().PlayForge();
                RefreshAllUI();
                ShowToast($"[CẢI TIẾN] Đã nâng cấp Kỹ năng Tối thượng lên Cấp {gm.ultimateSkillLevel} ({gm.GetUltimateSkillDamage()} ST + {gm.GetUltimateSkillBurnStacks()} Cháy)!");
            }
            else
            {
                ShowToast("[CHÚ Ý] Bạn không còn Lượt Rèn khả dụng để nâng cấp Kỹ Năng.");
            }
        });
    }

    // =========================================================================
    // 5. CONFIRMATION MODAL (XÁC NHẬN CƯỜNG HÓA MẶT XÚC XẮC)
    // =========================================================================
    private void BuildConfirmationModal(Transform parent)
    {
        confirmModalGo = new GameObject("ConfirmationModalRoot", typeof(RectTransform), typeof(Image));
        confirmModalGo.transform.SetParent(parent, false);
        confirmModalGo.transform.SetAsLastSibling();

        RectTransform mRt = confirmModalGo.GetComponent<RectTransform>();
        mRt.anchorMin = Vector2.zero;
        mRt.anchorMax = Vector2.one;
        mRt.offsetMin = Vector2.zero;
        mRt.offsetMax = Vector2.zero;

        Image backdrop = confirmModalGo.GetComponent<Image>();
        backdrop.color = new Color(0.02f, 0.02f, 0.04f, 0.88f);

        // Dialog Box
        GameObject dialog = new GameObject("DialogBox", typeof(RectTransform), typeof(Image), typeof(Outline));
        dialog.transform.SetParent(confirmModalGo.transform, false);
        RectTransform dRt = dialog.GetComponent<RectTransform>();
        dRt.anchorMin = new Vector2(0.5f, 0.5f);
        dRt.anchorMax = new Vector2(0.5f, 0.5f);
        dRt.sizeDelta = new Vector2(660f, 380f);
        dRt.anchoredPosition = Vector2.zero;

        Image dImg = dialog.GetComponent<Image>();
        dImg.color = new Color(0.10f, 0.09f, 0.17f, 0.98f);
        Outline dOl = dialog.GetComponent<Outline>();
        dOl.effectColor = new Color(1f, 0.85f, 0.25f, 0.95f);
        dOl.effectDistance = new Vector2(2.5f, -2.5f);

        // Header Title
        TextMeshProUGUI mTitle = CreateTMP(dialog.transform, "Title", new Vector2(0f, 145f), new Vector2(620f, 40f), 22f, new Color(1f, 0.88f, 0.35f, 1f));
        mTitle.text = "XÁC NHẬN CƯỜNG HÓA MẶT XÚC XẮC";
        mTitle.fontStyle = FontStyles.Bold;

        // Body Message
        confirmModalBodyText = CreateTMP(dialog.transform, "Body", new Vector2(0f, 35f), new Vector2(600f, 170f), 15.5f, Color.white);

        // Nút CÓ, CƯỜNG HÓA NGAY
        TextMeshProUGUI yesText;
        confirmModalYesBtn = CreateSimpleButton(dialog.transform, "YesButton", new Vector2(-140f, -135f), new Vector2(250f, 48f),
            new Color(0.14f, 0.42f, 0.22f, 0.98f), new Color(0.35f, 0.95f, 0.55f, 0.95f), out yesText);
        yesText.text = "CÓ, CƯỜNG HÓA NGAY";
        confirmModalYesBtn.onClick.AddListener(OnConfirmMergeYesClicked);

        // Nút HỦY BỎ
        TextMeshProUGUI noText;
        confirmModalNoBtn = CreateSimpleButton(dialog.transform, "NoButton", new Vector2(140f, -135f), new Vector2(250f, 48f),
            new Color(0.42f, 0.16f, 0.16f, 0.98f), new Color(0.95f, 0.45f, 0.45f, 0.95f), out noText);
        noText.text = "HỦY BỎ";
        confirmModalNoBtn.onClick.AddListener(() =>
        {
            confirmModalGo.SetActive(false);
            ShowToast("Đã hủy thao tác kết hợp.");
        });

        confirmModalGo.SetActive(false);
    }

    // =========================================================================
    // 6. REFRESH & POPULATE UI
    // =========================================================================
}
