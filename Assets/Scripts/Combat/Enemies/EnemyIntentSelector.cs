using UnityEngine; // Thư viện lõi Unity: cung cấp Mathf và UnityEngine.Random cho việc tính toán xác suất & chỉ số vòng lặp.

/// <summary>
/// Lớp tĩnh chịu trách nhiệm lựa chọn Ý định hành động (Intent) của Quái vật ở mỗi hiệp đấu.
/// Hỗ trợ chu kỳ hành động cố định theo ải, chu kỳ tùy chỉnh từ EnemyData và cơ chế đặc biệt
/// tung Tuyệt Kỹ "Chém Kích Nổ Độc" của quái Ải 2 (Armored Orc).
/// </summary>
internal static class EnemyIntentSelector
{
    /// <summary>Số tầng Độc tối thiểu trên Hiệp Sĩ để quái Ải 2 có thể kích hoạt Chém Kích Nổ Độc.</summary>
    public const int MinPoisonStacksForDetonate = 2;

    /// <summary>Số lượt liên tiếp tối thiểu Hiệp Sĩ phải đang mang Độc để đủ điều kiện kích nổ.</summary>
    public const int MinConsecutivePoisonTurnsForDetonate = 2;

    /// <summary>
    /// Kiểm tra điều kiện và tung xúc xắc tỉ lệ ngẫu nhiên cho Tuyệt Kỹ "Chém Kích Nổ Độc" của quái Ải 2:
    /// - Phải đạt đủ ngưỡng tầng Độc (&gt;= 2 tầng) VÀ duy trì nhiễm Độc liên tục tối thiểu 2 lượt liên tiếp.
    /// - Khi đạt đủ điều kiện mới có xác suất ngẫu nhiên (45% ở 2 tầng, +15% mỗi tầng thêm, tối đa 75%) tung chiêu.
    /// </summary>
    /// <param name="stageIndex">Chỉ số ải hiện tại.</param>
    /// <param name="enemyNameHint">Tên quái vật dùng làm gợi ý nhận diện Orc.</param>
    /// <param name="player">Thực thể Hiệp Sĩ cần kiểm tra số tầng Độc và số lượt nhiễm Độc.</param>
    /// <param name="detonateIntent">Trả ra bước Intent "Chém Kích Nổ Độc" nếu quay trúng.</param>
    /// <returns>True nếu quái quyết định dùng Tuyệt Kỹ Kích Nổ Độc ở lượt này; ngược lại False.</returns>
    public static bool TryRollPoisonDetonationIntent(
        int stageIndex,
        string enemyNameHint,
        BattleEntity player,
        out EnemyIntentStep detonateIntent)
    {
        detonateIntent = default;
        if (player == null) return false;

        // Chỉ áp dụng cho quái Ải 2 hoặc quái có tên chứa "orc"
        string lower = (enemyNameHint ?? string.Empty).ToLowerInvariant();
        bool isStage2PoisonEnemy = (stageIndex == 2 || lower.Contains("orc"));
        if (!isStage2PoisonEnemy) return false;

        // Kiểm tra đồng thời hai điều kiện: đủ tầng Độc và đủ số lượt nhiễm Độc liên tục
        if (player.PoisonStacks < MinPoisonStacksForDetonate ||
            player.ConsecutivePoisonTurns < MinConsecutivePoisonTurnsForDetonate)
        {
            return false;
        }

        // Tính xác suất tung chiêu: 45% ở 2 tầng, tăng 15% mỗi tầng vượt ngưỡng, giới hạn trần 75%
        float detonateChance = Mathf.Clamp(
            0.45f + (player.PoisonStacks - MinPoisonStacksForDetonate) * 0.15f,
            0.45f,
            0.75f);

        // Quay số ngẫu nhiên [0, 1); nếu >= detonateChance thì không kích hoạt tuyệt kỹ lượt này
        if (UnityEngine.Random.value >= detonateChance)
        {
            return false;
        }

        // Tính sát thương nổ dự kiến (= PoisonStacks * 2, tối thiểu 4) và tạo Intent
        int burstDmg = Mathf.Max(4, Mathf.RoundToInt(player.PoisonStacks * 2f));
        detonateIntent = new EnemyIntentStep(
            "Chém Kích Nổ Độc",
            EnemyIntentType.DetonatePoison,
            burstDmg,
            player.PoisonStacks);
        return true;
    }

