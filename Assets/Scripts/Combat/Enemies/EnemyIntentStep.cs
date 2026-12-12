using System; // Cung cấp Attribute [Serializable] cho struct EnemyIntentStep để hiển thị và lưu trữ trên Unity Inspector.

/// <summary>
/// Các loại Ý định hành động (Deterministic Intent) của Quái vật theo GDD mục 3.1 &amp; 4.
/// Giúp người chơi biết trước hành động sắp tới của quái vật để lên chiến thuật đối phó.
/// </summary>
public enum EnemyIntentType
{
    /// <summary>Chém thường / Tấn công gây primaryValue sát thương.</summary>
    Attack,             // Chém thường / Tấn công gây V sát thương
    /// <summary>Phòng thủ cộng primaryValue giáp.</summary>
    Defend,             // Phòng thủ cộng V giáp
    /// <summary>Tấn công gây primaryValue sát thương và cộng secondaryValue tầng Độc (Ải 2 Orc).</summary>
    AttackAndPoison,    // Tấn công gây V sát thương + cộng secondaryValue tầng Độc (Ải 2 Orc)
    /// <summary>Tích tụ cuồng nộ: buff +primaryValue sát thương cho đòn tấn công kế tiếp (Ải 3 Minotaur).</summary>
    ChargeBuffAttack,   // Tích tụ: Buff +V sát thương cho đòn kế tiếp (Ải 3 Minotaur)
    /// <summary>Tấn công gây primaryValue sát thương đồng thời hồi secondaryValue HP (Ải 3 Minotaur).</summary>
    AttackAndHeal,      // Tấn công gây V sát thương + Hồi secondaryValue HP (Ải 3 Minotaur)
    /// <summary>Tuyệt kỹ Kích Nổ Độc: gây sát thương xuyên giáp dựa trên số tầng Độc hiện tại của mục tiêu.</summary>
    DetonatePoison      // Tuyệt kỹ Kích Nổ Độc: Gây sát thương xuyên giáp dựa trên số Độc của mục tiêu!
}

/// <summary>
/// Cấu trúc mô tả một bước Ý định hành động cụ thể trong chu kỳ đánh của Quái vật.
/// Chứa tên chiêu thức, loại hành động, thông số chính/phụ và hàm tạo chuỗi hiển thị dự báo trên UI.
/// </summary>
[Serializable]
public struct EnemyIntentStep
{
    /// <summary>Tên chiêu thức hiển thị trên thanh dự báo (ví dụ: "Chém Nhỏ", "Bổ Củi Hủy Diệt").</summary>
    public string intentTitle;

    /// <summary>Loại hành động quyết định cách thực thi và cách định dạng mô tả.</summary>
    public EnemyIntentType intentType;

    /// <summary>Giá trị chính của hành động (sát thương, lượng giáp hoặc lượng công cộng thêm).</summary>
    public int primaryValue;

    /// <summary>Giá trị phụ đi kèm (số tầng Độc gây thêm hoặc lượng HP tự hồi).</summary>
    public int secondaryValue;

    /// <summary>
    /// Khởi tạo một bước Ý định hành động với tên chiêu, loại hành động và các thông số giá trị.
    /// </summary>
    /// <param name="title">Tên chiêu thức.</param>
    /// <param name="type">Loại ý định hành động.</param>
    /// <param name="primary">Giá trị chính (sát thương/giáp/buff).</param>
    /// <param name="secondary">Giá trị phụ (độc/hồi máu, mặc định 0).</param>
    public EnemyIntentStep(string title, EnemyIntentType type, int primary, int secondary = 0)
    {
        intentTitle = title;
        intentType = type;
        primaryValue = primary;
        secondaryValue = secondary;
    }

    /// <summary>
    /// Tạo chuỗi mô tả Intent hiển thị trên đầu quái để người chơi tính toán chiến thuật (GDD 3.1).
    /// Tự động tính trước ảnh hưởng của BonusAttack, trạng thái Suy yếu (Weak) và số tầng Độc thực tế của người chơi.
    /// </summary>
    /// <param name="bonusAtk">Sát thương cộng thêm hiện có của Quái vật.</param>
    /// <param name="isWeakened">True nếu Quái vật đang bị Suy yếu (giảm 25% sát thương).</param>
    /// <param name="livePlayerPoisonStacks">Số tầng Độc hiện tại của Hiệp Sĩ (dùng để cập nhật động sát thương Nổ Độc; -1 để dùng primaryValue tĩnh).</param>
    /// <returns>Chuỗi mô tả tiếng Việt sẵn sàng hiển thị lên nhãn UI.</returns>
    public string GetDisplayDescription(int bonusAtk = 0, bool isWeakened = false, int livePlayerPoisonStacks = -1)
    {
        switch (intentType)
        {
            case EnemyIntentType.Attack:
                return $"Ý định: {intentTitle} ({ApplyPreviewModifiers(primaryValue + bonusAtk, isWeakened)} ST)";
            case EnemyIntentType.Defend:
                return $"Ý định: {intentTitle} (+{primaryValue} Giáp)";
            case EnemyIntentType.AttackAndPoison:
                return $"Ý định: {intentTitle} ({ApplyPreviewModifiers(primaryValue + bonusAtk, isWeakened)} ST + {secondaryValue} Độc)";
            case EnemyIntentType.ChargeBuffAttack:
                return $"Ý định: {intentTitle} (+{primaryValue} Công lượt sau)";
            case EnemyIntentType.AttackAndHeal:
                return $"Ý định: {intentTitle} ({ApplyPreviewModifiers(primaryValue + bonusAtk, isWeakened)} ST + Hồi {secondaryValue} HP)";
            case EnemyIntentType.DetonatePoison:
                // Nếu truyền vào số tầng Độc thực tế của người chơi, tính động sát thương nổ (tối thiểu 4 nếu còn độc, hoặc 2 nếu đã giải độc)
                int burst = livePlayerPoisonStacks >= 0
                    ? (livePlayerPoisonStacks > 0 ? UnityEngine.Mathf.Max(4, UnityEngine.Mathf.RoundToInt(livePlayerPoisonStacks * 2f)) : 2)
                    : primaryValue;
                return $"Tuyệt Kỹ: {intentTitle} ({burst} ST Nổ Độc Xuyên Giáp!)";
            default:
                return intentTitle;
        }
    }

    /// <summary>
    /// Áp dụng hệ số Suy yếu (giảm 25%, làm tròn xuống, tối thiểu 1) khi tính trước sát thương hiển thị trên UI.
    /// </summary>
    /// <param name="total">Tổng sát thương gốc cộng với BonusAttack.</param>
    /// <param name="isWeakened">True nếu Quái vật đang bị Weak.</param>
    /// <returns>Sát thương dự kiến sau khi áp dụng trạng thái Weak.</returns>
    private static int ApplyPreviewModifiers(int total, bool isWeakened)
    {
        if (!isWeakened) return total;
        return UnityEngine.Mathf.Max(1, UnityEngine.Mathf.FloorToInt(total * 0.75f));
    }
}