using UnityEngine; // Cung cấp Mathf và Debug.Log của Unity Engine

// ─── 8. POISON STING (Rare, 2-3): Gây 1 dmg và cộng V stack Poison ──────────
/// <summary>
/// Chiến lược thực thi mặt xúc xắc <b>Poison Sting</b> (Châm Độc):
/// gây 1 sát thương trực tiếp và áp thêm V tầng Độc (Poison) lên mục tiêu nếu mục tiêu còn sống.
/// </summary>
public class PoisonStingActionStrategy : IDiceAction
{
    /// <summary>
    /// Kiểm tra điều kiện để có thể sử dụng mặt Poison Sting (mục tiêu phải tồn tại và còn sống).
    /// </summary>
    /// <param name="ctx">Ngữ cảnh thực thi hành động xúc xắc chứa người dùng, mục tiêu và dữ liệu mặt.</param>
    /// <param name="failReason">Lý do thất bại nếu không thể thực thi, hoặc null nếu hợp lệ.</param>
    /// <returns>True nếu có thể thực thi hành động, ngược lại là false.</returns>
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        // Đảm bảo mục tiêu hợp lệ và chưa bị hạ gục
        if (ctx.Target == null || !ctx.Target.IsAlive())
        {
            failReason = "Mục tiêu không hợp lệ!";
            return false;
        }
        failReason = null;
        return true;
    }

    /// <summary>
    /// Thực thi hiệu ứng Poison Sting: gây 1 sát thương, sau đó cộng số tầng Độc tối thiểu là 1.
    /// </summary>
    /// <param name="ctx">Ngữ cảnh thực thi hành động xúc xắc.</param>
    public void Execute(DiceActionContext ctx)
    {
        // Lấy số tầng độc từ valueV (tối thiểu 1 tầng)
        int stacks = Mathf.Max(1, ctx.FaceData.valueV);
        ctx.Target.TakeDamage(1);
        // Chỉ gắn hiệu ứng Độc nếu mục tiêu vẫn còn sống sau đòn đánh 1 sát thương
        if (ctx.Target.IsAlive())
        {
            ctx.Target.AddPoison(stacks);
        }
    }
}

// ─── 9. SHOCK / STUN (Epic, 1): Đặt Choáng, vô hiệu hóa Intent địch lượt kế ──
/// <summary>
/// Chiến lược thực thi mặt xúc xắc <b>Shock / Stun</b> (Sốc Điện / Choáng):
/// áp trạng thái Choáng lên mục tiêu để vô hiệu hóa ý định hành động của kẻ địch ở lượt kế tiếp.
/// </summary>
public class ShockStunActionStrategy : IDiceAction
{
    /// <summary>
    /// Kiểm tra điều kiện sử dụng mặt Shock / Stun (mục tiêu phải tồn tại và còn sống).
    /// </summary>
    /// <param name="ctx">Ngữ cảnh thực thi hành động xúc xắc.</param>
    /// <param name="failReason">Lý do thất bại nếu không thể thực thi, hoặc null nếu hợp lệ.</param>
    /// <returns>True nếu có thể thực thi hành động, ngược lại là false.</returns>
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        // Đảm bảo mục tiêu hợp lệ và còn sống trước khi gây Choáng
        if (ctx.Target == null || !ctx.Target.IsAlive())
        {
            failReason = "Mục tiêu không hợp lệ!";
            return false;
        }
        failReason = null;
        return true;
    }

    /// <summary>
    /// Thực thi hiệu ứng Shock / Stun: cộng số lượt Choáng (tối thiểu 1) vào mục tiêu.
    /// </summary>
    /// <param name="ctx">Ngữ cảnh thực thi hành động xúc xắc.</param>
    public void Execute(DiceActionContext ctx)
    {
        // Xác định số lượt choáng từ valueV (tối thiểu 1) và áp lên mục tiêu
        int stunCount = Mathf.Max(1, ctx.FaceData.valueV);
        ctx.Target.AddStun(stunCount);
    }
}

// ─── 10. BLANK / MISS (Common, 0): Không tạo hiệu ứng ───────────────────────
/// <summary>
/// Chiến lược thực thi mặt xúc xắc <b>Blank / Miss</b> (Mặt Trống):
/// luôn có thể kích hoạt nhưng không gây ra bất kỳ tác động chiến đấu nào.
/// </summary>
public class BlankActionStrategy : IDiceAction
{
    /// <summary>
    /// Kiểm tra điều kiện sử dụng mặt Blank — luôn trả về true vì không yêu cầu mục tiêu hay tài nguyên.
    /// </summary>
    /// <param name="ctx">Ngữ cảnh thực thi hành động xúc xắc.</param>
    /// <param name="failReason">Luôn gán null vì mặt Blank không bao giờ bị chặn.</param>
    /// <returns>Luôn trả về true.</returns>
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        failReason = null;
        return true;
    }

    /// <summary>
    /// Thực thi mặt Blank: chỉ ghi log thông báo không tạo hiệu ứng.
    /// </summary>
    /// <param name="ctx">Ngữ cảnh thực thi hành động xúc xắc.</param>
    public void Execute(DiceActionContext ctx)
    {
        Debug.Log("[DiceAction] Mặt Blank (Miss) — Không tạo hiệu ứng.");
    }
}

// ─── 14. IGNITE (Rare, 2-3): Gây V sát thương và áp +V tầng Thiêu đốt vào mục tiêu ──
/// <summary>
/// Chiến lược thực thi mặt xúc xắc <b>Ignite</b> (Thiêu Đốt):
/// gây V sát thương (có tính hệ số sát thương đầu ra của người dùng) và gắn thêm V tầng Thiêu Đốt (Burn) lên mục tiêu.
/// </summary>
public class IgniteActionStrategy : IDiceAction
{
    /// <summary>
    /// Kiểm tra điều kiện sử dụng mặt Ignite (mục tiêu phải tồn tại và còn sống).
    /// </summary>
    /// <param name="ctx">Ngữ cảnh thực thi hành động xúc xắc.</param>
    /// <param name="failReason">Lý do thất bại nếu không thể thực thi, hoặc null nếu hợp lệ.</param>
    /// <returns>True nếu có thể thực thi hành động, ngược lại là false.</returns>
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        // Đảm bảo mục tiêu hợp lệ và chưa bị hạ gục
        if (ctx.Target == null || !ctx.Target.IsAlive())
        {
            failReason = "Mục tiêu không hợp lệ!";
            return false;
        }
        failReason = null;
        return true;
    }

    /// <summary>
    /// Thực thi hiệu ứng Ignite: tính sát thương đầu ra, trừ máu mục tiêu và áp tầng Thiêu Đốt nếu mục tiêu còn sống.
    /// </summary>
    /// <param name="ctx">Ngữ cảnh thực thi hành động xúc xắc.</param>
    public void Execute(DiceActionContext ctx)
    {
        // Giá trị gốc (tối thiểu 1) dùng cho cả sát thương cơ bản và số tầng Thiêu Đốt
        int raw = Mathf.Max(1, ctx.FaceData.valueV);
        // Áp dụng các buff/debuff sát thương đầu ra của người dùng (nếu có)
        int finalDmg = ctx.User != null ? ctx.User.CalculateOutgoingDamage(raw) : raw;
        ctx.Target.TakeDamage(finalDmg);
        // Chỉ gắn tầng Thiêu Đốt khi mục tiêu chưa chết sau sát thương trực tiếp
        if (ctx.Target.IsAlive())
        {
            ctx.Target.AddBurn(raw);
        }
    }
}
