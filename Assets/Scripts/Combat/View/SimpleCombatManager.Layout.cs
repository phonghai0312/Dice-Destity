using TMPro; // Thư viện TextMeshPro dùng để tạo và tùy chỉnh các nhãn văn bản UI (TextMeshProUGUI)
using UnityEngine; // Thư viện lõi của Unity (Canvas, Transform, RectTransform, GameObject, Vector2, Color, ...)
using UnityEngine.UI; // Thư viện hệ thống UI của Unity (Image, Button, Outline, ...)

/// <summary>
/// Phần (partial) chuyên trách áp dụng bố cục sàn đấu thiết kế mới và khởi tạo các lớp phủ HUD runtime
/// cho <see cref="SimpleCombatManager"/>.
/// </summary>
public partial class SimpleCombatManager
{
    /// <summary>
    /// Tìm Canvas gốc trong scene và ủy quyền cho <see cref="CombatArenaLayout"/> định dạng lại
    /// toàn bộ bố cục chiến đấu: thanh tiêu đề, khu vực Hiệp Sĩ, khu vực Quái Vật và khay xúc xắc.
    /// </summary>
    private void ApplyRedesignedCombatLayout()
    {
        Canvas canvas = UIBuilder.FindRootCanvas();
        if (canvas == null) return;

        Transform root = canvas.transform;

        // Áp dụng bố cục và phong cách cho từng phân khu trên màn hình chiến đấu
        CombatArenaLayout.StyleHeader(root);
        playerTargetRing = CombatArenaLayout.StylePlayer(root, playerEntity != null ? playerEntity.transform : null, playerHPFill, playerHPLabel);
        CombatArenaLayout.StyleEnemy(root, enemyEntity != null ? enemyEntity.transform : null, enemyHPFill, enemyHPLabel,
            enemyNameLabel, out enemyTargetRing, out enemyIntentBgImage, out enemyIntentOutline);
        CombatArenaLayout.StyleTray(root, diceSlots, rerollButton, undoButton, endTurnButton);
    }