    /// <summary>
    /// Lấy hành động dự báo (Intent) của quái ở lượt thứ <paramref name="turnNumber"/> (bắt đầu từ 1).
    /// Ưu tiên kiểm tra Tuyệt Kỹ Kích Nổ Độc (nếu là Ải 2), sau đó dùng chu kỳ tùy chỉnh trong EnemyData
    /// hoặc rơi về chu kỳ mặc định theo ải.
    /// </summary>
    /// <param name="turnNumber">Số thứ tự hiệp đấu hiện tại (bắt đầu từ 1).</param>
    /// <param name="stageIndex">Chỉ số ải hiện tại (1..3).</param>
    /// <param name="data">Dữ liệu EnemyData của quái vật (có thể null).</param>
    /// <param name="player">Thực thể Hiệp Sĩ để xét các điều kiện tương tác trạng thái.</param>
    /// <returns>Bước Ý định hành động được chọn cho hiệp này.</returns>
    public static EnemyIntentStep Select(int turnNumber, int stageIndex, EnemyData data, BattleEntity player)
    {
        string enemyName = data != null ? data.enemyName : null;
        EnemyIntentStep[] customIntentCycle = data != null ? data.customIntentCycle : null;

        // Ưu tiên xét Tuyệt Kỹ Kích Nổ Độc trước khi đi theo chu kỳ tuần hoàn
        if (TryRollPoisonDetonationIntent(stageIndex, enemyName, player, out EnemyIntentStep detonateStep))
        {
            return detonateStep;
        }

        // Chuyển số hiệp (1-based) sang chỉ số mảng (0-based) để chia lấy dư theo độ dài chu kỳ
        int zeroBasedTurn = Mathf.Max(0, turnNumber - 1);

        if (customIntentCycle != null && customIntentCycle.Length > 0)
        {
            return customIntentCycle[zeroBasedTurn % customIntentCycle.Length];
        }

        EnemyIntentStep[] cycle = GetDefaultCycleForStage(stageIndex, enemyName);
        return cycle[zeroBasedTurn % cycle.Length];
    }

    /// <summary>Chu kỳ hành động mặc định cho Quái Ải 1 (Goblin Scout).</summary>
    private static readonly EnemyIntentStep[] Stage1Cycle =
    {
        new EnemyIntentStep("Chém Nhỏ", EnemyIntentType.Attack, 3, 0),
        new EnemyIntentStep("Chém Nhanh", EnemyIntentType.Attack, 4, 0),
        new EnemyIntentStep("Núp Khiên Gỗ", EnemyIntentType.Defend, 3, 0)
    };

    /// <summary>Chu kỳ hành động mặc định cho Quái Ải 2 (Armored Orc — chuyên đánh kèm Độc và dựng Giáp).</summary>
    private static readonly EnemyIntentStep[] Stage2Cycle =
    {
        new EnemyIntentStep("Chém Tẩm Độc", EnemyIntentType.AttackAndPoison, 5, 2),
        new EnemyIntentStep("Lưỡi Đao Kịch Độc", EnemyIntentType.AttackAndPoison, 4, 2),
        new EnemyIntentStep("Giáp Sắt Kiên Cố", EnemyIntentType.Defend, 6, 0)
    };

    /// <summary>Chu kỳ hành động mặc định cho Trùm Ải 3 (Minotaur Boss — Tích tụ cuồng nộ, Bổ củi và Hút máu).</summary>
    private static readonly EnemyIntentStep[] Stage3Cycle =
    {
        new EnemyIntentStep("Quét Rìu Cơ Bản", EnemyIntentType.Attack, 7, 0),
        new EnemyIntentStep("Tích Tụ Cuồng Nộ", EnemyIntentType.ChargeBuffAttack, 3, 0),
        new EnemyIntentStep("Bổ Củi Hủy Diệt", EnemyIntentType.Attack, 12, 0),
        new EnemyIntentStep("Quét Rìu Hút Máu", EnemyIntentType.AttackAndHeal, 6, 4)
    };

    /// <summary>
    /// Lấy mảng chu kỳ hành động mặc định phù hợp với chỉ số ải hoặc tên quái vật.
    /// </summary>
    /// <param name="stageIndex">Chỉ số ải hiện tại (1, 2 hoặc 3).</param>
    /// <param name="nameHint">Tên quái vật gợi ý để nhận diện khi dữ liệu ải khác mặc định.</param>
    /// <returns>Mảng các bước Intent mặc định tương ứng.</returns>
    public static EnemyIntentStep[] GetDefaultCycleForStage(int stageIndex, string nameHint = "")
    {
        string lower = (nameHint ?? string.Empty).ToLowerInvariant();

        if (stageIndex == 3 || lower.Contains("minotaur") || lower.Contains("boss"))
            return Stage3Cycle;

        if (stageIndex == 2 || lower.Contains("orc"))
            return Stage2Cycle;

        return Stage1Cycle;
    }
}