using UnityEngine; // Cung cấp kiểu Sprite của Unity

/// <summary>
/// Lớp tĩnh nội bộ cung cấp lối tắt truy cập nhanh các Sprite hiệu ứng sinh thủ tục (procedural)
/// dùng chung cho hệ thống hoạt ảnh và VFX của nhân vật trong chiến đấu.
/// </summary>
internal static class CharacterEffectSprites
{
    /// <summary>
    /// Sprite ô vuông màu trắng cơ bản (dùng làm nền dự phòng cho hiệu ứng VFX).
    /// </summary>
    internal static Sprite cachedWhiteSprite => ProceduralUISprites.GetWhiteSprite();

    /// <summary>
    /// Sprite hình tròn viền mềm (dùng cho hào quang hồi máu, quầng sáng năng lượng).
    /// </summary>
    internal static Sprite cachedCircleSprite => ProceduralUISprites.GetSoftCircleSprite();

    /// <summary>
    /// Sprite vòng tròn rỗng (dùng cho sóng xung kích, vòng hào quang, vòng khiên).
    /// </summary>
    internal static Sprite cachedRingSprite => ProceduralUISprites.GetRingSprite();

    /// <summary>
    /// Sprite vệt chém hình lưỡi liềm (dùng cho hiệu ứng chém kiếm, tia sét, lõi độc).
    /// </summary>
    internal static Sprite cachedSlashSprite => ProceduralUISprites.GetSlashSprite();

    /// <summary>
    /// Sprite biểu tượng lá chắn (dùng cho hiệu ứng phòng thủ Block / Iron Wall).
    /// </summary>
    internal static Sprite cachedShieldSprite => ProceduralUISprites.GetShieldSprite();

    /// <summary>
    /// Đảm bảo toàn bộ các Sprite sinh thủ tục đã được khởi tạo và lưu vào bộ nhớ đệm (warm-up)
    /// ngay từ đầu để tránh giật khung hình khi hiệu ứng xuất hiện lần đầu.
    /// </summary>
    internal static void EnsureProceduralSprites()
    {
        // Gọi đọc từng property để kích hoạt khởi tạo lazy cache bên trong ProceduralUISprites
        _ = cachedWhiteSprite;
        _ = cachedCircleSprite;
        _ = cachedRingSprite;
        _ = cachedSlashSprite;
        _ = cachedShieldSprite;
    }
}
