using TMPro; // Thư viện TextMeshPro dùng để hiển thị và định dạng văn bản UI sắc nét (TMP_Text, TextMeshProUGUI)
using UnityEngine; // Thư viện lõi của Unity (GameObject, Transform, Color, Sprite, Mathf, Coroutine, Time, ...)
using UnityEngine.UI; // Thư viện hệ thống UI của Unity (Image, Button, Outline, ...)
using System.Collections; // Thư viện cung cấp IEnumerator phục vụ chạy các Coroutine bất đồng bộ theo thời gian
using System.Collections.Generic; // Thư viện cung cấp các kiểu tập hợp generic như List<T>, Dictionary<K, V>

/// <summary>
/// Phần (partial) chuyên quản lý cập nhật giao diện HUD chiến đấu của <see cref="SimpleCombatManager"/>:
/// tiến trình ải, trạng thái/hiệu ứng thực thể, khe xúc xắc, tooltip, ý định kẻ địch, nút điều khiển, thanh máu và chữ nổi.
/// </summary>
public partial class SimpleCombatManager
{
    /// <summary>
    /// Cập nhật nhãn hiển thị tiến trình hành trình qua 3 ải (Goblin -> Orc -> Minotaur),
    /// tô sáng ải hiện tại và đánh dấu các ải đã vượt qua.
    /// </summary>
    private void UpdateStageProgressUI()
    {
        if (stageProgressLabel == null) return;

        // Xây dựng chuỗi định dạng Rich Text cho từng ải dựa trên chỉ số currentStage
        string s1 = currentStage == 1 ? "<color=#ffd166><b>[Ải 1: Goblin]</b></color>" : (currentStage > 1 ? "<color=#52b788>[X] Ải 1</color>" : "Ải 1");
        string s2 = currentStage == 2 ? "<color=#ffd166><b>[Ải 2: Orc]</b></color>" : (currentStage > 2 ? "<color=#52b788>[X] Ải 2</color>" : "Ải 2");
        string s3 = currentStage == 3 ? "<color=#ef476f><b>[Ải 3: Minotaur]</b></color>" : "Ải 3";

        // Ghép các mốc ải thành một dòng tiến trình và cập nhật lên nhãn HUD
        SetTMPText(stageProgressLabel, $"HÀNH TRÌNH:  {s1}  >>  {s2}  >>  {s3}");
    }

    // =========================================================================
    // 3. ĐĂNG KÝ OBSERVER EVENTS CHO MÁU, GIÁP, HIỆU ỨNG & NHẬN SÁT THƯƠNG
    // =========================================================================

    /// <summary>
    /// Làm mới nhãn hiển thị trạng thái (Giáp, Độc, Thiêu đốt, Choáng, Yếu, +Công) và Năng lượng (nếu là Hiệp Sĩ)
    /// cho một thực thể chiến đấu cụ thể.
    /// </summary>
    /// <param name="entity">Thực thể chiến đấu (Hiệp Sĩ hoặc Quái Vật) cần đọc trạng thái.</param>
    /// <param name="statusLabel">Thành phần TextMeshProUGUI hiển thị chuỗi trạng thái tương ứng.</param>
    private void RefreshEntityStatusDisplay(BattleEntity entity, TextMeshProUGUI statusLabel)
    {
        if (entity == null || statusLabel == null) return;

        // Thu thập danh sách các huy hiệu trạng thái đang có hiệu lực (> 0) của thực thể
        List<string> badges = new List<string>();
        if (entity.CurrentShield > 0) badges.Add($"<color=#38bdf8>Giáp: {entity.CurrentShield}</color>");
        if (entity.PoisonStacks > 0) badges.Add($"<color=#c084fc>Độc: {entity.PoisonStacks}</color>");
        if (entity.BurnStacks > 0) badges.Add($"<color=#fb923c>Thiêu đốt: {entity.BurnStacks}</color>");
        if (entity.StunStacks > 0) badges.Add($"<color=#facc15>Choáng: {entity.StunStacks}</color>");
        if (entity.WeakStacks > 0) badges.Add($"<color=#94a3b8>Yếu: {entity.WeakStacks}</color>");
        if (entity.BonusAttack > 0) badges.Add($"<color=#fb923c>+Công: {entity.BonusAttack}</color>");

        string text;
        if (entity == playerEntity)
        {
            // Với Hiệp Sĩ: luôn kèm thông tin Năng lượng hiện tại / tối đa bên cạnh các trạng thái
            string energyStr = $"<color=#7dd3fc>Năng lượng: {entity.CurrentEnergy} / {entity.MaxEnergy}</color>";
            if (badges.Count > 0)
            {
                text = $"{string.Join("   ", badges)}   |   {energyStr}";
            }
            else
            {
                text = energyStr;
            }
        }
        else
        {
            // Với Quái Vật: hiển thị danh sách trạng thái hoặc mặc định "Bình thường" nếu không có hiệu ứng nào
            text = badges.Count > 0 ? string.Join("   ", badges) : "<color=#94a3b8>Giáp: 0 - Bình thường</color>";
        }

        // Ghi nội dung đã định dạng lên nhãn UI
        SetTMPText(statusLabel, text);
    }

