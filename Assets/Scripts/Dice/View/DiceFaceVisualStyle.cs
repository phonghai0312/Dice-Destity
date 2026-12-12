using UnityEngine; // Cung cấp kiểu dữ liệu Color và các tiện ích lõi của Unity Engine

/// <summary>
/// Lớp tĩnh tập trung định nghĩa toàn bộ phong cách hiển thị trực quan (màu sắc, nhãn văn bản, mô tả chỉ số)
/// cho các mặt xúc xắc, dùng chung giữa Combat, Lò Rèn (Forge) và Từ Điển Xúc Xắc (Codex).
/// </summary>
public static class DiceFaceVisualStyle
{
    /// <summary>
    /// Trả về màu sắc đại diện cho từng bậc độ hiếm của mặt xúc xắc (dùng cho viền thẻ, nhãn độ hiếm).
    /// </summary>
    /// <param name="rarity">Bậc độ hiếm của mặt xúc xắc (Common, Rare, Epic).</param>
    /// <returns>Màu <see cref="Color"/> tương ứng với bậc độ hiếm.</returns>
    public static Color GetRarityColor(DiceFaceRarity rarity)
    {
        // Phân nhánh theo độ hiếm: Sử Thi (tím), Hiếm (xanh lam), Thường (xám sáng)
        switch (rarity)
        {
            case DiceFaceRarity.Epic: return new Color(0.85f, 0.45f, 1f, 1f);
            case DiceFaceRarity.Rare: return new Color(0.35f, 0.78f, 1f, 1f);
            default:                  return new Color(0.75f, 0.80f, 0.85f, 0.9f);
        }
    }

    /// <summary>
    /// Trả về nhãn tiếng Việt in hoa biểu thị bậc độ hiếm của mặt xúc xắc.
    /// </summary>
    /// <param name="rarity">Bậc độ hiếm của mặt xúc xắc.</param>
    /// <returns>Chuỗi nhãn độ hiếm ("SỬ THI", "HIẾM" hoặc "THƯỜNG").</returns>
    public static string GetRarityLabel(DiceFaceRarity rarity)
    {
        // Chuyển enum độ hiếm sang chuỗi hiển thị ngắn gọn trên thẻ
        switch (rarity)
        {
            case DiceFaceRarity.Epic: return "SỬ THI";
            case DiceFaceRarity.Rare: return "HIẾM";
            default:                  return "THƯỜNG";
        }
    }

    /// <summary>
    /// Trả về thẻ độ hiếm có kèm mã màu RichText của TextMeshPro để hiển thị trong tiêu đề hoặc mô tả.
    /// </summary>
    /// <param name="rarity">Bậc độ hiếm của mặt xúc xắc.</param>
    /// <returns>Chuỗi RichText có thẻ màu bọc nhãn độ hiếm (ví dụ: [SỬ THI]).</returns>
    public static string GetRarityColoredTag(DiceFaceRarity rarity)
    {
        // Gắn mã màu hex RichText tương ứng với từng cấp độ hiếm
        switch (rarity)
        {
            case DiceFaceRarity.Epic: return "<color=#d8b4fe>[SỬ THI]</color>";
            case DiceFaceRarity.Rare: return "<color=#60a5fa>[HIẾM]</color>";
            default:                  return "<color=#94a3b8>[THƯỜNG]</color>";
        }
    }

    /// <summary>
    /// Trả về màu sắc đặc trưng theo nhóm loại mặt xúc xắc (Tấn Công, Phòng Thủ, Hồi Phục, Năng Lượng, Hiệu Ứng).
    /// </summary>
    /// <param name="type">Loại nhóm mặt xúc xắc.</param>
    /// <returns>Màu <see cref="Color"/> dùng để tô icon và chỉ số của nhóm mặt đó.</returns>
    public static Color GetFaceTypeColor(DiceFaceType type)
    {
        // Ánh xạ từng nhóm kỹ năng sang gam màu nhận diện nhanh
        switch (type)
        {
            case DiceFaceType.Attack: return new Color(0.96f, 0.32f, 0.32f, 1f);
            case DiceFaceType.Defend: return new Color(0.35f, 0.65f, 1f, 1f);
            case DiceFaceType.Heal:   return new Color(0.35f, 0.95f, 0.55f, 1f);
            case DiceFaceType.Energy: return new Color(0.35f, 0.78f, 1f, 1f);
            case DiceFaceType.Status: return new Color(0.85f, 0.45f, 1f, 1f);
            default:                  return Color.white;
        }
    }

