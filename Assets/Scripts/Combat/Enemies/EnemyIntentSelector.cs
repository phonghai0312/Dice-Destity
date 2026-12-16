using UnityEngine;

internal static class EnemyIntentSelector
{
    public const int MinPoisonStacksForDetonate = 2;
    public const int MinConsecutivePoisonTurnsForDetonate = 2;

    /// <summary>
    /// Kiểm tra điều kiện và tung xúc xắc tỉ lệ ngẫu nhiên cho Tuyệt Kỹ "Chém Kích Nổ Độc" của quái Ải 2:
    /// - Phải đạt đủ ngưỡng tầng Độc (>= 2 tầng) VÀ duy trì nhiễm Độc liên tục tối thiểu 2 lượt liên tiếp.
    /// - Khi đạt đủ điều kiện mới có xác suất ngẫu nhiên (45% ở 2 tầng, +15% mỗi tầng thêm, tối đa 75%) tung chiêu.
    /// </summary>
    public static bool TryRollPoisonDetonationIntent(
        int stageIndex,
        string enemyNameHint,
        BattleEntity player,
        out EnemyIntentStep detonateIntent)
    {
        detonateIntent = default;
        if (player == null) return false;

        string lower = (enemyNameHint ?? string.Empty).ToLowerInvariant();
        bool isStage2PoisonEnemy = (stageIndex == 2 || lower.Contains("orc"));
        if (!isStage2PoisonEnemy) return false;

        if (player.PoisonStacks < MinPoisonStacksForDetonate ||
            player.ConsecutivePoisonTurns < MinConsecutivePoisonTurnsForDetonate)
        {
            return false;
        }

        float detonateChance = Mathf.Clamp(
            0.45f + (player.PoisonStacks - MinPoisonStacksForDetonate) * 0.15f,
            0.45f,
            0.75f);

        if (UnityEngine.Random.value >= detonateChance)
        {
            return false;
        }

        int burstDmg = Mathf.Max(4, Mathf.RoundToInt(player.PoisonStacks * 2f));
        detonateIntent = new EnemyIntentStep(
            "Chém Kích Nổ Độc",
            EnemyIntentType.DetonatePoison,
            burstDmg,
            player.PoisonStacks);
        return true;
    }

    /// <summary>
    /// Lấy hành động dự báo (Intent) của quái ở lượt thứ turnNumber (bắt đầu từ 1).
    /// Hỗ trợ kiểm tra điều kiện đặc biệt:
    /// - Quái nào cũng có đòn đánh cơ bản (Chém thường).
    /// - Quái Ải 2 có xác suất ngẫu nhiên dùng "Chém Kích Nổ Độc" khi người chơi tích đủ tầng Độc duy trì liên tục.
    /// </summary>
    public static EnemyIntentStep Select(int turnNumber, int stageIndex, EnemyData data, BattleEntity player)
    {
        string enemyName = data != null ? data.enemyName : null;
        EnemyIntentStep[] customIntentCycle = data != null ? data.customIntentCycle : null;
        if (TryRollPoisonDetonationIntent(stageIndex, enemyName, player, out EnemyIntentStep detonateStep))
        {
            return detonateStep;
        }

        int zeroBasedTurn = Mathf.Max(0, turnNumber - 1);

        if (customIntentCycle != null && customIntentCycle.Length > 0)
        {
            return customIntentCycle[zeroBasedTurn % customIntentCycle.Length];
        }

        EnemyIntentStep[] cycle = GetDefaultCycleForStage(stageIndex, enemyName);
        return cycle[zeroBasedTurn % cycle.Length];
    }

    /// <summary>Trả về thứ tự các chiêu mặc định khi quái không có chu kỳ riêng.</summary>
    public static EnemyIntentStep[] GetDefaultCycleForStage(int stageIndex, string nameHint = "")
    {
        string lower = (nameHint ?? string.Empty).ToLowerInvariant();

        // Ải 3: Minotaur Boss (60 HP) — Chu kỳ 4 lượt:
        // T1: Quét Rìu Cơ Bản (Chém thường 7 dmg)
        // T2: Tích Tụ Cuồng Nộ (Gồng +3 Atk)
        // T3: Bổ Củi Hủy Diệt (12 dmg + 3 Atk = 15 dmg)
        // T4: Quét Rìu Hút Máu (6 dmg + Hồi 4 HP - bị khắc chế giảm 50% hồi nếu dính Thiêu đốt)
        if (stageIndex == 3 || lower.Contains("minotaur") || lower.Contains("boss"))
        {
            return new EnemyIntentStep[]
            {
                new EnemyIntentStep("Quét Rìu Cơ Bản", EnemyIntentType.Attack, 7, 0),
                new EnemyIntentStep("Tích Tụ Cuồng Nộ", EnemyIntentType.ChargeBuffAttack, 3, 0),
                new EnemyIntentStep("Bổ Củi Hủy Diệt", EnemyIntentType.Attack, 12, 0),
                new EnemyIntentStep("Quét Rìu Hút Máu", EnemyIntentType.AttackAndHeal, 6, 4)
            };
        }

        // Ải 2: Armored Orc (35 HP, +5 Shield) — Chu kỳ 3 lượt (hoặc Nổ Độc khi người chơi dính >= 2 Độc):
        // T1: Chém Tẩm Độc (Đòn cơ bản có tẩm độc 5 dmg + 2 tầng Độc)
        // T2: Lưỡi Đao Kịch Độc (4 dmg + 2 tầng Độc)
        // T3: Giáp Sắt Kiên Cố (Buff +6 giáp)
        if (stageIndex == 2 || lower.Contains("orc"))
        {
            return new EnemyIntentStep[]
            {
                new EnemyIntentStep("Chém Tẩm Độc", EnemyIntentType.AttackAndPoison, 5, 2),
                new EnemyIntentStep("Lưỡi Đao Kịch Độc", EnemyIntentType.AttackAndPoison, 4, 2),
                new EnemyIntentStep("Giáp Sắt Kiên Cố", EnemyIntentType.Defend, 6, 0)
            };
        }

        // Ải 1: Goblin Scout (20 HP) — Chu kỳ 3 lượt:
        // T1: Chém Nhỏ (Chém cơ bản 3 dmg)
        // T2: Chém Nhanh (Đòn liên kích 4 dmg)
        // T3: Núp Khiên Gỗ (Kỹ năng +3 giáp)
        return new EnemyIntentStep[]
        {
            new EnemyIntentStep("Chém Nhỏ", EnemyIntentType.Attack, 3, 0),
            new EnemyIntentStep("Chém Nhanh", EnemyIntentType.Attack, 4, 0),
            new EnemyIntentStep("Núp Khiên Gỗ", EnemyIntentType.Defend, 3, 0)
        };
    }
}