    // =========================================================================
    // 4. CẤU HÌNH XÚC XẮC & NÚT ĐIỀU KHIỂN
    // =========================================================================

    /// <summary>
    /// Duyệt qua toàn bộ các ô xúc xắc trên khay và vẽ lại hình ảnh, màu sắc, trạng thái chọn/đã dùng
    /// thông qua <see cref="CombatDiceSlotView"/>.
    /// </summary>
    public void RefreshDiceSlotVisuals()
    {
        for (int i = 0; i < diceSlots.Count; i++)
        {
            GameObject slotObj = diceSlots[i];
            if (slotObj == null) continue;

            // Lấy dữ liệu mặt xúc xắc và trạng thái tương tác hiện tại tại vị trí i trong khay
            DiceFaceData face = tray.FaceAt(i);
            bool used = tray.IsUsed(i);
            bool selected = tray.IsSelected(i);

            // Ủy quyền render chi tiết từng thẻ xúc xắc cho lớp View chuyên trách
            CombatDiceSlotView.Render(slotObj, face, GetSkillSprite(face), slotBaseColors[i], selected, used);
        }
    }

    /// <summary>
    /// Trả về biểu tượng (<see cref="Sprite"/>) đại diện cho một mặt xúc xắc,
    /// ưu tiên icon riêng của mặt và fallback theo loại kỹ năng (<see cref="DiceSkillKind"/>).
    /// </summary>
    /// <param name="face">Dữ liệu mặt xúc xắc cần lấy icon.</param>
    /// <returns>Sprite icon tương ứng, hoặc <c>null</c> nếu <paramref name="face"/> là null.</returns>
    private Sprite GetSkillSprite(DiceFaceData face)
    {
        if (face == null) return null;
        // Ưu tiên sử dụng icon được gán trực tiếp trong dữ liệu mặt xúc xắc
        if (face.icon != null) return face.icon;

        // Nếu không có icon riêng, ánh xạ loại kỹ năng sang bộ sprite mặc định (có fallback an toàn)
        switch (face.GetResolvedSkillKind())
        {
            case DiceSkillKind.Strike:
            case DiceSkillKind.HeavySlash:
            case DiceSkillKind.Vampiric:
                return diceFaceAttackSprite;
            case DiceSkillKind.Block:
            case DiceSkillKind.IronWall:
                return diceFaceShieldSprite;
            case DiceSkillKind.PoisonSting:
                return diceFacePoisonSprite != null ? diceFacePoisonSprite : diceFaceAttackSprite;
            case DiceSkillKind.Regenerate:
            case DiceSkillKind.Purify:
                return diceFaceHealSprite != null ? diceFaceHealSprite : diceFaceShieldSprite;
            case DiceSkillKind.ShockStun:
                return diceFaceLightningSprite != null ? diceFaceLightningSprite : diceFaceAttackSprite;
            case DiceSkillKind.Ignite:
                return diceFaceFireSprite != null ? diceFaceFireSprite : diceFaceAttackSprite;
            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
            case DiceSkillKind.Overcharge:
                return diceFaceEnergySprite != null ? diceFaceEnergySprite : diceFaceShieldSprite;
            case DiceSkillKind.Blank:
                return diceFaceBlankSprite != null ? diceFaceBlankSprite : diceFaceShieldSprite;
            default:
                return diceFaceAttackSprite;
        }
    }