    /// <summary>
    /// Chuyển đổi enum loại mặt xúc xắc sang tên nhóm tiếng Việt dễ đọc.
    /// </summary>
    /// <param name="type">Loại nhóm mặt xúc xắc.</param>
    /// <returns>Tên nhóm mặt bằng tiếng Việt.</returns>
    public static string GetFaceTypeVietnamese(DiceFaceType type)
    {
        // Trả về tên tiếng Việt tương ứng với từng loại mặt xúc xắc
        switch (type)
        {
            case DiceFaceType.Attack: return "Tấn Công";
            case DiceFaceType.Defend: return "Phòng Thủ";
            case DiceFaceType.Heal:   return "Hồi Phục";
            case DiceFaceType.Energy: return "Năng Lượng";
            case DiceFaceType.Status: return "Hiệu Ứng";
            default:                  return "Đặc Biệt";
        }
    }

    /// <summary>
    /// Trả về màu viền (Outline) dành cho ô xúc xắc trong chiến đấu dựa trên kỹ năng cụ thể của mặt.
    /// </summary>
    /// <param name="kind">Loại kỹ năng cụ thể của mặt xúc xắc.</param>
    /// <returns>Màu viền <see cref="Color"/> tương ứng với kỹ năng.</returns>
    public static Color GetSkillOutlineColor(DiceSkillKind kind)
    {
        // Nhóm các kỹ năng có cùng thuộc tính để dùng chung màu viền nổi bật
        switch (kind)
        {
            case DiceSkillKind.Strike:
            case DiceSkillKind.HeavySlash:
            case DiceSkillKind.Vampiric:
                return new Color(0.95f, 0.28f, 0.32f, 0.95f);
            case DiceSkillKind.Block:
            case DiceSkillKind.IronWall:
                return new Color(0.68f, 0.75f, 0.88f, 0.95f);
            case DiceSkillKind.Regenerate:
            case DiceSkillKind.Purify:
                return new Color(0.28f, 0.95f, 0.45f, 0.95f);
            case DiceSkillKind.PoisonSting:
                return new Color(0.78f, 0.35f, 0.98f, 0.95f);
            case DiceSkillKind.ShockStun:
                return new Color(0.98f, 0.85f, 0.22f, 0.95f);
            case DiceSkillKind.Ignite:
                return new Color(1f, 0.55f, 0.15f, 0.95f);
            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
            case DiceSkillKind.Overcharge:
                return new Color(0.35f, 0.78f, 1f, 0.95f);
            default:
                return new Color(0.55f, 0.45f, 0.22f, 0.65f);
        }
    }

    /// <summary>
    /// Trả về màu nền (Tint) cho ô xúc xắc trong chiến đấu dựa trên kỹ năng của mặt.
    /// </summary>
    /// <param name="kind">Loại kỹ năng của mặt xúc xắc.</param>
    /// <param name="fallback">Màu mặc định trả về nếu kỹ năng không khớp nhánh nào.</param>
    /// <returns>Màu nền <see cref="Color"/> tương ứng với kỹ năng, hoặc <paramref name="fallback"/>.</returns>
    public static Color GetSkillTintColor(DiceSkillKind kind, Color fallback)
    {
        // Ánh xạ kỹ năng sang màu nền đặc trưng cho ô xúc xắc
        switch (kind)
        {
            case DiceSkillKind.Strike:
            case DiceSkillKind.HeavySlash:
            case DiceSkillKind.Vampiric:
                return new Color(0.70f, 0.14f, 0.16f, 0.96f);   // Đỏ - Tấn công
            case DiceSkillKind.Block:
            case DiceSkillKind.IronWall:
                return new Color(0.90f, 0.92f, 0.95f, 0.98f);   // Trắng - Giáp
            case DiceSkillKind.Regenerate:
            case DiceSkillKind.Purify:
                return new Color(0.12f, 0.58f, 0.26f, 0.96f);   // Xanh lá - Hồi máu
            case DiceSkillKind.PoisonSting:
                return new Color(0.54f, 0.18f, 0.74f, 0.96f);   // Tím - Độc
            case DiceSkillKind.ShockStun:
                return new Color(0.86f, 0.70f, 0.10f, 0.96f);   // Vàng - Choáng
            case DiceSkillKind.Ignite:
                return new Color(0.92f, 0.46f, 0.08f, 0.96f);   // Cam - Thiêu đốt
            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
            case DiceSkillKind.Overcharge:
                return new Color(0.12f, 0.46f, 0.88f, 0.96f);   // Xanh dương - Năng lượng
            case DiceSkillKind.Blank:
                return new Color(0.24f, 0.25f, 0.30f, 0.88f);   // Xám - Blank
            default:
                return fallback;
        }
    }

