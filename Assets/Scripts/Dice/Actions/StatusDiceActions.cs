using UnityEngine;

// ─── 8. POISON STING (Rare, 2-3): Gây 1 dmg và cộng V stack Poison ──────────
public class PoisonStingActionStrategy : IDiceAction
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
        int stacks = Mathf.Max(1, ctx.FaceData.valueV);
        ctx.Target.TakeDamage(1);
        if (ctx.Target.IsAlive())
        {
            ctx.Target.AddPoison(stacks);
        }
    }
}

// ─── 9. SHOCK / STUN (Epic, 1): Đặt Choáng, vô hiệu hóa Intent địch lượt kế ──
public class ShockStunActionStrategy : IDiceAction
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
        int stunCount = Mathf.Max(1, ctx.FaceData.valueV);
        ctx.Target.AddStun(stunCount);
    }
}

// ─── 10. BLANK / MISS (Common, 0): Không tạo hiệu ứng ───────────────────────
public class BlankActionStrategy : IDiceAction
{
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        failReason = null;
        return true;
    }

    public void Execute(DiceActionContext ctx)
    {
        Debug.Log("[DiceAction] Mặt Blank (Miss) — Không tạo hiệu ứng.");
    }
}

// ─── 14. IGNITE (Rare, 2-3): Gây V sát thương và áp +V tầng Thiêu đốt vào mục tiêu ──
public class IgniteActionStrategy : IDiceAction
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
        ctx.Target.AddBurn(raw);
    }
}
