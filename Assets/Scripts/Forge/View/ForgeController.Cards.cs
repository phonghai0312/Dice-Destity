using static ForgeCardStyle; // Import tĩnh các hàm lấy màu độ hiếm, nhãn độ hiếm, màu nhóm và mô tả chỉ số cho thẻ
using static ForgeWidgets; // Import tĩnh hàm CreateTMP để tạo nhanh nhãn văn bản trên các thẻ Lò Rèn
using UnityEngine; // Cung cấp GameObject, Transform, RectTransform, Color, Vector2, Sprite
using UnityEngine.UI; // Cung cấp Image, Outline, Button để dựng thẻ mặt xúc xắc và ô xúc xắc
using System.Collections.Generic; // Cung cấp List<T> cho danh sách mặt dự trữ trong Pool
using TMPro; // Cung cấp TextMeshProUGUI và FontStyles để hiển thị thông tin trên thẻ và thanh kỹ năng

/// <summary>
/// Phần mở rộng (partial) của <see cref="ForgeController"/> chuyên đảm nhiệm việc tạo và làm mới
/// toàn bộ các thẻ hiển thị trong Lò Rèn: thẻ mặt dự trữ (Pool), thanh hành động kết hợp,
/// 6 ô mặt của viên xúc xắc đang xem và thanh nâng cấp kỹ năng nhân vật.
/// </summary>
public partial class ForgeController
{
    /// <summary>
    /// Làm mới đồng bộ tất cả 4 khu vực UI chính của Lò Rèn: Pool bên trái, Xúc xắc bên phải, Thanh kỹ năng và Thanh kết hợp.
    /// </summary>
    public void RefreshAllUI()
    {
        RefreshLeftPoolUI();
        RefreshRightDiceUI();
        RefreshSkillBarUI();
        RefreshCombineActionBar();
    }

    /// <summary>
    /// Xóa các thẻ cũ và dựng lại toàn bộ danh sách thẻ mặt xúc xắc trong kho dự trữ (Pool) bên trái theo trạng thái hiện tại.
    /// </summary>
    public void RefreshLeftPoolUI()
    {
        // Dọn sạch các GameObject thẻ Pool của lần vẽ trước
        foreach (GameObject c in spawnedPoolCardGos)
        {
            if (c != null) Destroy(c);
        }
        spawnedPoolCardGos.Clear();

        // Đọc danh sách mặt dự trữ từ GameManager và cập nhật nhãn đếm số lượng
        GameManager gm = GameManager.ResolveInstance();
        List<DiceFaceData> pool = gm != null ? gm.playerFacePool : null;
        int count = pool != null ? pool.Count : 0;

        if (poolCountText != null)
        {
            poolCountText.text = $"Số lượng: <b><color=#fbbf24>{count} mặt</color></b>";
        }

        if (pool == null || poolGridContent == null) return;

        // Sinh lần lượt từng thẻ mặt trong Pool kèm trạng thái đang chọn (A hoặc B)
        for (int i = 0; i < pool.Count; i++)
        {
            int poolIdx = i;
            DiceFaceData face = pool[i];
            if (face == null) continue;

            bool isSelectedA = (selectedPoolIndexA == poolIdx);
            bool isSelectedB = (selectedPoolIndexB == poolIdx);

            GameObject cardGo = CreatePoolCardItem(poolGridContent, poolIdx, face, isSelectedA, isSelectedB);
            spawnedPoolCardGos.Add(cardGo);
        }
    }

    /// <summary>
    /// Tạo một thẻ mặt xúc xắc hoàn chỉnh hiển thị trong Grid kho dự trữ (Pool),
    /// bao gồm khung nền, viền highlight khi được chọn, huy hiệu cấp độ, phần thân thẻ, sự kiện click và kéo-thả.
    /// </summary>
    /// <param name="parent">Transform cha (Grid nội dung Pool).</param>
    /// <param name="poolIdx">Chỉ số của mặt này trong <c>playerFacePool</c>.</param>
    /// <param name="face">Dữ liệu mặt xúc xắc cần hiển thị.</param>
    /// <param name="isSelectedA">True nếu thẻ này là lựa chọn thứ nhất.</param>
    /// <param name="isSelectedB">True nếu thẻ này là lựa chọn thứ hai (ghép đôi).</param>
    /// <returns>GameObject thẻ mặt vừa được khởi tạo.</returns>
    private GameObject CreatePoolCardItem(Transform parent, int poolIdx, DiceFaceData face, bool isSelectedA, bool isSelectedB)
    {
        GameObject cardGo = new GameObject($"PoolCard_{poolIdx}", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button), typeof(ForgeDraggableCard));
        cardGo.transform.SetParent(parent, false);