    /// <summary>
    /// Đảm bảo tất cả các phần tử UI phủ (overlay) cần thiết trong trận đấu đều tồn tại lúc runtime:
    /// nhãn lượt, thanh trạng thái Hiệp Sĩ/Quái Vật, banner ý định địch, tiến trình ải, tooltip,
    /// nút Undo, thanh kỹ năng nhân vật và menu tạm dừng.
    /// </summary>
    private void EnsureRuntimeCombatOverlays()
    {
        Canvas rootCanvas = UIBuilder.FindRootCanvas();
        if (rootCanvas == null) return;

        // Cache TurnBadge label once instead of GameObject.Find every update
        Transform turnBadgeTr = rootCanvas.transform.Find("TurnBadge");
        if (turnBadgeTr != null)
        {
            turnBadgeLabel = turnBadgeTr.GetComponentInChildren<TextMeshProUGUI>();
        }

        // 1. Nhãn trạng thái & Giáp của Player (đặt ngay dưới Thanh Máu Hiệp Sĩ, không đè lên tên)
        if (playerEntity != null && playerStatusLabel == null)
        {
            GameObject pBadgeBg = CreateStatusPillPanel(
                rootCanvas.transform,
                "PlayerStatusPanel",
                new Vector2(-450f, -195f),
                new Vector2(340f, 34f),
                new Color(0.75f, 0.58f, 0.22f, 0.85f));

            playerStatusLabel = CreateOverlayLabel(
                pBadgeBg.transform,
                "PlayerStatusBadge",
                Vector2.zero,
                new Vector2(330f, 32f),
                16.5f,
                new Color(0.68f, 0.92f, 1f, 1f));
        }

        // 2. Nhãn trạng thái & Giáp của Enemy (đặt ngay dưới Thanh Máu Quái Vật)
        if (enemyEntity != null && enemyStatusLabel == null)
        {
            GameObject eBadgeBg = CreateStatusPillPanel(
                rootCanvas.transform,
                "EnemyStatusPanel",
                new Vector2(450f, -195f),
                new Vector2(340f, 34f),
                new Color(0.75f, 0.58f, 0.22f, 0.85f));

            enemyStatusLabel = CreateOverlayLabel(
                eBadgeBg.transform,
                "EnemyStatusBadge",
                Vector2.zero,
                new Vector2(330f, 32f),
                16.5f,
                new Color(1f, 0.88f, 0.55f, 1f));
        }

        // 3. Banner Ý Định Quái Vật (Enemy Intent)
        GameObject sceneIntentTextGo = GameObject.Find("IntentText");
        if (sceneIntentTextGo != null)
        {
            // Tái sử dụng nhãn IntentText đã có sẵn trong scene và chuẩn hóa lại cỡ chữ/màu sắc
            enemyIntentLabel = sceneIntentTextGo.GetComponent<TextMeshProUGUI>();
            if (enemyIntentLabel != null)
            {
                enemyIntentLabel.fontSize = 17.5f;
                enemyIntentLabel.color = new Color(1f, 0.94f, 0.78f, 1f);
            }
        }
        else if (enemyEntity != null && enemyIntentLabel == null)
        {
            // Nếu scene chưa có thì tự tạo mới khung nền, viền cảnh báo và nhãn văn bản Intent
            GameObject intentBg = new GameObject("EnemyIntentBanner");
            intentBg.transform.SetParent(rootCanvas.transform, false);
            RectTransform bgRt = intentBg.AddComponent<RectTransform>();
            bgRt.anchoredPosition = new Vector2(450f, 262f);
            bgRt.sizeDelta = new Vector2(390f, 44f);

            enemyIntentBgImage = intentBg.AddComponent<Image>();
            enemyIntentBgImage.color = new Color(0.09f, 0.09f, 0.14f, 0.92f);
            enemyIntentBgImage.raycastTarget = false;

            enemyIntentOutline = CombatArenaLayout.EnsureOutline(intentBg, new Color(0.95f, 0.35f, 0.25f, 0.9f), 1.5f);

            enemyIntentLabel = CreateOverlayLabel(
                intentBg.transform,
                "IntentText",
                Vector2.zero,
                new Vector2(376f, 40f),
                17.5f,
                new Color(1f, 0.94f, 0.78f, 1f));
        }

        // 4. Huy hiệu Tiến Trình Hành Trình 3 Ải ở Góc Trái Đỉnh
        if (stageProgressLabel == null)
        {
            GameObject progBg = CreateStatusPillPanel(
                rootCanvas.transform,
                "StageProgressBanner",
                new Vector2(-650f, 498f),
                new Vector2(460f, 38f),
                new Color(0.72f, 0.55f, 0.18f, 0.65f));

            stageProgressLabel = CreateOverlayLabel(
                progBg.transform,
                "StageProgressText",
                Vector2.zero,
                new Vector2(445f, 34f),
                15.5f,
                new Color(0.95f, 0.9f, 0.75f, 1f));

            // Ẩn mặc định banner tiến trình sau khi khởi tạo
            progBg.SetActive(false);
        }

        // 5. Panel Tooltip Chiến Thuật nằm ngay trên Khay Xúc Xắc (DiceTray)
        if (tooltipPanel == null)
        {
            tooltipPanel = new GameObject("DiceTooltipBanner");
            tooltipPanel.transform.SetParent(rootCanvas.transform, false);
            RectTransform rt = tooltipPanel.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 218f);
            rt.sizeDelta = new Vector2(1020f, 42f);

            Image bg = tooltipPanel.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.14f, 0.93f);
            bg.raycastTarget = false;
            CombatArenaLayout.EnsureOutline(tooltipPanel, new Color(0.75f, 0.6f, 0.22f, 0.65f), 1.2f);

            tooltipLabel = CreateOverlayLabel(
                tooltipPanel.transform,
                "TooltipText",
                Vector2.zero,
                new Vector2(996f, 38f),
                16.5f,
                new Color(0.92f, 0.96f, 1f, 1f));

