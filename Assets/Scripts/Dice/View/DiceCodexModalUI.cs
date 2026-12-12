using UnityEngine; // Cung cấp MonoBehaviour, GameObject, Transform, RectTransform, Color, Vector2, Input, KeyCode, Canvas
using UnityEngine.UI; // Cung cấp Image, Outline, Button, GridLayoutGroup để dựng giao diện cửa sổ Codex
using System.Collections.Generic; // Cung cấp List<T> cho danh sách mặt xúc xắc và túi xúc xắc
using TMPro; // Cung cấp TextMeshProUGUI, TextAlignmentOptions và FontStyles để hiển thị văn bản RichText

/// <summary>
/// DiceCodexModalUI — Cửa sổ Từ Điển Mặt Xúc Xắc &amp; Kiểm Tra Túi Xúc Xắc + Kỹ Năng Nhân Vật.
/// Có thể mở từ MainMenu, StageMap, TheForge hoặc CombatScene để người chơi tra cứu công thức
/// sát thương, độ hiếm và trạng thái 3 viên xúc xắc 6 mặt đang trang bị.
/// </summary>
public class DiceCodexModalUI : MonoBehaviour
{
    /// <summary>GameObject gốc của toàn bộ cửa sổ modal (chứa lớp nền mờ backdrop).</summary>
    private GameObject modalRoot;

    /// <summary>Khung nội dung của Tab 1 hiển thị lưới danh mục toàn bộ các mặt xúc xắc chuẩn GDD.</summary>
    private GameObject catalogTabView;

    /// <summary>Khung nội dung của Tab 2 hiển thị 3 viên xúc xắc đang trang bị và thông tin 2 kỹ năng nhân vật.</summary>
    private GameObject bagAndSkillsTabView;

    /// <summary>Nút chuyển sang Tab 1 (Danh mục mặt xúc xắc chuẩn GDD).</summary>
    private Button tabCatalogBtn;

    /// <summary>Nút chuyển sang Tab 2 (Túi xúc xắc &amp; Kỹ năng hiện tại của nhân vật).</summary>
    private Button tabBagBtn;

    /// <summary>Ô văn bản bên trái Tab 2 liệt kê chi tiết 3 viên xúc xắc và 6 mặt của từng viên.</summary>
    private TextMeshProUGUI bagSummaryText;

    /// <summary>Ô văn bản bên phải Tab 2 hiển thị HP, hệ thống Năng Lượng, 2 Kỹ năng chủ động và cơ chế Thiêu Đốt.</summary>
    private TextMeshProUGUI skillsSummaryText;

    /// <summary>
    /// Bật/tắt cửa sổ Codex nếu đã tồn tại dưới <paramref name="parentCanvas"/>, hoặc khởi tạo mới nếu chưa có.
    /// </summary>
    /// <param name="parentCanvas">Transform của Canvas cha (nếu null sẽ tự tìm Root Canvas qua <see cref="UIBuilder"/>).</param>
    /// <returns>Thể hiện <see cref="DiceCodexModalUI"/> đang hoạt động, hoặc null nếu không tìm thấy Canvas.</returns>
    public static DiceCodexModalUI ToggleOrCreate(Transform parentCanvas)
    {
        // Tự động tìm Canvas gốc của scene nếu caller không truyền vào
        if (parentCanvas == null)
        {
            Canvas found = UIBuilder.FindRootCanvas();
            if (found != null) parentCanvas = found.transform;
        }
        if (parentCanvas == null) return null;

        // Nếu modal đã được tạo trước đó, chỉ cần đảo trạng thái hiển thị và làm mới dữ liệu khi mở lại
        DiceCodexModalUI existing = parentCanvas.GetComponentInChildren<DiceCodexModalUI>(true);
        if (existing != null)
        {
            bool nextState = !existing.gameObject.activeSelf;
            existing.gameObject.SetActive(nextState);
            if (nextState)
            {
                existing.transform.SetAsLastSibling();
                existing.RefreshBagAndSkillsContent();
            }
            return existing;
        }

        // Chưa có -> Tạo GameObject mới phủ toàn màn hình trên Canvas và dựng toàn bộ cây UI Codex
        GameObject go = new GameObject("DiceCodexModalUI", typeof(RectTransform));
        go.transform.SetParent(parentCanvas, false);
        go.transform.SetAsLastSibling();

        UIBuilder.FullFill(go.GetComponent<RectTransform>());

        DiceCodexModalUI codex = go.AddComponent<DiceCodexModalUI>();
        codex.BuildCodexHierarchy();
        codex.RefreshBagAndSkillsContent();
        return codex;
    }

