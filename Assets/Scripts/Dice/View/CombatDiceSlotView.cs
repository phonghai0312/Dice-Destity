using TMPro; // Cung cấp TextMeshProUGUI để hiển thị tên mặt xúc xắc và giá trị chỉ số
using UnityEngine; // Cung cấp GameObject, Sprite, Color, Vector3, Transform của Unity
using UnityEngine.UI; // Cung cấp Image, Outline để cập nhật màu sắc và viền cho ô xúc xắc

/// <summary>
/// Lớp tĩnh nội bộ chuyên chịu trách nhiệm cập nhật giao diện (UI) cho một ô xúc xắc
/// trong màn hình chiến đấu (Combat), bao gồm độ mờ, tỉ lệ phóng to khi chọn, tên, biểu tượng và màu viền.
/// </summary>
internal static class CombatDiceSlotView
{
    /// <summary>
    /// Cập nhật toàn bộ trạng thái hiển thị của một ô xúc xắc trong Combat.
    /// </summary>
    /// <param name="slotObj">GameObject đại diện cho ô xúc xắc trên UI.</param>
    /// <param name="face">Dữ liệu mặt xúc xắc đang tung ra ở ô này (có thể null).</param>
    /// <param name="sprite">Hình ảnh biểu tượng của kỹ năng tương ứng.</param>
    /// <param name="baseColor">Màu nền cơ bản dùng khi không có mặt xúc xắc hoặc làm màu dự phòng.</param>
    /// <param name="selected">True nếu người chơi đang chọn ô xúc xắc này.</param>
    /// <param name="used">True nếu ô xúc xắc này đã được sử dụng trong lượt.</param>
    public static void Render(GameObject slotObj, DiceFaceData face, Sprite sprite, Color baseColor, bool selected, bool used)
    {
        if (slotObj == null) return;

        // Đảm bảo ô có CanvasGroup để điều chỉnh độ mờ (alpha) khi đã dùng mà vẫn cho phép raycast
        CanvasGroup cg = slotObj.GetComponent<CanvasGroup>();
        if (cg == null) cg = slotObj.AddComponent<CanvasGroup>();
        cg.alpha = used ? 0.32f : 1f;
        cg.blocksRaycasts = true;

        // Phóng to nhẹ ô xúc xắc khi đang được chọn và chưa dùng để tạo phản hồi trực quan
        slotObj.transform.localScale = selected && !used
            ? new Vector3(1.07f, 1.07f, 1f)
            : Vector3.one;

        // Cập nhật tên mặt, thẻ mục tiêu (Địch / Hiệp Sĩ hoặc ĐÃ DÙNG), giá trị số và icon
        if (face != null)
        {
            string valDisplay = GetFaceValueSymbol(face);
            string targetTag = face.TargetsEnemy() ? "<size=11><color=#fca5a5>Địch</color></size>" : "<size=11><color=#86efac>Hiệp Sĩ</color></size>";
            string titleDisplay = used
                ? $"{face.faceName}\n<size=11><color=#94a3b8>(ĐÃ DÙNG)</color></size>"
                : $"{face.faceName}\n{targetTag}";
            SetText(slotObj, titleDisplay, valDisplay);
            SetIcon(slotObj, sprite);
        }

        // Cập nhật màu nền Image theo thứ tự ưu tiên: Đã dùng -> Đang chọn -> Màu kỹ năng -> Màu cơ bản
        Image img = slotObj.GetComponent<Image>();
        if (img != null)
        {
            if (used)
            {
                img.color = new Color(0.18f, 0.18f, 0.22f, 0.65f);
            }
            else if (selected)
            {
                // Pha trộn màu kỹ năng với màu trắng để làm sáng ô đang được chọn
                img.color = face != null ? Color.Lerp(GetSkillTintColor(face.GetResolvedSkillKind(), baseColor), Color.white, 0.45f) : new Color(0.86f, 0.64f, 0.14f, 0.98f);
            }
            else if (face != null)
            {
                img.color = GetSkillTintColor(face.GetResolvedSkillKind(), baseColor);
            }
            else
            {
                img.color = baseColor;
            }
        }

        // Cập nhật màu viền Outline tương ứng với trạng thái (Đã dùng / Đang chọn / Theo kỹ năng / Mặc định)
        Outline outline = slotObj.GetComponent<Outline>();
        if (outline != null)
        {
            if (used)
            {
                outline.effectColor = new Color(0.28f, 0.28f, 0.32f, 0.4f);
            }
            else if (selected)
            {
                outline.effectColor = new Color(1f, 0.88f, 0.35f, 1f);
            }
            else if (face != null)
            {
                outline.effectColor = GetSkillOutlineColor(face.GetResolvedSkillKind());
            }
            else
            {
                outline.effectColor = new Color(0.55f, 0.45f, 0.22f, 0.65f);
            }
        }
    }