    /// <summary>
    /// Tạo chuỗi hiển thị chỉ số chính của mặt xúc xắc (ví dụ: "+5 Sát Thương", "+3 Giáp Ảo").
    /// </summary>
    /// <param name="face">Dữ liệu mặt xúc xắc cần lấy chuỗi chỉ số.</param>
    /// <returns>Chuỗi mô tả ngắn gọn chỉ số chính, hoặc chuỗi rỗng nếu <paramref name="face"/> là null.</returns>
    public static string GetStatDisplayString(DiceFaceData face)
    {
        // Tránh lỗi NullReference khi mặt chưa được gán dữ liệu
        if (face == null) return "";

        // Giải quyết loại kỹ năng thực tế của mặt rồi định dạng chuỗi chỉ số tương ứng
        switch (face.GetResolvedSkillKind())
        {
            case DiceSkillKind.Strike:
            case DiceSkillKind.HeavySlash:
            case DiceSkillKind.Vampiric:
                return $"+{face.valueV} Sát Thương";
            case DiceSkillKind.Block:
            case DiceSkillKind.IronWall:
                return $"+{face.valueV} Giáp Ảo";
            case DiceSkillKind.Regenerate:
                return $"+{face.valueV} Hồi Máu";
            case DiceSkillKind.Purify:
                return "Thanh Tẩy Hiệu Ứng";
            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
            case DiceSkillKind.Overcharge:
                return $"+{face.valueV} Năng Lượng";
            case DiceSkillKind.PoisonSting:
                return $"+{face.valueV} Độc Tố";
            case DiceSkillKind.Ignite:
                return $"+{face.valueV} Thiêu Đốt";
            case DiceSkillKind.ShockStun:
                return $"+{face.valueV} Choáng";
            case DiceSkillKind.Blank:
                return "Mặt Trống";
            default:
                return face.valueV > 0 ? $"+{face.valueV}" : "Mặt Trống";
        }
    }

    /// <summary>
    /// Trả về câu mô tả tác dụng chi tiết của kỹ năng xúc xắc dựa theo loại kỹ năng và giá trị V.
    /// </summary>
    /// <param name="kind">Loại kỹ năng của mặt xúc xắc.</param>
    /// <param name="val">Giá trị chỉ số V của mặt xúc xắc.</param>
    /// <returns>Chuỗi mô tả ngắn gọn tác dụng của kỹ năng để hiển thị trên thẻ Lò Rèn.</returns>
    public static string GetSkillDescription(DiceSkillKind kind, int val)
    {
        // Định dạng câu mô tả tác dụng tương ứng với từng kỹ năng chuẩn GDD
        switch (kind)
        {
            case DiceSkillKind.Strike:      return $"Gây {val} ST vật lý trực tiếp.";
            case DiceSkillKind.HeavySlash:  return $"Chém mạnh gây {val} ST.";
            case DiceSkillKind.Vampiric:    return $"Gây {val} ST và hồi 50% HP.";
            case DiceSkillKind.Block:       return $"Tạo {val} điểm Giáp ảo.";
            case DiceSkillKind.IronWall:    return $"Phòng thủ kiên cố: +{val} Giáp.";
            case DiceSkillKind.Regenerate:  return $"Hồi phục {val} HP lập tức.";
            case DiceSkillKind.Purify:      return "Xóa toàn bộ Độc, Thiêu Đốt, Suy Yếu.";
            case DiceSkillKind.ManaSpark:   return $"Tích lũy {val} Năng Lượng.";
            case DiceSkillKind.ArcaneSurge: return $"Bộc phá ma pháp: +{val} NL.";
            case DiceSkillKind.Overcharge:  return $"+{val} NL, +{val} ST đòn kế tiếp (tự mất 3 HP).";
            case DiceSkillKind.PoisonSting: return $"Gây 1 ST và gắn {val} tầng Độc.";
            case DiceSkillKind.Ignite:      return $"Gây {val} ST và gắn {val} tầng Thiêu Đốt.";
            case DiceSkillKind.ShockStun:   return $"Gây choáng và giảm sát thương địch.";
            case DiceSkillKind.Blank:       return "Ô trống chưa khắc kỹ năng.";
            default:                        return "Mặt xúc xắc chiến thuật.";
        }
    }
}