    /// <summary>
    /// Hiển thị thông tin chi tiết (tooltip) của mặt xúc xắc tại chỉ số ô chỉ định lên thanh banner tooltip,
    /// kèm mô tả hành động/hoạt ảnh tương ứng.
    /// </summary>
    /// <param name="slotIndex">Chỉ số ô xúc xắc trong khay (bắt đầu từ 0).</param>
    public void ShowDiceTooltip(int slotIndex)
    {
        if (tooltipLabel == null) return;
        // Nếu chỉ số không hợp lệ hoặc ô trống thì đưa tooltip về trạng thái mặc định (ẩn)
        if (slotIndex < 0 || tray.FaceAt(slotIndex) == null)
        {
            SetDefaultHintText();
            return;
        }

        // Lấy thông tin mặt xúc xắc, gộp dòng mô tả và nối thêm mô tả hành động hoạt ảnh
        DiceFaceData face = tray.FaceAt(slotIndex);
        string actionVerb = GetActionAnimationDescription(face.GetResolvedSkillKind());
        string flatTooltip = face.GetTooltipText().Replace("\n", " — ");
        SetTooltipMessage($"{flatTooltip}   |   <i>{actionVerb}</i>");
    }

    /// <summary>
    /// Trả về câu mô tả ngắn bằng tiếng Việt cho hành động/hoạt ảnh tương ứng với từng loại kỹ năng xúc xắc.
    /// </summary>
    /// <param name="kind">Loại kỹ năng của mặt xúc xắc.</param>
    /// <returns>Chuỗi mô tả hành động sẽ thực hiện khi kích hoạt mặt xúc xắc.</returns>
    private string GetActionAnimationDescription(DiceSkillKind kind)
    {
        switch (kind)
        {
            case DiceSkillKind.Strike: return "Hành động: Lao tới chém kiếm";
            case DiceSkillKind.HeavySlash: return "Hành động: Trọng kích chém chữ X";
            case DiceSkillKind.Vampiric: return "Hành động: Chém huyết kiếm & Hấp thụ";
            case DiceSkillKind.Block: return "Hành động: Dậm chân dựng khiên chắn";
            case DiceSkillKind.IronWall: return "Hành động: Thế thủ Kim Cang Bất Khuất";
            case DiceSkillKind.Regenerate: return "Hành động: Gồng tụ khí hồi máu";
            case DiceSkillKind.Purify: return "Hành động: Gồng thanh tẩy độc tố";
            case DiceSkillKind.PoisonSting: return "Hành động: Đâm mũi kiếm kịch độc";
            case DiceSkillKind.ShockStun: return "Hành động: Giáng sấm sét gây choáng";
            case DiceSkillKind.Ignite: return "Hành động: Chém bốc lửa & Thiêu đốt";
            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
            case DiceSkillKind.Overcharge: return "Hành động: Tụ khí nạp Năng lượng kỹ năng";
            default: return "Hành động: Trượt đà";
        }
    }

    /// <summary>
    /// Ẩn thanh tooltip bằng cách đặt lại nội dung về chuỗi rỗng mặc định.
    /// </summary>
    public void HideTooltip()
    {
        SetDefaultHintText();
    }

