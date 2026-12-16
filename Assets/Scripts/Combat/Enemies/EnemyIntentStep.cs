using System;

/// <summary>
/// Các loại Ý định hành động (Deterministic Intent) của Quái vật theo GDD mục 3.1 & 4.
/// </summary>
public enum EnemyIntentType
{
    Attack,             // Chém thường / Tấn công gây V sát thương
    Defend,             // Phòng thủ cộng V giáp
    AttackAndPoison,    // Tấn công gây V sát thương + cộng secondaryValue tầng Độc (Ải 2 Orc)
    ChargeBuffAttack,   // Tích tụ: Buff +V sát thương cho đòn kế tiếp (Ải 3 Minotaur)
    AttackAndHeal,      // Tấn công gây V sát thương + Hồi secondaryValue HP (Ải 3 Minotaur)
    DetonatePoison      // Tuyệt kỹ Kích Nổ Độc: Gây sát thương xuyên giáp dựa trên số Độc của mục tiêu!
}

[Serializable]
public struct EnemyIntentStep
{
    public string intentTitle;
    public EnemyIntentType intentType;
    public int primaryValue;
    public int secondaryValue;

    /// <summary>Tạo một chiêu dự báo gồm tên, loại hành động và hai giá trị cho tác dụng chính và phụ.</summary>
    public EnemyIntentStep(string title, EnemyIntentType type, int primary, int secondary = 0)
    {
        intentTitle = title;
        intentType = type;
        primaryValue = primary;
        secondaryValue = secondary;
    }

    /// <summary>
    /// Chuỗi mô tả Intent hiển thị trên đầu quái để người chơi tính toán chiến thuật (GDD 3.1).
    /// </summary>
    public string GetDisplayDescription(int bonusAtk = 0)
    {
        switch (intentType)
        {
            case EnemyIntentType.Attack:
                int totalAtk = primaryValue + bonusAtk;
                return $"Ý định: {intentTitle} ({totalAtk} ST)";
            case EnemyIntentType.Defend:
                return $"Ý định: {intentTitle} (+{primaryValue} Giáp)";
            case EnemyIntentType.AttackAndPoison:
                int totalPoisonAtk = primaryValue + bonusAtk;
                return $"Ý định: {intentTitle} ({totalPoisonAtk} ST + {secondaryValue} Độc)";
            case EnemyIntentType.ChargeBuffAttack:
                return $"Ý định: {intentTitle} (+{primaryValue} Công lượt sau)";
            case EnemyIntentType.AttackAndHeal:
                int totalSweepAtk = primaryValue + bonusAtk;
                return $"Ý định: {intentTitle} ({totalSweepAtk} ST + Hồi {secondaryValue} HP)";
            case EnemyIntentType.DetonatePoison:
                return $"Tuyệt Kỹ: {intentTitle} ({primaryValue} ST Nổ Độc Xuyên Giáp!)";
            default:
                return intentTitle;
        }
    }
}
