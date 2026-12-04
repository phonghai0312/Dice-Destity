using System;

/// <summary>
/// Snapshot trạng thái của thực thể để phục vụ cơ chế Hoàn tác (Undo - Command Stack) trong GDD mục 2.2 & 3.4.
/// </summary>
[Serializable]
public struct EntityStateSnapshot
{
    public int currentHP;
    public int maxHP;
    public int currentShield;
    public bool retainHalfShieldNextTurn;
    public int poisonStacks;
    public int consecutivePoisonTurns;
    public int burnStacks;
    public int stunStacks;
    public int weakStacks;
    public int bonusAttack;
    public int currentEnergy;
    public int maxEnergy;
    public int nextSkillCostReduction;
}
