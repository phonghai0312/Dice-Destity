using UnityEngine;

// ─── 11. MANA SPARK (Common, 1-2): Tích lũy +V Năng lượng ───────────────────
public class ManaSparkActionStrategy : IDiceAction
{
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        failReason = null;
        return ctx.User != null;
    }

    public void Execute(DiceActionContext ctx)
    {
        int energyVal = Mathf.Max(1, ctx.FaceData.valueV);
        ctx.User.AddEnergy(energyVal, skillDiscount: 0);
    }
}

// ─── 12. ARCANE SURGE (Rare, 2-3): Tích lũy +V Năng lượng và +2 Shield ──────
public class ArcaneSurgeActionStrategy : IDiceAction
{
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        failReason = null;
        return ctx.User != null;
    }

    public void Execute(DiceActionContext ctx)
    {
        int energyVal = Mathf.Max(1, ctx.FaceData.valueV);
        ctx.User.AddEnergy(energyVal, skillDiscount: 0);
        ctx.User.AddShield(2, retainHalf: false);
    }
}

// ─── 13. OVERCHARGE (Epic, 4): Tích lũy +4 Năng lượng & Giảm 1 chi phí Skill ─
public class OverchargeActionStrategy : IDiceAction
{
    public bool CanExecute(DiceActionContext ctx, out string failReason)
    {
        failReason = null;
        return ctx.User != null;
    }

    public void Execute(DiceActionContext ctx)
    {
        int energyVal = Mathf.Max(1, ctx.FaceData.valueV);
        ctx.User.AddEnergy(energyVal, skillDiscount: 1);
    }
}
