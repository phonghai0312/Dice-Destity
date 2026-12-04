using System;

/// <summary>
/// Ngữ cảnh thực thi kỹ năng xúc xắc (cho phép kiểm tra/tiêu thụ thêm xúc xắc phụ như Heavy Slash).
/// </summary>
public class DiceActionContext
{
    public BattleEntity User;
    public BattleEntity Target;
    public DiceFaceData FaceData;
    /// <summary>
    /// Callback tùy chọn để kiểm tra và tiêu thụ 1 mặt Khiên chưa dùng trên bàn (dành cho Heavy Slash).
    /// </summary>
    public Func<bool> TryConsumeExtraBlockDie;

    public DiceActionContext(
        BattleEntity user,
        BattleEntity target,
        DiceFaceData faceData,
        Func<bool> tryConsumeExtraBlockDie = null)
    {
        User = user;
        Target = target;
        FaceData = faceData;
        TryConsumeExtraBlockDie = tryConsumeExtraBlockDie;
    }
}

/// <summary>
/// Interface Strategy Pattern cho Kỹ năng Xúc xắc (GDD mục 6: IDiceAction).
/// Mỗi mặt xúc xắc triển khai một Strategy độc lập, loại bỏ switch-case cồng kềnh.
/// </summary>
public interface IDiceAction
{
    bool CanExecute(DiceActionContext context, out string failReason);
    void Execute(DiceActionContext context);
}