    /// <summary>
    /// Hiển thị một thông điệp tùy chỉnh lên thanh banner tooltip (dùng cho kỹ năng nhân vật hoặc thông báo chiến thuật).
    /// </summary>
    /// <param name="message">Nội dung văn bản (hỗ trợ Rich Text) cần hiển thị.</param>
    public void ShowCustomBannerTooltip(string message)
    {
        SetTooltipMessage(message);
    }

    /// <summary>
    /// Đặt nội dung gợi ý mặc định (chuỗi rỗng) cho thanh tooltip, khiến panel tự động ẩn đi.
    /// </summary>
    private void SetDefaultHintText()
    {
        SetTooltipMessage(string.Empty);
    }

    /// <summary>
    /// Cập nhật văn bản của <c>tooltipLabel</c> và tự động bật/tắt <c>tooltipPanel</c>
    /// tùy thuộc vào việc thông điệp có nội dung hay rỗng.
    /// </summary>
    /// <param name="message">Chuỗi văn bản cần gán cho tooltip.</param>
    private void SetTooltipMessage(string message)
    {
        if (tooltipLabel != null)
        {
            tooltipLabel.text = message ?? string.Empty;
        }
        if (tooltipPanel != null)
        {
            // Chỉ bật panel khi thông điệp không rỗng hoặc không chỉ gồm khoảng trắng
            bool shouldShow = !string.IsNullOrWhiteSpace(message);
            if (tooltipPanel.activeSelf != shouldShow)
            {
                tooltipPanel.SetActive(shouldShow);
            }
        }
    }

    /// <summary>
    /// Cập nhật giao diện Ý định của Quái Vật (mô tả đòn sắp ra, trạng thái Choáng, màu viền cảnh báo)
    /// đồng thời làm mới huy hiệu Ải / Hiệp / Pha chiến đấu trên thanh đỉnh (<c>turnBadgeLabel</c>).
    /// </summary>
    private void UpdateEnemyIntentUI()
    {
        // Lấy các chỉ số ảnh hưởng đến sát thương dự kiến của quái vật để hiển thị chính xác
        int bonusAtk = enemyEntity != null ? enemyEntity.BonusAttack : 0;
        bool isWeakened = enemyEntity != null && enemyEntity.WeakStacks > 0;
        int playerPoison = playerEntity != null ? playerEntity.PoisonStacks : -1;
        string desc = currentEnemyIntent.GetDisplayDescription(bonusAtk, isWeakened, playerPoison);

        if (enemyIntentLabel != null)
        {
            // Nếu quái vật đang bị Choáng thì hiển thị cảnh báo mất lượt thay vì ý định thông thường
            if (enemyEntity != null && enemyEntity.StunStacks > 0)
            {
                SetTMPText(enemyIntentLabel, "ĐANG BỊ CHOÁNG — Mất lượt hành động kế tiếp!");
            }
            else
            {
                SetTMPText(enemyIntentLabel, $"Ý ĐỊNH ĐỊCH:  {desc}");
            }
        }

        // Đổi màu viền khung Intent theo loại hành động sắp tới của Quái Vật
        if (enemyIntentOutline != null)
        {
            switch (currentEnemyIntent.intentType)
            {
                case EnemyIntentType.Defend:
                    enemyIntentOutline.effectColor = new Color(0.3f, 0.8f, 1f, 0.9f);
                    break;
                case EnemyIntentType.AttackAndPoison:
                    enemyIntentOutline.effectColor = new Color(0.75f, 0.35f, 1f, 0.9f);
                    break;
                case EnemyIntentType.DetonatePoison:
                    enemyIntentOutline.effectColor = new Color(0.92f, 0.2f, 0.95f, 1f); // Tím đậm cảnh báo Tuyệt Kỹ Nổ Độc
                    break;
                case EnemyIntentType.ChargeBuffAttack:
                    enemyIntentOutline.effectColor = new Color(1f, 0.6f, 0.15f, 0.95f);
                    break;
                default:
                    enemyIntentOutline.effectColor = new Color(0.95f, 0.3f, 0.25f, 0.9f);
                    break;
            }
        }

        // Cập nhật huy hiệu thông tin Ải, Hiệp và Pha hiện tại ở thanh tiêu đề trên cùng
        if (turnBadgeLabel != null)
        {
            int totalStages = GameManager.Instance != null ? GameManager.Instance.GetTotalStages() : 3;
            string phaseText = GetPhaseDisplayName(currentPhase);
            turnBadgeLabel.text = $"ẢI {currentStage}/{totalStages}   -   HIỆP {currentRound}   -   {phaseText}";
        }
    }

