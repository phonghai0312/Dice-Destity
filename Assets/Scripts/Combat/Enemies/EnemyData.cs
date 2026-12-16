using UnityEngine;
using System;

[CreateAssetMenu(fileName = "NewEnemy", menuName = "Dice & Destiny/Enemy Data")]
public class EnemyData : ScriptableObject
{
    public string enemyName;
    public int maxHP;
    public int startingShield;
    public Sprite enemySprite;
    public Sprite backgroundSprite;

    [Header("Deterministic Intent Cycle (GDD 3.1 & 4)")]
    [Tooltip("Để trống sẽ tự động dùng chu kỳ 3 lượt chuẩn GDD mục 4 theo tên/ải của quái")]
    public EnemyIntentStep[] customIntentCycle;

    /// <summary>
    /// Lấy thông số HP & Giáp khởi đầu chuẩn GDD mục 4 cho từng ải.
    /// </summary>
    public void GetCanonicalStats(int stageIndex, out int resolvedMaxHP, out int resolvedStartingShield)
    {
        resolvedMaxHP = maxHP > 0 ? maxHP : 20;
        resolvedStartingShield = startingShield;

        string lower = (enemyName ?? string.Empty).ToLowerInvariant();
        if (stageIndex == 2 || lower.Contains("orc"))
        {
            if (maxHP <= 0) resolvedMaxHP = 35;
            // GDD mục 4: Ải 2 Armored Orc có 35 HP (+5 Shield khởi đầu)
            if (startingShield <= 0) resolvedStartingShield = 5;
        }
        else if (stageIndex == 3 || lower.Contains("minotaur"))
        {
            if (maxHP <= 0) resolvedMaxHP = 60;
        }
        else if (stageIndex == 1 || lower.Contains("goblin"))
        {
            if (maxHP <= 0) resolvedMaxHP = 20;
        }
    }

    public const int MinPoisonStacksForDetonate = EnemyIntentSelector.MinPoisonStacksForDetonate;
    public const int MinConsecutivePoisonTurnsForDetonate = EnemyIntentSelector.MinConsecutivePoisonTurnsForDetonate;

    /// <summary>Chọn chiêu để báo trước cho hiệp đã cho, dựa trên dữ liệu của quái và trạng thái người chơi.</summary>
    public EnemyIntentStep GetIntentForTurn(int turnNumber, int stageIndex, BattleEntity enemy = null, BattleEntity player = null)
        => EnemyIntentSelector.Select(turnNumber, stageIndex, this, player);

    /// <summary>Kiểm tra ải, tầng độc và số lượt nhiễm độc liên tiếp trước khi thử xác suất nổ độc.</summary>
    public static bool TryRollPoisonDetonationIntent(int stageIndex, string enemyNameHint, BattleEntity player, out EnemyIntentStep detonateIntent)
        => EnemyIntentSelector.TryRollPoisonDetonationIntent(stageIndex, enemyNameHint, player, out detonateIntent);

    /// <summary>Trả về thứ tự các chiêu mặc định khi quái không có chu kỳ riêng.</summary>
    public static EnemyIntentStep[] GetDefaultCycleForStage(int stageIndex, string nameHint = "")
        => EnemyIntentSelector.GetDefaultCycleForStage(stageIndex, nameHint);
}