    /// <summary>
    /// Chuyển đổi giá trị chỉ số V của mặt xúc xắc thành chuỗi ký hiệu hiển thị ngắn gọn trên ô xúc xắc.
    /// </summary>
    /// <param name="face">Dữ liệu mặt xúc xắc cần lấy ký hiệu giá trị.</param>
    /// <returns>Chuỗi giá trị (ví dụ: "5", "+2", "0" hoặc "✕" cho mặt trống).</returns>
    private static string GetFaceValueSymbol(DiceFaceData face)
    {
        if (face == null) return "0";

        // Xử lý cách hiển thị giá trị theo từng nhóm kỹ năng (Năng lượng có dấu '+', Blank hiện '✕', Purify hiện '0')
        switch (face.GetResolvedSkillKind())
        {
            case DiceSkillKind.Strike:
            case DiceSkillKind.HeavySlash:
                return face.valueV.ToString();
            case DiceSkillKind.Vampiric:
                return face.valueV.ToString();
            case DiceSkillKind.Block:
            case DiceSkillKind.IronWall:
                return face.valueV.ToString();
            case DiceSkillKind.Regenerate:
                return face.valueV.ToString();
            case DiceSkillKind.Purify:
                return "0";
            case DiceSkillKind.PoisonSting:
                return face.valueV.ToString();
            case DiceSkillKind.ShockStun:
                return face.valueV.ToString();
            case DiceSkillKind.Ignite:
                return face.valueV.ToString();
            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
            case DiceSkillKind.Overcharge:
                return $"+{face.valueV}";
            case DiceSkillKind.Blank:
                return "✕";
            default:
                return face.valueV.ToString();
        }
    }

    /// <summary>
    /// Lấy màu viền của kỹ năng bằng cách ủy quyền sang <see cref="DiceFaceVisualStyle"/>.
    /// </summary>
    /// <param name="kind">Loại kỹ năng của mặt xúc xắc.</param>
    /// <returns>Màu viền <see cref="Color"/> tương ứng.</returns>
    private static Color GetSkillOutlineColor(DiceSkillKind kind) => DiceFaceVisualStyle.GetSkillOutlineColor(kind);

    /// <summary>
    /// Lấy màu nền của kỹ năng bằng cách ủy quyền sang <see cref="DiceFaceVisualStyle"/>.
    /// </summary>
    /// <param name="kind">Loại kỹ năng của mặt xúc xắc.</param>
    /// <param name="fallback">Màu mặc định dự phòng.</param>
    /// <returns>Màu nền <see cref="Color"/> tương ứng.</returns>
    private static Color GetSkillTintColor(DiceSkillKind kind, Color fallback) => DiceFaceVisualStyle.GetSkillTintColor(kind, fallback);

    /// <summary>
    /// Tìm đối tượng con hiển thị biểu tượng ("DiceIcon" hoặc "Icon") trong ô xúc xắc và gán sprite mới.
    /// </summary>
    /// <param name="slot">GameObject ô xúc xắc chứa đối tượng con icon.</param>
    /// <param name="sprite">Sprite biểu tượng cần gán.</param>
    private static void SetIcon(GameObject slot, Sprite sprite)
    {
        if (sprite == null) return;
        // Tìm ưu tiên tên "DiceIcon", nếu không có thì fallback sang "Icon"
        Transform icon = slot.transform.Find("DiceIcon") ?? slot.transform.Find("Icon");
        if (icon != null && icon.TryGetComponent<Image>(out var image)) image.sprite = sprite;
    }

    /// <summary>
    /// Cập nhật văn bản tiêu đề (tên mặt xúc xắc) và văn bản giá trị chỉ số cho ô xúc xắc.
    /// </summary>
    /// <param name="slot">GameObject ô xúc xắc cần cập nhật text.</param>
    /// <param name="title">Nội dung tên mặt xúc xắc (hỗ trợ RichText).</param>
    /// <param name="value">Nội dung giá trị chỉ số hiển thị trên ô.</param>
    public static void SetText(GameObject slot, string title, string value)
    {
        if (slot == null) return;
        // Tìm các node con chứa TextMeshProUGUI cho tên ("DiceName"/"Name") và giá trị ("DiceVal"/"Val")
        Transform name = slot.transform.Find("DiceName") ?? slot.transform.Find("Name");
        Transform number = slot.transform.Find("DiceVal") ?? slot.transform.Find("Val");
        if (name != null && name.TryGetComponent<TextMeshProUGUI>(out var label)) label.text = title;
        if (number != null && number.TryGetComponent<TextMeshProUGUI>(out var amount)) amount.text = value;
    }
}
