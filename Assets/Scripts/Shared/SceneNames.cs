/// <summary>
/// Lớp tĩnh lưu trữ tập trung toàn bộ tên các Scene trong game,
/// giúp tránh lỗi gõ sai chuỗi khi chuyển màn chơi và hỗ trợ kiểm tra loại Scene.
/// </summary>
public static class SceneNames
{
    /// <summary>Tên Scene màn hình chính (Menu chính), kiểu string.</summary>
    public const string MainMenu = "MainMenu";

    /// <summary>Tên Scene bản đồ chọn ải (Stage Map), kiểu string.</summary>
    public const string StageMap = "StageMap";

    /// <summary>Tên Scene Lò Rèn (The Forge) nơi chế tạo/nâng cấp xúc xắc, kiểu string.</summary>
    public const string TheForge = "TheForge";

    /// <summary>Tiền tố / tên Scene chiến đấu (Combat), kiểu string.</summary>
    public const string CombatScene = "CombatScene";

    /// <summary>
    /// Kiểm tra xem một tên Scene có phải là Scene chiến đấu hay không
    /// (bao gồm cả các biến thể như CombatScene_Stage1, CombatScene_Stage2...).
    /// </summary>
    /// <param name="sceneName">Tên Scene cần kiểm tra.</param>
    /// <returns>Trả về true nếu sceneName khác rỗng và bắt đầu bằng tiền tố CombatScene; ngược lại trả về false.</returns>
    public static bool IsCombatScene(string sceneName)
    {
        // Đảm bảo chuỗi hợp lệ rồi so khớp phần tiền tố với tên Scene chiến đấu chuẩn
        return !string.IsNullOrEmpty(sceneName) && sceneName.StartsWith(CombatScene);
    }
}