    /// <summary>
    /// Lắng nghe phím Escape mỗi khung hình để đóng cửa sổ Codex và đánh dấu phím Escape đã được tiêu thụ.
    /// </summary>
    private void Update()
    {
        // Khi nhấn Esc: chặn SettingsModalUI mở chồng trong cùng frame, phát âm click và ẩn modal
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SettingsModalUI.MarkEscapeConsumed();
            AudioManager.ResolveInstance().PlayButtonClick();
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Dựng toàn bộ cấu trúc UI phân cấp của cửa sổ Codex bằng code: lớp nền mờ, khung chính, thanh tiêu đề,
    /// 2 nút chuyển Tab, nút Đóng, lưới danh mục mặt xúc xắc (Tab 1) và 2 khung tóm tắt Túi/Kỹ năng (Tab 2).
    /// </summary>
    private void BuildCodexHierarchy()
    {
        modalRoot = gameObject;

        // Lớp nền tối bán trong suốt che phía sau modal
        Image backdrop = modalRoot.AddComponent<Image>();
        backdrop.color = new Color(0.02f, 0.02f, 0.05f, 0.88f);

        // Khung bảng chính căn giữa màn hình kích thước 1420x840 có viền vàng
        GameObject panel = new GameObject("CodexPanel", typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(modalRoot.transform, false);
        RectTransform pRt = panel.GetComponent<RectTransform>();
        pRt.anchorMin = new Vector2(0.5f, 0.5f);
        pRt.anchorMax = new Vector2(0.5f, 0.5f);
        pRt.sizeDelta = new Vector2(1420f, 840f);
        pRt.anchoredPosition = Vector2.zero;

        panel.GetComponent<Image>().color = new Color(0.07f, 0.06f, 0.12f, 0.98f);
        Outline pOl = panel.GetComponent<Outline>();
        pOl.effectColor = new Color(0.92f, 0.75f, 0.25f, 0.95f);
        pOl.effectDistance = new Vector2(2.5f, -2.5f);

        // Header tiêu đề chính của cửa sổ Codex
        TextMeshProUGUI titleTmp = CreateTMP(
            panel.transform,
            "CodexTitle",
            "BÁCH KHOA XÚC XẮC & TÚI ĐỒ CHIẾN THUẬT (CODEX)",
            new Vector2(-240f, 376f),
            new Vector2(880f, 44f),
            25f,
            new Color(1f, 0.86f, 0.34f, 1f),
            TextAlignmentOptions.Left);
        titleTmp.fontStyle = FontStyles.Bold;

        // 2 Tab chuyển đổi: [13 Mặt Xúc Xắc] và [Túi Xúc Xắc & Kỹ Năng Hiệp Sĩ]
        tabCatalogBtn = CreateStyledButton(
            panel.transform,
            "TabCatalogButton",
            "13 MẶT XÚC XẮC CHUẨN GDD",
            new Vector2(210f, 376f),
            new Vector2(260f, 42f),
            new Color(0.48f, 0.32f, 0.08f, 0.98f),
            new Color(1f, 0.84f, 0.28f, 1f),
            14.5f);
        tabCatalogBtn.onClick.AddListener(() => SwitchTab(showCatalog: true));

        tabBagBtn = CreateStyledButton(
            panel.transform,
            "TabBagButton",
            "TÚI XÚC XẮC & KỸ NĂNG HIỆN TẠI",
            new Vector2(485f, 376f),
            new Vector2(270f, 42f),
            new Color(0.14f, 0.16f, 0.26f, 0.96f),
            new Color(0.45f, 0.72f, 1f, 0.85f),
            14.5f);
        tabBagBtn.onClick.AddListener(() => SwitchTab(showCatalog: false));

        // Nút Đóng góc trên bên phải
        Button closeBtn = CreateStyledButton(
            panel.transform,
            "CloseCodexButton",
            "ĐÓNG",
            new Vector2(655f, 376f),
            new Vector2(76f, 42f),
            new Color(0.56f, 0.14f, 0.16f, 0.98f),
            new Color(1f, 0.45f, 0.45f, 0.9f),
            14f);
        closeBtn.onClick.AddListener(() => gameObject.SetActive(false));

        // --- TAB 1: DANH MỤC 13 MẶT XÚC XẮC (Bố trí dạng lưới 4 cột) ---
        catalogTabView = new GameObject("CatalogTabView", typeof(RectTransform), typeof(GridLayoutGroup));
        catalogTabView.transform.SetParent(panel.transform, false);
        RectTransform catRt = catalogTabView.GetComponent<RectTransform>();
        catRt.anchoredPosition = new Vector2(0f, -28f);
        catRt.sizeDelta = new Vector2(1360f, 710f);

        GridLayoutGroup grid = catalogTabView.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(326f, 162f);
        grid.spacing = new Vector2(16f, 16f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.UpperCenter;

        PopulateAll13FacesGrid(catalogTabView.transform);

        // --- TAB 2: TÚI XÚC XẮC (3 VIÊN) & 2 KỸ NĂNG NHÂN VẬT ---
        bagAndSkillsTabView = new GameObject("BagAndSkillsTabView", typeof(RectTransform));
        bagAndSkillsTabView.transform.SetParent(panel.transform, false);
        RectTransform bagRt = bagAndSkillsTabView.GetComponent<RectTransform>();
        bagRt.anchoredPosition = new Vector2(0f, -28f);
        bagRt.sizeDelta = new Vector2(1360f, 710f);

        // Khung trái: Liệt kê 3 Viên Xúc Xắc và 6 ô mặt của từng viên
        GameObject bagBox = CreateCardFrame(
            bagAndSkillsTabView.transform,
            "PlayerBagBox",
            new Vector2(-335f, 0f),
            new Vector2(660f, 690f),
            new Color(0.09f, 0.08f, 0.15f, 0.96f),
            new Color(0.85f, 0.68f, 0.25f, 0.85f));

        bagSummaryText = CreateTMP(
            bagBox.transform,
            "BagSummaryText",
            "",
            Vector2.zero,
            new Vector2(616f, 646f),
            15.5f,
            new Color(0.92f, 0.95f, 1f, 1f),
            TextAlignmentOptions.TopLeft);

        // Khung phải: 2 Kỹ Năng Chủ Động & Cơ chế Năng Lượng / Thiêu Đốt
        GameObject skillBox = CreateCardFrame(
            bagAndSkillsTabView.transform,
            "PlayerSkillsBox",
            new Vector2(345f, 0f),
            new Vector2(660f, 690f),
            new Color(0.09f, 0.08f, 0.15f, 0.96f),
            new Color(0.35f, 0.78f, 1f, 0.85f));

        skillsSummaryText = CreateTMP(
            skillBox.transform,
            "SkillsSummaryText",
            "",
            Vector2.zero,
            new Vector2(616f, 646f),
            15.5f,
            new Color(0.92f, 0.95f, 1f, 1f),
            TextAlignmentOptions.TopLeft);

        // Mặc định mở sẵn Tab 1 (Danh mục mặt xúc xắc)
        SwitchTab(showCatalog: true);
    }

    /// <summary>
    /// Chuyển đổi hiển thị giữa Tab Danh Mục Mặt Xúc Xắc và Tab Túi Xúc Xắc &amp; Kỹ Năng,
    /// đồng thời cập nhật màu highlight cho 2 nút Tab.
    /// </summary>
    /// <param name="showCatalog">True để hiển thị Tab 1 (Danh mục), false để hiển thị Tab 2 (Túi &amp; Kỹ năng).</param>
    private void SwitchTab(bool showCatalog)
    {
        if (catalogTabView != null) catalogTabView.SetActive(showCatalog);
        if (bagAndSkillsTabView != null) bagAndSkillsTabView.SetActive(!showCatalog);

        // Tô sáng nút Tab 1 khi đang chọn, làm tối khi không chọn
        if (tabCatalogBtn != null)
        {
            Image img = tabCatalogBtn.GetComponent<Image>();
            if (img != null)
            {
                img.color = showCatalog
                    ? new Color(0.55f, 0.36f, 0.08f, 0.98f)
                    : new Color(0.14f, 0.14f, 0.22f, 0.92f);
            }
        }

        // Tô sáng nút Tab 2 khi đang chọn, làm tối khi không chọn
        if (tabBagBtn != null)
        {
            Image img = tabBagBtn.GetComponent<Image>();
            if (img != null)
            {
                img.color = !showCatalog
                    ? new Color(0.18f, 0.36f, 0.58f, 0.98f)
                    : new Color(0.14f, 0.14f, 0.22f, 0.92f);
            }
        }

        // Luôn đồng bộ lại nội dung túi xúc xắc và cấp kỹ năng mới nhất mỗi khi chuyển sang Tab 2
        if (!showCatalog)
        {
            RefreshBagAndSkillsContent();
        }
    }

    /// <summary>
    /// Sinh toàn bộ các thẻ mặt xúc xắc chuẩn từ <see cref="DiceCatalog.GetAllCanonicalFaces"/> vào lưới Tab 1.
    /// </summary>
    /// <param name="gridParent">Transform của đối tượng chứa <see cref="GridLayoutGroup"/>.</param>
    private void PopulateAll13FacesGrid(Transform gridParent)
    {
        List<DiceFaceData> allFaces = DiceCatalog.GetAllCanonicalFaces();

        // Duyệt từng mặt chuẩn để dựng 1 thẻ thông tin gồm tiêu đề, nhóm, chỉ số V và mô tả quy tắc
        for (int i = 0; i < allFaces.Count; i++)
        {
            DiceFaceData face = allFaces[i];
            if (face == null) continue;

            // Chọn màu nền theo nhóm kỹ năng và màu viền theo bậc độ hiếm
            Color cardBg = GetCategoryColor(face.type);
            Color borderCol = GetRarityBorderColor(face.rarity);

            GameObject card = CreateCardFrame(
                gridParent,
                $"CodexFace_{i + 1}_{face.faceName}",
                Vector2.zero,
                new Vector2(326f, 162f),
                cardBg,
                borderCol);

            string rarityTag = DiceFaceVisualStyle.GetRarityColoredTag(face.rarity);
            string typeLabel = DiceFaceVisualStyle.GetFaceTypeVietnamese(face.type);

            // Dòng tiêu đề thẻ: số thứ tự, tên mặt, thẻ độ hiếm, nhóm và chỉ số V
            TextMeshProUGUI header = CreateTMP(
                card.transform,
                "CardHeader",
                $"<b>#{i + 1}. {face.faceName.ToUpper()}</b>   {rarityTag}\n<size=12><color=#cbd5e1>Nhóm: {typeLabel}  •  Chỉ số V = {face.valueV}</color></size>",
                new Vector2(0f, 44f),
                new Vector2(302f, 52f),
                14.5f,
                new Color(1f, 0.94f, 0.78f, 1f),
                TextAlignmentOptions.TopLeft);

            // Lấy nội dung quy tắc từ tooltip và cắt bỏ dòng tiêu đề đầu tiên (tránh lặp tên mặt)
            string cleanRule = face.GetTooltipText();
            int nl = cleanRule.IndexOf('\n');
            if (nl >= 0 && nl + 1 < cleanRule.Length) cleanRule = cleanRule.Substring(nl + 1);

            // Nội dung mô tả chi tiết công thức / hiệu ứng của mặt xúc xắc
            CreateTMP(
                card.transform,
                "CardRule",
                cleanRule,
                new Vector2(0f, -26f),
                new Vector2(302f, 82f),
                13.5f,
                new Color(0.90f, 0.94f, 0.98f, 1f),
                TextAlignmentOptions.TopLeft);
        }
    }

    /// <summary>
    /// Làm mới nội dung Tab 2 bằng cách đọc trực tiếp trạng thái túi xúc xắc, HP và cấp độ kỹ năng hiện tại từ <see cref="GameManager"/>.
    /// </summary>
    public void RefreshBagAndSkillsContent()
    {
        // Lấy túi xúc xắc đang chơi từ GameManager; nếu chưa có thì dùng bộ khởi đầu mặc định để hiển thị
        GameManager gm = GameManager.ResolveInstance();
        List<DiceInstance> bag = (gm != null && gm.playerDiceBag != null && gm.playerDiceBag.Count > 0)
            ? gm.playerDiceBag
            : DiceCatalog.CreateStarterDiceBag();

        // Cập nhật khung trái: liệt kê từng viên xúc xắc và 6 ô mặt (kèm trạng thái khóa hoặc emoji kỹ năng)
        if (bagSummaryText != null)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendLine("<size=20><color=#fde047><b>🎒 TÚI XÚC XẮC LỤC DIỆN ĐANG TRANG BỊ (3 VIÊN × 6 MẶT)</b></color></size>\n");

            for (int d = 0; d < bag.Count; d++)
            {
                DiceInstance die = bag[d];
                if (die == null) continue;
                sb.AppendLine($"<color=#38bdf8><b>■ VIÊN #{d + 1}: {die.diceName.ToUpper()}</b></color>");
                if (die.faces != null)
                {
                    for (int f = 0; f < die.faces.Length; f++)
                    {
                        if (die.IsSlotLocked(f))
                        {
                            sb.AppendLine($"   • Ô #{f + 1}: <color=#94a3b8>[ĐANG KHÓA]</color>");
                            continue;
                        }
                        DiceFaceData face = die.faces[f];
                        if (face == null) continue;
                        string emoji = GetSkillEmoji(face.GetResolvedSkillKind());
                        sb.AppendLine($"   • Ô #{f + 1}: <b>{emoji} {face.faceName}</b> (V={face.valueV}, {face.rarity})");
                    }
                }
                sb.AppendLine();
            }
            bagSummaryText.text = sb.ToString();
        }

        // Cập nhật khung phải: thông số HP, Năng lượng, Kỹ năng Thường, Kỹ năng Tối thượng và quy tắc Thiêu Đốt
        if (skillsSummaryText != null)
        {
            int normLvl = gm != null ? gm.normalSkillLevel : 1;
            int normCost = gm != null ? gm.normalSkillBaseCost : 2;
            int normDmg = gm != null ? gm.GetNormalSkillDamage() : 5;

            int ultLvl = gm != null ? gm.ultimateSkillLevel : 1;
            int ultCost = gm != null ? gm.ultimateSkillBaseCost : 6;
            int ultDmg = gm != null ? gm.GetUltimateSkillDamage() : 14;
            int ultBurn = gm != null ? gm.GetUltimateSkillBurnStacks() : 4;

            int curHP = gm != null ? gm.playerCurrentHP : 70;
            int maxHP = gm != null ? gm.playerMaxHP : 70;

            skillsSummaryText.text =
                "<size=20><color=#fde047><b>HỆ THỐNG KỸ NĂNG NHÂN VẬT & NĂNG LƯỢNG</b></color></size>\n\n" +
                $"• <b>Máu Hiệp Sĩ hiện tại:</b> <color=#4ade80>{curHP} / {maxHP} HP</color>\n" +
                "• <b>Thanh Năng Lượng (Energy):</b> Khởi đầu mỗi trận ở mức <b>0 / 10 NL</b>.\n" +
                "  Sử dụng các mặt xúc xắc <i>Mana Spark (+2 NL)</i>, <i>Arcane Surge (+3 NL, +2 Giáp)</i> hoặc <i>Overcharge (+4 NL, giảm 1 NL chi phí)</i> để nạp đầy thanh kỹ năng.\n\n" +
                $"<color=#38bdf8><b>1. KỸ NĂNG THƯỜNG — CẤP {normLvl} (Phím tắt [1])</b></color>\n" +
                $"   • Chi phí: <b>{normCost} Năng lượng (NL)</b>\n" +
                $"   • Hiệu ứng: Gây ngay <b>{normDmg} sát thương đơn vị</b> lên mục tiêu.\n" +
                "   • Nâng cấp tại Xưởng Rèn: <b>+3 Sát thương</b> mỗi cấp.\n\n" +
                $"<color=#fb923c><b>2. KỸ NĂNG TỐI THƯỢNG (ULTIMATE) — CẤP {ultLvl} (Phím tắt [2])</b></color>\n" +
                $"   • Chi phí: <b>{ultCost} Năng lượng (NL)</b>\n" +
                $"   • Hiệu ứng: Giáng đòn hủy diệt gây <b>{ultDmg} sát thương lớn</b> và áp <b>+{ultBurn} tầng Thiêu đốt (Burn)</b> lên đối thủ!\n" +
                "   • Nâng cấp tại Xưởng Rèn: <b>+4 Sát thương & +2 tầng Thiêu đốt</b> mỗi cấp.\n\n" +
                "<color=#facc15><b>CƠ CHẾ HIỆU ỨNG THIÊU ĐỐT (BURN):</b></color>\n" +
                "   • Vào cuối mỗi hiệp (RoundEnd), mục tiêu dính Thiêu đốt chịu <b>sát thương chuẩn bỏ qua Giáp</b> bằng đúng số tầng Thiêu đốt hiện có, sau đó giảm đi 1 tầng.";
        }
    }

    /// <summary>
    /// Trả về biểu tượng emoji minh họa cho từng loại kỹ năng mặt xúc xắc trong danh sách túi đồ Tab 2.
    /// </summary>
    /// <param name="kind">Loại kỹ năng của mặt xúc xắc.</param>
    /// <returns>Chuỗi ký tự emoji tương ứng.</returns>
    private string GetSkillEmoji(DiceSkillKind kind)
    {
        // Ánh xạ kỹ năng sang biểu tượng trực quan tương ứng
        switch (kind)
        {
            case DiceSkillKind.Strike: return "⚔";
            case DiceSkillKind.HeavySlash: return "💥";
            case DiceSkillKind.Vampiric: return "🩸";
            case DiceSkillKind.Block: return "🛡";
            case DiceSkillKind.IronWall: return "🏰";
            case DiceSkillKind.Regenerate: return "💚";
            case DiceSkillKind.Purify: return "✨";
            case DiceSkillKind.PoisonSting: return "☠";
            case DiceSkillKind.ShockStun: return "⚡";
            case DiceSkillKind.Ignite: return "🔥";
            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
            case DiceSkillKind.Overcharge: return "🔷";
            default: return "💨";
        }
    }

    /// <summary>
    /// Trả về màu nền tối đặc trưng cho thẻ Codex dựa theo nhóm loại mặt xúc xắc.
    /// </summary>
    /// <param name="t">Nhóm loại mặt xúc xắc.</param>
    /// <returns>Màu nền <see cref="Color"/> tương ứng với nhóm.</returns>
    private Color GetCategoryColor(DiceFaceType t)
    {
        // Dùng các sắc độ tối để làm nổi bật chữ sáng và viền độ hiếm trên thẻ Codex
        switch (t)
        {
            case DiceFaceType.Attack: return new Color(0.32f, 0.11f, 0.14f, 0.96f);
            case DiceFaceType.Defend: return new Color(0.11f, 0.22f, 0.38f, 0.96f);
            case DiceFaceType.Heal: return new Color(0.11f, 0.30f, 0.20f, 0.96f);
            case DiceFaceType.Status: return new Color(0.26f, 0.13f, 0.36f, 0.96f);
            case DiceFaceType.Energy: return new Color(0.10f, 0.28f, 0.46f, 0.96f);
            default: return new Color(0.18f, 0.18f, 0.22f, 0.94f);
        }
    }

    /// <summary>
    /// Lấy màu viền của thẻ theo bậc độ hiếm thông qua <see cref="DiceFaceVisualStyle.GetRarityColor"/>.
    /// </summary>
    /// <param name="rarity">Bậc độ hiếm của mặt xúc xắc.</param>
    /// <returns>Màu viền <see cref="Color"/> tương ứng.</returns>
    private Color GetRarityBorderColor(DiceFaceRarity rarity) => DiceFaceVisualStyle.GetRarityColor(rarity);

    /// <summary>
    /// Tạo một khung thẻ UI có màu nền và viền Outline thông qua <see cref="UIBuilder"/>.
    /// </summary>
    /// <param name="parent">Transform cha chứa khung thẻ.</param>
    /// <param name="name">Tên GameObject của khung thẻ.</param>
    /// <param name="pos">Tọa độ neo (anchoredPosition).</param>
    /// <param name="size">Kích thước khung thẻ (sizeDelta).</param>
    /// <param name="bgCol">Màu nền của khung.</param>
    /// <param name="borderCol">Màu viền Outline của khung.</param>
    /// <returns>GameObject khung thẻ vừa tạo.</returns>
    private GameObject CreateCardFrame(Transform parent, string name, Vector2 pos, Vector2 size, Color bgCol, Color borderCol)
    {
        RectTransform rt = UIBuilder.CreatePanel(parent, name, bgCol, size, pos, raycastTarget: true);
        UIBuilder.EnsureOutline(rt.gameObject, borderCol, new Vector2(1.6f, -1.6f));
        return rt.gameObject;
    }

    /// <summary>
    /// Tạo một nút bấm có phong cách thống nhất cho thanh tiêu đề cửa sổ Codex.
    /// </summary>
    /// <param name="parent">Transform cha chứa nút.</param>
    /// <param name="name">Tên GameObject của nút.</param>
    /// <param name="labelText">Chuỗi nhãn hiển thị trên nút.</param>
    /// <param name="pos">Tọa độ neo của nút.</param>
    /// <param name="size">Kích thước rộng × cao của nút.</param>
    /// <param name="bgCol">Màu nền của nút.</param>
    /// <param name="borderCol">Màu viền Outline của nút.</param>
    /// <param name="fontSize">Cỡ chữ của nhãn nút.</param>
    /// <returns>Thành phần <see cref="Button"/> vừa tạo.</returns>
    private Button CreateStyledButton(Transform parent, string name, string labelText, Vector2 pos, Vector2 size, Color bgCol, Color borderCol, float fontSize)
    {
        return UIBuilder.CreateButton(parent, name, labelText, pos, size, bgCol, borderCol, Color.white, fontSize, null, out _);
    }

    /// <summary>
    /// Tạo một đối tượng <see cref="TextMeshProUGUI"/> với nội dung, vị trí, kích thước, cỡ chữ, màu sắc và căn lề chỉ định.
    /// </summary>
    /// <param name="parent">Transform cha chứa nhãn chữ.</param>
    /// <param name="name">Tên GameObject của nhãn chữ.</param>
    /// <param name="content">Nội dung văn bản hiển thị.</param>
    /// <param name="pos">Tọa độ neo (anchoredPosition).</param>
    /// <param name="size">Kích thước khung chữ (sizeDelta).</param>
    /// <param name="fontSize">Cỡ chữ.</param>
    /// <param name="col">Màu chữ.</param>
    /// <param name="align">Kiểu căn lề của TextMeshPro.</param>
    /// <returns>Thành phần <see cref="TextMeshProUGUI"/> vừa tạo.</returns>
    private TextMeshProUGUI CreateTMP(Transform parent, string name, string content, Vector2 pos, Vector2 size, float fontSize, Color col, TextAlignmentOptions align)
    {
        TextMeshProUGUI tmp = UIBuilder.CreateTMP(parent, name, content, fontSize, col, align);
        RectTransform rt = tmp.rectTransform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return tmp;
    }
}
