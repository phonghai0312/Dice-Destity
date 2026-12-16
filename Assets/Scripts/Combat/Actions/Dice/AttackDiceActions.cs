using UnityEngine;

// ─── 1. STRIKE (Common, 2-4): Gây V sát thương chuẩn lên mục tiêu ────────────
public class StrikeActionStrategy : IDiceAction
{
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        if (ctx.Target == null || !ctx.Target.IsAlive())
        {
            failReason = "Mục tiêu không hợp lệ!";
            return false;
        }
        failReason = null;
        return true;
    }

    public void Execute(DiceActionContext ctx)
    {
        int raw = Mathf.Max(1, ctx.FaceData.valueV);
        int finalDmg = ctx.User != null ? ctx.User.CalculateOutgoingDamage(raw) : raw;
        ctx.Target.TakeDamage(finalDmg);
    }
}

// ─── 2. HEAVY SLASH (Rare, 6-8): Gây V sát thương; yêu cầu tiêu thụ 1 mặt Khiên ──
public class HeavySlashActionStrategy : IDiceAction
{
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        if (ctx.Target == null || !ctx.Target.IsAlive())
        {
            failReason = "Mục tiêu không hợp lệ!";
            return false;
        }
        failReason = null;
        return true;
    }

    public void Execute(DiceActionContext ctx)
    {
        // Ưu tiên tiêu thụ 1 viên xúc xắc mặt Khiên trên khay; nếu không có thì tiêu thụ 2 điểm Shield hiện có
        bool consumedBlockDie = ctx.TryConsumeExtraBlockDie != null && ctx.TryConsumeExtraBlockDie.Invoke();
        if (!consumedBlockDie && ctx.User != null && ctx.User.CurrentShield > 0)
        {
            // Tiêu thụ 1 phần giáp đang có để cường hóa nhát chém
            ctx.User.TakeDamage(Mathf.Min(2, ctx.User.CurrentShield), false);
            consumedBlockDie = true;
        }

        int raw = Mathf.Max(1, ctx.FaceData.valueV);
        // Nếu người chơi không có mặt Khiên nào để tiêu thụ, sát thương giảm một nửa (vẫn dùng được để không kẹt lượt)
        if (!consumedBlockDie)
        {
            raw = Mathf.Max(2, raw / 2);
            Debug.Log("[HeavySlash] Không có mặt Khiên đi kèm -> gây sát thương giảm nửa.");
        }

        int finalDmg = ctx.User != null ? ctx.User.CalculateOutgoingDamage(raw) : raw;
        ctx.Target.TakeDamage(finalDmg);
    }
}

// ─── 3. VAMPIRIC (Epic, 3-4): Gây V sát thương và hồi floor(V/2) HP ──────────
public class VampiricActionStrategy : IDiceAction
{
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        if (ctx.Target == null || !ctx.Target.IsAlive())
        {
            failReason = "Mục tiêu không hợp lệ!";
            return false;
        }
        failReason = null;
        return true;
    }

    public void Execute(DiceActionContext ctx)
    {
        int raw = Mathf.Max(1, ctx.FaceData.valueV);
        int finalDmg = ctx.User != null ? ctx.User.CalculateOutgoingDamage(raw) : raw;
        ctx.Target.TakeDamage(finalDmg);

        if (ctx.User != null)
        {
            int healAmount = Mathf.Max(1, Mathf.FloorToInt(raw * 0.5f));
            ctx.User.Heal(healAmount);
        }
    }
}