    /// <summary>
    /// Chuyển đổi giá trị enum <see cref="CombatPhase"/> sang chuỗi tên hiển thị tiếng Việt có tô màu Rich Text.
    /// </summary>
    /// <param name="phase">Pha chiến đấu hiện tại.</param>
    /// <returns>Chuỗi mô tả pha chiến đấu đã định dạng màu.</returns>
    private string GetPhaseDisplayName(CombatPhase phase)
    {
        switch (phase)
        {
            case CombatPhase.PlayerRoll: return "<color=#93c5fd>ĐANG GIEO XÚC XẮC</color>";
            case CombatPhase.PlayerAction: return "<color=#fde047>LƯỢT HIỆP SĨ</color>";
            case CombatPhase.EnemyExecution: return "<color=#fca5a5>QUÁI VẬT HÀNH ĐỘNG</color>";
            case CombatPhase.RoundEnd: return "<color=#d8b4fe>KẾT THÚC HIỆP</color>";
            case CombatPhase.CombatOver: return "<color=#86efac>KẾT THÚC TRẬN</color>";
            default: return "KHỞI ĐẦU HIỆP";
        }
    }

    /// <summary>
    /// Cập nhật trạng thái tương tác (<c>interactable</c>) và nhãn chữ của các nút điều khiển chính
    /// (Gieo lại, Kết thúc lượt, Hoàn tác Undo) và thanh kỹ năng nhân vật.
    /// </summary>
    private void UpdateControlButtonsUI()
    {
        // Cập nhật nút Gieo lại (chỉ bấm được trong lượt người chơi khi không chạy hoạt ảnh và còn lượt gieo)
        if (rerollButton != null)
        {
            rerollButton.interactable = !isAnimating && currentPhase == CombatPhase.PlayerAction && rerollsLeft > 0;
            UpdateButtonCaption(rerollButton, $"GIEO LẠI ({rerollsLeft})");
        }

        // Cập nhật nút Kết thúc lượt (hiển thị số mặt đang chọn nếu có để báo hiệu sẽ dùng trước khi qua lượt)
        if (endTurnButton != null)
        {
            endTurnButton.interactable = !isAnimating && currentPhase == CombatPhase.PlayerAction;
            string endCaption = tray.Selected.Count > 0
                ? $"DÙNG ({tray.Selected.Count}) & KẾT THÚC LƯỢT"
                : "KẾT THÚC LƯỢT (END TURN)";
            UpdateButtonCaption(endTurnButton, endCaption);
        }

        // Cập nhật nút Hoàn tác (Undo) dựa trên số lệnh có thể hoàn tác trong commandManager
        if (undoButton != null)
        {
            int undoCount = commandManager != null ? commandManager.UndoCount : 0;
            bool canUndo = !isAnimating &&
                           currentPhase == CombatPhase.PlayerAction &&
                           undoCount > 0;
            undoButton.interactable = canUndo;
            UpdateButtonCaption(undoButton, $"UNDO ({undoCount}) [Z]");
        }

        // Đồng bộ lại trạng thái 2 nút kỹ năng nhân vật
        UpdateCharacterSkillsUI();
    }

