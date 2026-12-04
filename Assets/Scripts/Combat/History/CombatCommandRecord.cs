using System;

/// <summary>
/// Bản ghi một lệnh sử dụng xúc xắc trong pha PlayerAction để phục vụ hoàn tác (Undo - GDD 2.2 & 3.4).
/// </summary>
[Serializable]
public struct CombatCommandRecord
{
    public string description;
    public int primaryDiceSlotIndex;
    public int extraConsumedSlotIndex;
    public EntityStateSnapshot playerBefore;
    public EntityStateSnapshot enemyBefore;
}
