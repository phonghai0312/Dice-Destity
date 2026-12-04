using System.Collections.Generic;

/// <summary>
/// Registry ánh xạ từng DiceSkillKind sang Strategy tương ứng (không cần switch-case ở Controller).
/// </summary>
public static class DiceActionRegistry
{
    private static readonly Dictionary<DiceSkillKind, IDiceAction> strategies =
        new Dictionary<DiceSkillKind, IDiceAction>
        {
            { DiceSkillKind.Strike,      new StrikeActionStrategy() },
            { DiceSkillKind.HeavySlash,  new HeavySlashActionStrategy() },
            { DiceSkillKind.Vampiric,    new VampiricActionStrategy() },
            { DiceSkillKind.Block,       new BlockActionStrategy() },
            { DiceSkillKind.IronWall,    new IronWallActionStrategy() },
            { DiceSkillKind.Regenerate,  new RegenerateActionStrategy() },
            { DiceSkillKind.Purify,      new PurifyActionStrategy() },
            { DiceSkillKind.PoisonSting, new PoisonStingActionStrategy() },
            { DiceSkillKind.ShockStun,   new ShockStunActionStrategy() },
            { DiceSkillKind.Blank,       new BlankActionStrategy() },
            { DiceSkillKind.ManaSpark,   new ManaSparkActionStrategy() },
            { DiceSkillKind.ArcaneSurge, new ArcaneSurgeActionStrategy() },
            { DiceSkillKind.Overcharge,  new OverchargeActionStrategy() },
            { DiceSkillKind.Ignite,      new IgniteActionStrategy() }
        };

    public static IDiceAction GetStrategy(DiceFaceData faceData)
    {
        if (faceData == null) return strategies[DiceSkillKind.Blank];
        DiceSkillKind kind = faceData.GetResolvedSkillKind();
        if (strategies.TryGetValue(kind, out IDiceAction action))
        {
            return action;
        }
        return strategies[DiceSkillKind.Strike];
    }
}