            // Đặt trạng thái gợi ý mặc định (ẩn panel cho tới khi hover vào xúc xắc/kỹ năng)
            SetDefaultHintText();
        }

        // 6. Tạo nút UNDO đặt ngang hàng với nút RE-ROLL trong Khay Xúc Xắc
        if (undoButton == null && rerollButton != null)
        {
            // Nhân bản từ nút Reroll để đồng bộ giao diện, sau đó căn chỉnh vị trí và xóa listener cũ
            GameObject undoObj = Instantiate(rerollButton.gameObject, rerollButton.transform.parent);
            undoObj.name = "UndoButton";
            RectTransform undoRt = undoObj.GetComponent<RectTransform>();
            if (undoRt != null)
            {
                undoRt.anchorMin = new Vector2(0.5f, 0f);
                undoRt.anchorMax = new Vector2(0.5f, 0f);
                undoRt.pivot = new Vector2(0.5f, 0.5f);
                undoRt.anchoredPosition = new Vector2(710f, 146f);
                undoRt.sizeDelta = new Vector2(178f, 48f);
            }
            CombatArenaLayout.EnsureOutline(undoObj, new Color(0.85f, 0.65f, 0.25f, 0.75f), 1.2f);

            undoButton = undoObj.GetComponent<Button>();
            undoButton.onClick.RemoveAllListeners();
            UpdateButtonCaption(undoButton, "UNDO (0) [Z]");
        }

        // 7. Cụm Thanh Năng Lượng (10 vạch Energy Pips) & 2 Kỹ Năng Nhân Vật (Skill Thường & Skill Tối Thượng)
        if (characterSkillBarUI == null)
        {
            characterSkillBarUI = rootCanvas.GetComponentInChildren<CharacterSkillBarUI>(true);
            if (characterSkillBarUI == null)
            {
                characterSkillBarUI = gameObject.AddComponent<CharacterSkillBarUI>();
            }
            characterSkillBarUI.Initialize(this, playerEntity, rootCanvas.transform);
        }

        // 8. Nút Truy Cập Nhanh Bách Khoa Xúc Xắc (Codex) & Menu Tạm Dừng [ESC]
        PauseMenuUI.AttachToCanvas(rootCanvas.transform);
    }

    /// <summary>
    /// Tạo một tấm panel dạng viên thuốc (pill) nền tối kèm viền nổi để chứa nhãn trạng thái hoặc tiến trình.
    /// </summary>
    /// <param name="parent">Transform cha gắn panel.</param>
    /// <param name="name">Tên GameObject của panel.</param>
    /// <param name="anchoredPos">Vị trí neo (<c>anchoredPosition</c>).</param>
    /// <param name="size">Kích thước rộng x cao (<c>sizeDelta</c>).</param>
    /// <param name="outlineColor">Màu viền <see cref="Outline"/> bao quanh panel.</param>
    /// <returns>GameObject của panel vừa được khởi tạo.</returns>
    private GameObject CreateStatusPillPanel(
        Transform parent,
        string name,
        Vector2 anchoredPos,
        Vector2 size,
        Color outlineColor)
    {
        RectTransform rt = UIBuilder.CreatePanel(parent, name, new Color(0.06f, 0.07f, 0.12f, 0.88f), size, anchoredPos);
        CombatArenaLayout.EnsureOutline(rt.gameObject, outlineColor, 1.2f);
        return rt.gameObject;
    }

    /// <summary>
    /// Tạo nhanh một nhãn văn bản <see cref="TextMeshProUGUI"/> căn giữa phục vụ cho các lớp phủ HUD.
    /// </summary>
    /// <param name="parent">Transform cha gắn nhãn.</param>
    /// <param name="name">Tên GameObject của nhãn.</param>
    /// <param name="anchoredPos">Vị trí neo tương đối so với cha.</param>
    /// <param name="size">Kích thước khung chữ.</param>
    /// <param name="fontSize">Cỡ chữ.</param>
    /// <param name="color">Màu chữ.</param>
    /// <returns>Thành phần <see cref="TextMeshProUGUI"/> vừa tạo.</returns>
    private TextMeshProUGUI CreateOverlayLabel(
        Transform parent,
        string name,
        Vector2 anchoredPos,
        Vector2 size,
        float fontSize,
        Color color)
    {
        TextMeshProUGUI tmp = UIBuilder.CreateTMP(parent, name, string.Empty, fontSize, color, TextAlignmentOptions.Center);
        RectTransform rt = tmp.rectTransform;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        return tmp;
    }
}