    /// <summary>
    /// Yêu cầu <see cref="CharacterSkillBarUI"/> làm mới trạng thái hiển thị của thanh kỹ năng nhân vật.
    /// </summary>
    private void UpdateCharacterSkillsUI()
    {
        if (characterSkillBarUI != null)
        {
            characterSkillBarUI.RefreshSkillBarState();
        }
    }

    /// <summary>
    /// Cập nhật văn bản nhãn con (<see cref="TMP_Text"/>) bên trong một nút bấm (<see cref="Button"/>).
    /// </summary>
    /// <param name="btn">Nút bấm cần đổi chữ.</param>
    /// <param name="text">Nội dung chữ mới.</param>
    private void UpdateButtonCaption(Button btn, string text)
    {
        if (btn == null) return;
        TMP_Text txt = btn.GetComponentInChildren<TMP_Text>();
        if (txt != null) txt.text = text;
    }

    // =========================================================================
    // 8. HIỆU ỨNG THANH MÁU, CHỮ NỔI (FLOATING TEXT) & XỬ LÝ THẮNG / THUA
    // =========================================================================

    /// <summary>
    /// Bắt đầu hiệu ứng chuyển động mượt thanh máu (<paramref name="fill"/>) tới tỷ lệ <c>current / max</c>,
    /// tự động dừng Coroutine cũ nếu thanh máu đó đang chạy dở.
    /// </summary>
    /// <param name="fill">Thành phần Image đại diện cho phần ruột thanh máu.</param>
    /// <param name="current">Lượng máu hiện tại.</param>
    /// <param name="max">Lượng máu tối đa.</param>
    private void UpdateHPBar(Image fill, int current, int max)
    {
        if (fill == null || max <= 0) return;

        // Tính tỷ lệ phần trăm mục tiêu nằm trong đoạn [0, 1]
        float targetPct = Mathf.Clamp01((float)current / max);

        // Nếu thanh máu này đang có Coroutine lerp chạy trước đó thì hủy để tránh xung đột
        if (hpLerpCoroutines.TryGetValue(fill, out Coroutine running) && running != null)
        {
            StopCoroutine(running);
        }

        // Khởi chạy Coroutine nội suy mượt mới và lưu tham chiếu vào từ điển quản lý
        hpLerpCoroutines[fill] = StartCoroutine(SmoothLerpHP(fill, targetPct));
    }

    /// <summary>
    /// Coroutine nội suy mượt thuộc tính <c>anchorMax.x</c> của thanh máu theo đường cong SmoothStep trong 0.32 giây.
    /// </summary>
    /// <param name="fill">Thành phần Image của thanh máu cần nội suy.</param>
    /// <param name="targetPct">Tỷ lệ phần trăm máu đích (0.0 đến 1.0).</param>
    /// <returns>Bộ lặp <see cref="IEnumerator"/> phục vụ chạy Coroutine của Unity.</returns>
    private IEnumerator SmoothLerpHP(Image fill, float targetPct)
    {
        RectTransform rt = fill.transform as RectTransform;
        if (rt == null) yield break;

        float startPct = rt.anchorMax.x; // Tỷ lệ máu ban đầu trước khi nội suy
        float elapsed = 0f; // Thời gian đã trôi qua
        float duration = 0.32f; // Tổng thời lượng hoạt ảnh tụt/hồi máu

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // Áp dụng hàm SmoothStep (3t^2 - 2t^3) giúp chuyển động êm ái ở hai đầu
            t = t * t * (3f - 2f * t);
            rt.anchorMax = new Vector2(Mathf.Lerp(startPct, targetPct, t), rt.anchorMax.y);
            rt.sizeDelta = new Vector2(0f, rt.sizeDelta.y);
            yield return null;
        }

