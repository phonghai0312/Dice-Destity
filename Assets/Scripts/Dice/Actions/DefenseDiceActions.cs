using UnityEngine;

// ─── 4. BLOCK (Common, 2-5): Cộng V điểm vào Shield (cộng dồn qua các lượt) ──
public class BlockActionStrategy : IDiceAction
{
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        failReason = null;
        return ctx.User != null;
    }

    public void Execute(DiceActionContext ctx)
    {
        int shieldVal = Mathf.Max(1, ctx.FaceData.valueV);
        ctx.User.AddShield(shieldVal);
    }
}

// ─── 5. IRON WALL (Rare, 4): Cộng V Shield (thưởng thêm +2 Giáp nếu đang có sẵn Giáp) ─
public class IronWallActionStrategy : IDiceAction
{
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        failReason = null;
        return ctx.User != null;
    }

    public void Execute(DiceActionContext ctx)
    {
        int shieldVal = Mathf.Max(1, ctx.FaceData.valueV);
        int fortifyBonus = ctx.User.CurrentShield > 0 ? 2 : 0;
        ctx.User.AddShield(shieldVal + fortifyBonus);
    }
}

// ─── 6. REGENERATE (Common, 2-4): Hồi V điểm HP, không vượt HP_max ──────────
public class RegenerateActionStrategy : IDiceAction
{
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        failReason = null;
        return ctx.User != null;
    }

    public void Execute(DiceActionContext ctx)
    {
        int healVal = Mathf.Max(1, ctx.FaceData.valueV);
        ctx.User.Heal(healVal);
    }
}

// ─── 7. PURIFY (Rare, 0): Giải trừ toàn bộ hiệu ứng bất lợi ─────────────────
public class PurifyActionStrategy : IDiceAction
{
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        failReason = null;
        return ctx.User != null;
    }

    public void Execute(DiceActionContext ctx)
    {
        ctx.User.Purify();
        if (ctx.FaceData.valueV > 0)
        {
            ctx.User.Heal(ctx.FaceData.valueV);
        }
    }
}
