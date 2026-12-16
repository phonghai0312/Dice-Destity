using System.Collections.Generic;

/// <summary>Rolled faces, spent slots and selection order for the current round.</summary>
internal sealed class CombatDiceTray
{
    private DiceFaceData[] faces = new DiceFaceData[0];
    private bool[] used = new bool[0];
    private readonly List<int> selected = new List<int>();

    public IReadOnlyList<int> Selected => selected;
    public bool HasUnused => System.Array.IndexOf(used, false) >= 0;

    /// <summary>Tạo các ô khay và xóa lựa chọn cũ khi thiết lập trận.</summary>
    public void Initialize(int count)
    {
        faces = new DiceFaceData[count];
        used = new bool[count];
        selected.Clear();
    }

    /// <summary>Kiểm tra chỉ số có trỏ tới một ô tồn tại trên khay hay không.</summary>
    private bool Contains(int slot) => slot >= 0 && slot < faces.Length;
    /// <summary>Đọc mặt đang nằm trong ô; trả về null nếu chỉ số ở ngoài khay.</summary>
    public DiceFaceData FaceAt(int slot) => Contains(slot) ? faces[slot] : null;
    /// <summary>Kiểm tra viên đã bị tiêu thụ trong hiệp hiện tại hay chưa.</summary>
    public bool IsUsed(int slot) => Contains(slot) && used[slot];
    /// <summary>Kiểm tra viên có trong danh sách người chơi đang chọn hay không.</summary>
    public bool IsSelected(int slot) => selected.Contains(slot);
    /// <summary>Ghi kết quả gieo vào ô tương ứng trên khay.</summary>
    public void SetFace(int slot, DiceFaceData face) => faces[slot] = face;

    /// <summary>Bấm lại một viên đã chọn để bỏ chọn; viên mới được thêm vào cuối danh sách.</summary>
    public void ToggleSelection(int slot)
    {
        if (!selected.Remove(slot)) selected.Add(slot);
    }

    /// <summary>Đánh dấu ô đã dùng và bỏ chọn ô đó để không dùng hai lần.</summary>
    public void Consume(int slot)
    {
        used[slot] = true;
        selected.Remove(slot);
    }

    /// <summary>Mở lại ô đã dùng khi Undo; bỏ qua chỉ số không đại diện cho ô nào.</summary>
    public void Restore(int slot)
    {
        if (Contains(slot)) used[slot] = false;
    }

    /// <summary>Đầu hiệp gieo toàn khay; khi gieo lại, ưu tiên các ô đang chọn rồi mới xét toàn bộ ô chưa dùng nếu chưa chọn ô nào.</summary>
    public List<int> PrepareRoll(bool reroll)
    {
        if (!reroll) System.Array.Clear(used, 0, used.Length);
        var slots = new List<int>();
        if (reroll && selected.Count > 0)
        {
            foreach (int slot in selected)
                if (!used[slot]) slots.Add(slot);
        }
        else
        {
            for (int slot = 0; slot < faces.Length; slot++)
                if (!used[slot]) slots.Add(slot);
        }
        selected.Clear();
        return slots;
    }

    /// <summary>Tìm một viên khiên chưa dùng để trả chi phí phụ cho Trọng Kích, rồi trả chỉ số ô để Undo.</summary>
    public bool TryConsumeUnusedBlockSlot(int excludeSlotIndex, out int consumedSlotIndex)
    {
        consumedSlotIndex = -1;
        for (int i = 0; i < faces.Length; i++)
        {
            if (i == excludeSlotIndex || used[i] || faces[i] == null) continue;
            DiceSkillKind kind = faces[i].GetResolvedSkillKind();
            if (kind == DiceSkillKind.Block || kind == DiceSkillKind.IronWall)
            {
                Consume(i);
                consumedSlotIndex = i;
                return true;
            }
        }
        return false;
    }
}
