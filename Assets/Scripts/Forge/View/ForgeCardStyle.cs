using UnityEngine; // Cung cấp kiểu dữ liệu Color của Unity Engine

/// <summary>
/// Lớp tĩnh nội bộ làm cầu nối (facade) cho các file trong module Lò Rèn (Forge),
/// chuyển tiếp lời gọi lấy màu sắc, nhãn và mô tả thẻ mặt xúc xắc sang <see cref="DiceFaceVisualStyle"/>.
/// </summary>
internal static class ForgeCardStyle
{
    /// <summary>
    /// Lấy màu sắc đại diện cho bậc độ hiếm của mặt xúc xắc.
    /// </summary>
    /// <param name="rarity">Bậc độ hiếm của mặt xúc xắc.</param>
    /// <returns>Màu <see cref="Color"/> tương ứng với bậc độ hiếm.</returns>
    internal static Color GetRarityColor(DiceFaceRarity rarity) => DiceFaceVisualStyle.GetRarityColor(rarity);

    /// <summary>
    /// Lấy nhãn tiếng Việt in hoa của bậc độ hiếm mặt xúc xắc.
    /// </summary>
    /// <param name="rarity">Bậc độ hiếm của mặt xúc xắc.</param>
    /// <returns>Chuỗi nhãn độ hiếm.</returns>
    internal static string GetRarityLabel(DiceFaceRarity rarity) => DiceFaceVisualStyle.GetRarityLabel(rarity);

    /// <summary>
    /// Lấy màu sắc đặc trưng theo nhóm loại mặt xúc xắc.
    /// </summary>
    /// <param name="type">Loại nhóm mặt xúc xắc.</param>
    /// <returns>Màu <see cref="Color"/> đại diện cho nhóm loại mặt.</returns>
    internal static Color GetFaceTypeColor(DiceFaceType type) => DiceFaceVisualStyle.GetFaceTypeColor(type);

    /// <summary>
    /// Lấy chuỗi hiển thị chỉ số chính của mặt xúc xắc (ví dụ: "+5 Sát Thương").
    /// </summary>
    /// <param name="face">Dữ liệu mặt xúc xắc.</param>
    /// <returns>Chuỗi mô tả chỉ số chính.</returns>
    internal static string GetStatDisplayString(DiceFaceData face) => DiceFaceVisualStyle.GetStatDisplayString(face);

    /// <summary>
    /// Lấy câu mô tả tác dụng chi tiết của kỹ năng mặt xúc xắc.
    /// </summary>
    /// <param name="kind">Loại kỹ năng của mặt xúc xắc.</param>
    /// <param name="val">Giá trị chỉ số V của mặt.</param>
    /// <returns>Chuỗi mô tả tác dụng của kỹ năng.</returns>
    internal static string GetSkillDescription(DiceSkillKind kind, int val) => DiceFaceVisualStyle.GetSkillDescription(kind, val);
}