        // Chốt chính xác giá trị đích và dọn tham chiếu khỏi từ điển
        rt.anchorMax = new Vector2(targetPct, rt.anchorMax.y);
        hpLerpCoroutines.Remove(fill);
    }

    /// <summary>
    /// Tạo hiệu ứng chữ nổi hiển thị lượng sát thương bay lên phía trên thực thể bị đánh trúng.
    /// </summary>
    /// <param name="parent">Transform cha (vùng nhân vật/quái vật) chứa chữ nổi.</param>
    /// <param name="damage">Giá trị sát thương cần hiển thị.</param>
    /// <param name="isPierce"><c>true</c> nếu là sát thương xuyên giáp/đặc biệt.</param>
    private void SpawnFloatingText(Transform parent, int damage, bool isPierce)
    {
        if (parent == null) return;

        // Khởi tạo đối tượng TextMeshPro hiển thị số sát thương với độ lệch ngang ngẫu nhiên nhẹ
        TextMeshProUGUI tmp = UIBuilder.CreateTMP(
            parent,
            "FloatingText",
            "-" + damage,
            44f,
            new Color(0.98f, 0.25f, 0.25f),
            TextAlignmentOptions.Center);
        tmp.rectTransform.anchoredPosition = new Vector2(Random.Range(-25f, 25f), 65f);

        // Gắn component FloatingText để tự động bay lên, mờ dần và tự hủy
        FloatingText ft = tmp.gameObject.AddComponent<FloatingText>();
        ft.floatSpeed = 85f;
        ft.fadeDuration = 0.85f;
        ft.Setup(damage, isPierce);
    }

    /// <summary>
    /// Tạo hiệu ứng chữ nổi với nội dung và màu sắc tùy chỉnh (ví dụ: hồi máu, tăng giáp, trúng độc, choáng).
    /// </summary>
    /// <param name="parent">Transform cha nơi chữ nổi xuất hiện.</param>
    /// <param name="message">Thông điệp cần hiển thị.</param>
    /// <param name="color">Màu chữ hiển thị.</param>
    private void SpawnCustomFloatingText(Transform parent, string message, Color color)
    {
        if (parent == null) return;

        // Tạo nhãn văn bản nổi kích thước rộng hơn để chứa thông điệp chữ
        TextMeshProUGUI tmp = UIBuilder.CreateTMP(
            parent,
            "CustomFloatingText",
            message,
            28f,
            color,
            TextAlignmentOptions.Center);
        tmp.rectTransform.anchoredPosition = new Vector2(Random.Range(-20f, 20f), 95f);
        tmp.rectTransform.sizeDelta = new Vector2(360f, 52f);

        // Cấu hình tốc độ bay và thời gian mờ dần rồi khởi chạy hiệu ứng tùy chỉnh
        FloatingText ft = tmp.gameObject.AddComponent<FloatingText>();
        ft.floatSpeed = 68f;
        ft.fadeDuration = 0.95f;
        ft.SetupCustom(message, color);
    }

    /// <summary>
    /// Cập nhật nhãn văn bản hiển thị chỉ số máu dạng <c>"current / max HP"</c>.
    /// </summary>
    /// <param name="label">Component nhãn (thường là <see cref="TMP_Text"/>) cần cập nhật.</param>
    /// <param name="current">Máu hiện tại.</param>
    /// <param name="max">Máu tối đa.</param>
    private void UpdateHPLabel(Component label, int current, int max)
    {
        if (label == null) return;
        SetTMPText(label, $"{current} / {max} HP");
    }

    /// <summary>
    /// Hàm tiện ích tĩnh gán chuỗi văn bản một cách an toàn nếu <paramref name="tmpComp"/> là kiểu <see cref="TMP_Text"/>.
    /// </summary>
    /// <param name="tmpComp">Component cần gán văn bản.</param>
    /// <param name="value">Chuỗi văn bản mới.</param>
    private static void SetTMPText(Component tmpComp, string value)
    {
        if (tmpComp is TMP_Text tmp)
        {
            tmp.text = value;
        }
    }
}
