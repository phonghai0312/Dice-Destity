using UnityEngine; // Thư viện lõi Unity: cung cấp GameObject, RuntimeInitializeOnLoadMethod và RuntimeInitializeLoadType.

/// <summary>
/// Lớp khởi động tự động (Bootstrap) của trò chơi.
/// Đảm bảo hai hệ thống Singleton cốt lõi là GameManager và AudioManager luôn được khởi tạo
/// trước khi scene đầu tiên được nạp vào bộ nhớ.
/// </summary>
public static class GameBootstrap
{
    /// <summary>
    /// Hàm callback do Unity tự động gọi trước khi scene đầu tiên được tải (BeforeSceneLoad).
    /// Kiểm tra và tạo mới GameManager nếu chưa có, đồng thời đảm bảo AudioManager sẵn sàng.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void OnGameStart()
    {
        // Nếu chưa có thực thể GameManager nào trong bộ nhớ, tạo mới một GameObject và gắn component GameManager
        if (GameManager.Instance == null)
        {
            // Tạo GameObject rỗng mang tên "GameManager" để làm vật chứa cho Singleton
            GameObject gm = new GameObject("GameManager");
            gm.AddComponent<GameManager>();
        }

        // Khởi tạo hoặc lấy thực thể AudioManager để đảm bảo hệ thống âm thanh hoạt động ngay từ đầu
        AudioManager.ResolveInstance();
    }
}