        RectTransform rt = cardGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(150f, 185f);

        // Tô màu nền sáng hơn khi thẻ đang được chọn
        Image img = cardGo.GetComponent<Image>();
        img.color = (isSelectedA || isSelectedB) ? new Color(0.18f, 0.14f, 0.28f, 1f) : new Color(0.11f, 0.10f, 0.17f, 0.98f);
        img.raycastTarget = true;

        // Tô viền vàng dày khi đang chọn, hoặc viền theo bậc độ hiếm khi ở trạng thái thường
        Color rarityColor = GetRarityColor(face.rarity);
        Outline ol = cardGo.GetComponent<Outline>();

        if (isSelectedA || isSelectedB)
        {
            ol.effectColor = new Color(1f, 0.88f, 0.25f, 1f);
            ol.effectDistance = new Vector2(3f, -3f);
        }
        else
        {
            ol.effectColor = rarityColor;
            ol.effectDistance = new Vector2(1.5f, -1.5f);
        }

        // Level Badge trên đầu thẻ hiển thị trạng thái [GHÉP ĐÔI], [ĐÃ CHỌN] hoặc [Độ hiếm • CẤP X]
        GameObject badgeGo = new GameObject("Badge", typeof(RectTransform), typeof(Image));
        badgeGo.transform.SetParent(cardGo.transform, false);
        RectTransform bRt = badgeGo.GetComponent<RectTransform>();
        bRt.anchoredPosition = new Vector2(0f, 74f);
        bRt.sizeDelta = new Vector2(140f, 22f);
        Image bImg = badgeGo.GetComponent<Image>();
        bImg.color = (isSelectedA || isSelectedB) ? new Color(0.35f, 0.25f, 0.08f, 0.95f) : new Color(0.16f, 0.14f, 0.25f, 0.95f);
        bImg.raycastTarget = false;

        TextMeshProUGUI bTmp = CreateTMP(badgeGo.transform, "Text", Vector2.zero, new Vector2(136f, 20f), 11.5f,
            (isSelectedA || isSelectedB) ? new Color(1f, 0.88f, 0.25f, 1f) : rarityColor);

        if (selectedPoolIndexA >= 0 && selectedPoolIndexB >= 0 && (isSelectedA || isSelectedB))
        {
            bTmp.text = "[ GHÉP ĐÔI ]";
        }
        else if (isSelectedA)
        {
            bTmp.text = "[ ĐÃ CHỌN ]";
        }
        else
        {
            bTmp.text = $"{GetRarityLabel(face.rarity)} • CẤP {face.level}";
        }
        bTmp.fontStyle = FontStyles.Bold;

        // Dựng phần thân thẻ (tên mặt, chỉ số chính, icon kỹ năng và mô tả ngắn)
        PopulateFaceCardBody(
            cardGo.transform,
            face,
            width: 140f,
            nameY: 44f, nameFontSize: 13.5f,
            statY: 16f, statFontSize: 15f,
            iconY: -16f, iconSize: 36f,
            descY: -58f, descHeight: 40f, descFontSize: 10.5f);

        // Click Event: Bấm vào thẻ trong Pool để chọn / ghép cặp
        Button btn = cardGo.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(() =>
        {
            OnPoolCardClicked(poolIdx);
        });

        // Draggable setup (vẫn hỗ trợ kéo thả vào ô xúc xắc hoặc thẻ khác trong Pool)
        ForgeDraggableCard dragCard = cardGo.GetComponent<ForgeDraggableCard>();
        dragCard.location = ForgeDraggableCard.CardLocation.Pool;
        dragCard.poolIndex = poolIdx;
        dragCard.faceData = face;

        return cardGo;
    }

    /// <summary>
    /// Cập nhật thanh hành động Kết Hợp Cường Hóa phía dưới Pool:
    /// bật nút [KẾT HỢP CƯỜNG HÓA] nếu người chơi đã chọn 2 mặt hợp lệ có thể gộp; ngược lại hiện văn bản hướng dẫn.
    /// </summary>
    private void RefreshCombineActionBar()
    {
        if (combineActionBarGo == null) return;

        GameManager gm = GameManager.ResolveInstance();
        List<DiceFaceData> pool = gm != null ? gm.playerFacePool : null;

        // Kiểm tra xem cặp chỉ số (A, B) hiện tại có trỏ tới 2 mặt khác nhau cùng loại & cùng cấp hay không
        bool hasMatchingPair = false;
        DiceFaceData faceA = null;
        DiceFaceData faceB = null;

        if (pool != null && selectedPoolIndexA >= 0 && selectedPoolIndexA < pool.Count &&
            selectedPoolIndexB >= 0 && selectedPoolIndexB < pool.Count && selectedPoolIndexA != selectedPoolIndexB)
        {
            faceA = pool[selectedPoolIndexA];
            faceB = pool[selectedPoolIndexB];
            if (faceA != null && faceB != null && faceA.CanMergeWith(faceB))
            {
                hasMatchingPair = true;
            }
        }

        // Nếu đủ cặp hợp lệ -> Hiện nút Kết Hợp kèm thông tin cấp mới; ngược lại hiện dòng hướng dẫn ngữ cảnh
        if (hasMatchingPair && combineExecuteBtn != null && combineExecuteBtnText != null)
        {
            combineExecuteBtn.gameObject.SetActive(true);
            if (combineGuideText != null) combineGuideText.gameObject.SetActive(false);
            combineExecuteBtnText.text = $"KẾT HỢP CƯỜNG HÓA ({faceA.faceName} Cấp {faceA.level} + Cấp {faceB.level} -> Cấp {faceA.level + 1})";
        }
        else
        {
            if (combineExecuteBtn != null) combineExecuteBtn.gameObject.SetActive(false);
            if (combineGuideText != null)
            {
                combineGuideText.gameObject.SetActive(true);
                if (selectedPoolIndexA >= 0 && pool != null && selectedPoolIndexA < pool.Count)
                {
                    DiceFaceData picked = pool[selectedPoolIndexA];
                    combineGuideText.text = $"Đang chọn: <b><color=#fbbf24>{picked.faceName} Cấp {picked.level}</color></b> • Nhấp Ô Xúc Xắc bên phải để gán, hoặc nhấp mặt giống nhau để Kết Hợp";
                }
                else
                {
                    combineGuideText.text = "<i>Nhấp 1 mặt để gán vào xúc xắc • Nhấp 2 mặt giống nhau để KẾT HỢP CƯỜNG HÓA</i>";
                }
            }
        }
    }

    /// <summary>
    /// Làm mới toàn bộ bảng bên phải (Xúc Xắc): tô sáng Tab viên đang chọn, cập nhật tóm tắt giới hạn số lượng mặt
    /// và dựng lại 6 ô mặt của viên xúc xắc hiện tại.
    /// </summary>
    public void RefreshRightDiceUI()
    {
        // 1. Cập nhật Tab highlight cho 3 nút chọn Viên xúc xắc
        for (int i = 0; i < diceTabButtons.Count; i++)
        {
            bool isCurrent = (i == selectedDiceIndex);
            Image img = diceTabButtons[i].GetComponent<Image>();
            Outline ol = diceTabButtons[i].GetComponent<Outline>();
            if (img != null) img.color = isCurrent ? new Color(0.38f, 0.28f, 0.10f, 1f) : new Color(0.12f, 0.10f, 0.18f, 0.92f);
            if (ol != null) ol.effectColor = isCurrent ? new Color(1f, 0.88f, 0.25f, 1f) : new Color(0.45f, 0.40f, 0.30f, 0.6f);
            if (i < diceTabLabels.Count && diceTabLabels[i] != null)
            {
                diceTabLabels[i].color = isCurrent ? new Color(1f, 0.92f, 0.45f, 1f) : new Color(0.75f, 0.75f, 0.85f, 0.9f);
            }
        }

        // 2. Lấy DiceInstance tương ứng với Tab đang chọn
        GameManager gm = GameManager.ResolveInstance();
        DiceInstance curDie = (gm != null && selectedDiceIndex >= 0 && selectedDiceIndex < gm.playerDiceBag.Count)
            ? gm.playerDiceBag[selectedDiceIndex]
            : null;

        // Xóa các GameObject ô mặt cũ trước khi dựng mới
        foreach (GameObject s in spawnedDieSlotGos)
        {
            if (s != null) Destroy(s);
        }
        spawnedDieSlotGos.Clear();

        if (curDie == null || dieSlotsContainer == null) return;

        // Hiển thị tên viên và tỉ lệ số ô đã mở khóa / còn khóa
        int unlockedCount = curDie.GetUnlockedSlotCount();
        if (dieSummaryTitleText != null)
        {
            dieSummaryTitleText.text = $"<b>{curDie.diceName}</b> • <color=#4ade80>{unlockedCount}/6 Mặt khả dụng</color> ({(6 - unlockedCount)} Ô khóa)";
        }

        // Thống kê số lượng 4 hệ mặt cơ bản trên viên hiện tại (tối đa 2) và trên toàn bộ 3 viên (tối đa 4)
        if (dieSummaryRuleText != null)
        {
            int cStrike = curDie.CountFaceKind(DiceSkillKind.Strike);
            int cBlock = curDie.CountFaceKind(DiceSkillKind.Block);
            int cHeal = curDie.CountFaceKind(DiceSkillKind.Regenerate);
            int cEnergy = curDie.CountFaceKind(DiceSkillKind.ManaSpark);

            int tStrike = gm != null ? gm.CountTotalFaceKindAcrossAllDice(DiceSkillKind.Strike) : 0;
            int tBlock = gm != null ? gm.CountTotalFaceKindAcrossAllDice(DiceSkillKind.Block) : 0;
            int tHeal = gm != null ? gm.CountTotalFaceKindAcrossAllDice(DiceSkillKind.Regenerate) : 0;
            int tEnergy = gm != null ? gm.CountTotalFaceKindAcrossAllDice(DiceSkillKind.ManaSpark) : 0;

            dieSummaryRuleText.text = $"Viên này (tối đa 2): Công {cStrike}/2 • Thủ {cBlock}/2 • Hồi {cHeal}/2 • NL {cEnergy}/2 | Toàn bộ (tối đa 4): Công {tStrike}/4 • Thủ {tBlock}/4 • Hồi {tHeal}/4 • NL {tEnergy}/4";
        }

        // 3. Tạo 6 Ô Mặt Xúc Xắc cho viên đang chọn
        for (int s = 0; s < DiceInstance.FACES_COUNT; s++)
        {
            int slotIdx = s;
            bool isLocked = curDie.IsSlotLocked(s);
            DiceFaceData face = curDie.faces[s];

            GameObject slotGo = CreateDieSlotItem(dieSlotsContainer, selectedDiceIndex, slotIdx, isLocked, face);
            spawnedDieSlotGos.Add(slotGo);
        }
    }

    /// <summary>
    /// Tạo một ô mặt xúc xắc (DieSlot) trên bảng bên phải với 3 trạng thái hiển thị khác nhau:
    /// Đang khóa (Case A), Mặt trống sẵn sàng gán (Case B) hoặc Đang gắn mặt kỹ năng hoạt động (Case C).
    /// </summary>
    /// <param name="parent">Transform container chứa 6 ô mặt.</param>
    /// <param name="dieIdx">Chỉ số viên xúc xắc (0..2).</param>
    /// <param name="slotIdx">Chỉ số ô mặt trên viên (0..5).</param>
    /// <param name="isLocked">True nếu ô mặt này đang bị khóa.</param>
    /// <param name="face">Dữ liệu mặt xúc xắc hiện tại của ô (có thể null hoặc Blank).</param>
    /// <returns>GameObject ô mặt xúc xắc vừa được khởi tạo.</returns>
    private GameObject CreateDieSlotItem(Transform parent, int dieIdx, int slotIdx, bool isLocked, DiceFaceData face)
    {
        GameObject slotGo = new GameObject($"DieSlot_{slotIdx}", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button), typeof(ForgeDraggableCard));
        slotGo.transform.SetParent(parent, false);

        RectTransform rt = slotGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(250f, 220f);

        Image img = slotGo.GetComponent<Image>();
        img.raycastTarget = true;
        Outline ol = slotGo.GetComponent<Outline>();

        // Cấu hình component nhận sự kiện thả (Drop) từ thẻ trong Pool
        ForgeDraggableCard dragCard = slotGo.GetComponent<ForgeDraggableCard>();
        dragCard.location = ForgeDraggableCard.CardLocation.DieSlot;
        dragCard.dieIndex = dieIdx;
        dragCard.slotIndex = slotIdx;
        dragCard.faceData = face;
        dragCard.isLockedSlot = isLocked;

        // Button click event: Bấm vào ô xúc xắc để gán mặt đang chọn hoặc xem thông tin ô
        Button btn = slotGo.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(() =>
        {
            OnDieSlotClicked(dieIdx, slotIdx);
        });

        // Header nhỏ ở đỉnh ô hiển thị số thứ tự Ô # và trạng thái / độ hiếm
        GameObject slotHeader = new GameObject("SlotHeader", typeof(RectTransform), typeof(Image));
        slotHeader.transform.SetParent(slotGo.transform, false);
        RectTransform shRt = slotHeader.GetComponent<RectTransform>();
        shRt.anchoredPosition = new Vector2(0f, 92f);
        shRt.sizeDelta = new Vector2(236f, 24f);
        Image shImg = slotHeader.GetComponent<Image>();
        shImg.raycastTarget = false;

        if (isLocked)
        {
            // CASE A: Ô ĐANG KHÓA (nền tối, thông báo cần vượt thêm ải để mở khóa)
            img.color = new Color(0.05f, 0.05f, 0.07f, 0.95f);
            ol.effectColor = new Color(0.3f, 0.25f, 0.25f, 0.7f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            shImg.color = new Color(0.12f, 0.08f, 0.08f, 0.9f);
            TextMeshProUGUI shText = CreateTMP(slotHeader.transform, "Text", Vector2.zero, new Vector2(230f, 22f), 12f, new Color(0.9f, 0.4f, 0.4f, 1f));
            shText.text = $"Ô #{slotIdx + 1} • [ ĐANG KHÓA ]";
            shText.fontStyle = FontStyles.Bold;

            TextMeshProUGUI lockTitle = CreateTMP(slotGo.transform, "LockTitle", new Vector2(0f, 25f), new Vector2(230f, 36f), 20f, new Color(0.7f, 0.35f, 0.35f, 1f));
            lockTitle.text = "[ KHÓA ]";
            lockTitle.fontStyle = FontStyles.Bold;

            TextMeshProUGUI lockDesc = CreateTMP(slotGo.transform, "LockDesc", new Vector2(0f, -25f), new Vector2(220f, 50f), 12.5f, new Color(0.65f, 0.65f, 0.65f, 0.9f));
            lockDesc.text = "Đánh thắng thêm Ải trên Bản Đồ để mở khóa ô này!";
        }
        else if (face == null || face.GetResolvedSkillKind() == DiceSkillKind.Blank)
        {
            // CASE B: Ô MẶT TRỐNG ĐÃ MỞ KHÓA (viền xanh ngọc mời người chơi gán mặt mới)
            img.color = new Color(0.08f, 0.10f, 0.16f, 0.95f);
            ol.effectColor = new Color(0.35f, 0.85f, 0.6f, 0.85f);
            ol.effectDistance = new Vector2(2f, -2f);

            shImg.color = new Color(0.10f, 0.22f, 0.16f, 0.9f);
            TextMeshProUGUI shText = CreateTMP(slotHeader.transform, "Text", Vector2.zero, new Vector2(230f, 22f), 12f, new Color(0.45f, 1f, 0.65f, 1f));
            shText.text = $"Ô #{slotIdx + 1} • SẴN SÀNG";
            shText.fontStyle = FontStyles.Bold;

            TextMeshProUGUI blankTitle = CreateTMP(slotGo.transform, "BlankTitle", new Vector2(0f, 30f), new Vector2(230f, 32f), 17f, new Color(0.4f, 1f, 0.6f, 1f));
            blankTitle.text = "[ MẶT TRỐNG ]";
            blankTitle.fontStyle = FontStyles.Bold;

            TextMeshProUGUI blankDesc = CreateTMP(slotGo.transform, "BlankDesc", new Vector2(0f, -20f), new Vector2(220f, 50f), 12.5f, new Color(0.85f, 0.92f, 1f, 0.9f));
            blankDesc.text = "Nhấp chọn mặt trong Túi rồi nhấp vào đây để ghi đè!";
        }
        else
        {
            // CASE C: Ô ĐANG CÓ MẶT HOẠT ĐỘNG (hiển thị đầy đủ tên, chỉ số, icon và mô tả kỹ năng)
            img.color = new Color(0.11f, 0.10f, 0.18f, 0.98f);
            Color rarityColor = GetRarityColor(face.rarity);
            ol.effectColor = rarityColor;
            ol.effectDistance = new Vector2(2f, -2f);

            shImg.color = new Color(0.16f, 0.14f, 0.25f, 0.95f);
            TextMeshProUGUI shText = CreateTMP(slotHeader.transform, "Text", Vector2.zero, new Vector2(230f, 22f), 12f, rarityColor);
            shText.text = $"Ô #{slotIdx + 1} • {GetRarityLabel(face.rarity)} • CẤP {face.level}";
            shText.fontStyle = FontStyles.Bold;

            PopulateFaceCardBody(
                slotGo.transform,
                face,
                width: 230f,
                nameY: 55f, nameFontSize: 16f,
                statY: 24f, statFontSize: 17f,
                iconY: -14f, iconSize: 40f,
                descY: -62f, descHeight: 44f, descFontSize: 11.5f);
        }

        return slotGo;
    }

    /// <summary>
    /// Dựng phần nội dung chung bên trong một thẻ mặt xúc xắc (dùng cho cả thẻ Pool và ô DieSlot):
    /// tên mặt, chỉ số chính theo màu nhóm, biểu tượng Sprite kỹ năng và mô tả ngắn.
    /// </summary>
    /// <param name="cardParent">Transform cha của thẻ cần điền nội dung.</param>
    /// <param name="face">Dữ liệu mặt xúc xắc.</param>
    /// <param name="width">Chiều rộng vùng văn bản bên trong thẻ.</param>
    /// <param name="nameY">Tọa độ Y của nhãn tên mặt.</param>
    /// <param name="nameFontSize">Cỡ chữ của tên mặt.</param>
    /// <param name="statY">Tọa độ Y của nhãn chỉ số chính.</param>
    /// <param name="statFontSize">Cỡ chữ của chỉ số chính.</param>
    /// <param name="iconY">Tọa độ Y của biểu tượng kỹ năng.</param>
    /// <param name="iconSize">Kích thước cạnh (rộng = cao) của biểu tượng kỹ năng.</param>
    /// <param name="descY">Tọa độ Y của đoạn mô tả ngắn.</param>
    /// <param name="descHeight">Chiều cao khung mô tả ngắn.</param>
    /// <param name="descFontSize">Cỡ chữ của đoạn mô tả ngắn.</param>
    private void PopulateFaceCardBody(
        Transform cardParent,
        DiceFaceData face,
        float width,
        float nameY, float nameFontSize,
        float statY, float statFontSize,
        float iconY, float iconSize,
        float descY, float descHeight, float descFontSize)
    {
        // Xác định loại kỹ năng thực tế để lấy đúng icon và câu mô tả
        DiceSkillKind resolvedKind = face.GetResolvedSkillKind();

        // Tên mặt xúc xắc in đậm màu trắng
        TextMeshProUGUI nameTmp = CreateTMP(cardParent, "Name", new Vector2(0f, nameY), new Vector2(width, 28f), nameFontSize, Color.white);
        nameTmp.text = face.faceName;
        nameTmp.fontStyle = FontStyles.Bold;

        // Chỉ số chính tô theo màu nhóm loại mặt (Tấn công / Phòng thủ / Hồi máu / Năng lượng / Hiệu ứng)
        Color typeColor = GetFaceTypeColor(face.type);
        TextMeshProUGUI statTmp = CreateTMP(cardParent, "Stat", new Vector2(0f, statY), new Vector2(width, 26f), statFontSize, typeColor);
        statTmp.text = GetStatDisplayString(face);
        statTmp.fontStyle = FontStyles.Bold;

        // Biểu tượng kỹ năng ở giữa thẻ (chỉ tạo khi có Sprite hợp lệ)
        Sprite s = GetSpriteForSkill(resolvedKind);
        if (s != null)
        {
            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(cardParent, false);
            RectTransform iRt = iconGo.GetComponent<RectTransform>();
            iRt.anchoredPosition = new Vector2(0f, iconY);
            iRt.sizeDelta = new Vector2(iconSize, iconSize);
            Image iImg = iconGo.GetComponent<Image>();
            iImg.sprite = s;
            iImg.color = typeColor;
            iImg.raycastTarget = false;
        }

        // Mô tả ngắn tác dụng của kỹ năng ở phần dưới thẻ
        TextMeshProUGUI descTmp = CreateTMP(cardParent, "Desc", new Vector2(0f, descY), new Vector2(width, descHeight), descFontSize, new Color(0.82f, 0.86f, 0.92f, 0.9f));
        descTmp.text = GetSkillDescription(resolvedKind, face.valueV);
    }

    /// <summary>
    /// Làm mới thanh nâng cấp kỹ năng nhân vật: hiển thị số lượt rèn kỹ năng còn lại,
    /// xem trước cấp độ và chỉ số sau khi nâng của Kỹ năng Thường &amp; Tối Thượng, đồng thời bật/tắt khả năng bấm nút.
    /// </summary>
    private void RefreshSkillBarUI()
    {
        // Lấy thông số cấp độ và sát thương kỹ năng hiện tại từ GameManager (có giá trị mặc định dự phòng)
        GameManager gm = GameManager.ResolveInstance();
        int pending = gm != null ? gm.pendingForgeUpgrades : 0;
        int normLvl = gm != null ? gm.normalSkillLevel : 1;
        int ultLvl = gm != null ? gm.ultimateSkillLevel : 1;
        int normDmg = gm != null ? gm.GetNormalSkillDamage() : 5;
        int ultDmg = gm != null ? gm.GetUltimateSkillDamage() : 14;
        int ultBurn = gm != null ? gm.GetUltimateSkillBurnStacks() : 4;

        if (pendingUpgradesBadgeText != null)
        {
            pendingUpgradesBadgeText.text = $"Lượt Rèn Kỹ Năng còn lại: <b><color=#fbbf24>{pending}</color></b>";
        }

        if (upgradeNormalSkillText != null)
        {
            upgradeNormalSkillText.text = $"Nâng Skill Thường (Lv.{normLvl} -> Lv.{normLvl + 1}: {normDmg + 3} ST)";
        }

        if (upgradeUltimateSkillText != null)
        {
            upgradeUltimateSkillText.text = $"Nâng Skill Tối Thượng (Lv.{ultLvl} -> Lv.{ultLvl + 1}: {ultDmg + 4} ST + {ultBurn + 2} Cháy)";
        }

        // Chỉ cho phép nhấn nút nâng cấp khi người chơi còn ít nhất 1 lượt rèn kỹ năng
        bool canUpgrade = pending > 0;
        if (upgradeNormalSkillBtn != null) upgradeNormalSkillBtn.interactable = canUpgrade;
        if (upgradeUltimateSkillBtn != null) upgradeUltimateSkillBtn.interactable = canUpgrade;
    }

    // =========================================================================
    // 7. XỬ LÝ CLICK: CHỌN MẶT TRONG POOL & GÁN LÊN XÚC XẮC
    // =========================================================================
}
