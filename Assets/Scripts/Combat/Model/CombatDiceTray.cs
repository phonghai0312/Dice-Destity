using System.Collections.Generic; // Cung cấp List<T> và IReadOnlyList<T> để quản lý thứ tự ô xúc xắc được chọn và danh sách ô cần gieo.

/// <summary>
/// Lớp mô hình trạng thái khay xúc xắc trong một hiệp đấu (CombatDiceTray).
/// Lưu trữ mặt xúc xắc đã gieo của từng ô, trạng thái đã sử dụng và thứ tự các ô đang được người chơi chọn.
/// </summary>
internal sealed class CombatDiceTray
{
    /// <summary>Mảng chứa dữ liệu mặt xúc xắc hiện tại của từng ô trên khay.</summary>
    private DiceFaceData[] faces = new DiceFaceData[0];

    /// <summary>Mảng cờ đánh dấu ô xúc xắc tương ứng đã được sử dụng trong lượt này hay chưa.</summary>
    private bool[] used = new bool[0];

    /// <summary>Danh sách chỉ số các ô xúc xắc đang được người chơi click chọn (giữ nguyên thứ tự chọn).</summary>
    private readonly List<int> selected = new List<int>();

    /// <summary>Bộ đệm tái sử dụng lưu danh sách chỉ số các ô cần gieo khi gọi PrepareRoll (tránh cấp phát rác).</summary>
    private readonly List<int> rollBuffer = new List<int>();

    /// <summary>Danh sách chỉ đọc các chỉ số ô xúc xắc đang được chọn.</summary>
    public IReadOnlyList<int> Selected => selected;

    /// <summary>Kiểm tra xem trên khay vẫn còn ít nhất một viên xúc xắc chưa được sử dụng hay không.</summary>
    public bool HasUnused => System.Array.IndexOf(used, false) >= 0;

    /// <summary>
    /// Khởi tạo lại khay xúc xắc với số lượng ô cố định, đặt lại toàn bộ trạng thái mặt, đã dùng và danh sách chọn.
    /// </summary>
    /// <param name="count">Tổng số ô xúc xắc trên khay.</param>
    public void Initialize(int count)
    {
        faces = new DiceFaceData[count];
        used = new bool[count];
        selected.Clear();
    }

    /// <summary>
    /// Kiểm tra chỉ số ô xúc xắc có nằm trong phạm vi hợp lệ của khay hay không.
    /// </summary>
    /// <param name="slot">Chỉ số ô cần kiểm tra.</param>
    /// <returns>True nếu chỉ số nằm trong [0, faces.Length - 1].</returns>
    private bool Contains(int slot) => slot >= 0 && slot < faces.Length;

    /// <summary>
    /// Lấy dữ liệu mặt xúc xắc hiện tại ở ô chỉ định.
    /// </summary>
    /// <param name="slot">Chỉ số ô xúc xắc.</param>
    /// <returns>Đối tượng DiceFaceData tại ô đó, hoặc null nếu chỉ số không hợp lệ.</returns>
    public DiceFaceData FaceAt(int slot) => Contains(slot) ? faces[slot] : null;

    /// <summary>
    /// Kiểm tra ô xúc xắc chỉ định đã được tiêu thụ (sử dụng) trong lượt này hay chưa.
    /// </summary>
    /// <param name="slot">Chỉ số ô xúc xắc.</param>
    /// <returns>True nếu ô hợp lệ và đã được sử dụng.</returns>
    public bool IsUsed(int slot) => Contains(slot) && used[slot];

    /// <summary>
    /// Kiểm tra ô xúc xắc chỉ định hiện có nằm trong danh sách đang chọn hay không.
    /// </summary>
    /// <param name="slot">Chỉ số ô xúc xắc.</param>
    /// <returns>True nếu ô đang được chọn.</returns>
    public bool IsSelected(int slot) => selected.Contains(slot);

    /// <summary>
    /// Gán kết quả mặt xúc xắc mới vào một ô trên khay.
    /// </summary>
    /// <param name="slot">Chỉ số ô xúc xắc.</param>
    /// <param name="face">Mặt xúc xắc vừa gieo ra.</param>
    public void SetFace(int slot, DiceFaceData face)
    {
        if (Contains(slot)) faces[slot] = face;
    }

    /// <summary>
    /// Đảo trạng thái chọn/bỏ chọn của một ô xúc xắc chưa sử dụng.
    /// </summary>
    /// <param name="slot">Chỉ số ô xúc xắc cần bật/tắt chọn.</param>
    public void ToggleSelection(int slot)
    {
        if (!Contains(slot) || used[slot]) return;
        // Nếu đã có trong danh sách thì xóa đi; nếu chưa có thì thêm vào cuối danh sách
        if (!selected.Remove(slot)) selected.Add(slot);
    }

    /// <summary>
    /// Đánh dấu một ô xúc xắc đã được sử dụng và tự động bỏ chọn ô đó.
    /// </summary>
    /// <param name="slot">Chỉ số ô xúc xắc cần tiêu thụ.</param>
    public void Consume(int slot)
    {
        if (!Contains(slot)) return;
        used[slot] = true;
        selected.Remove(slot);
    }

    /// <summary>
    /// Khôi phục trạng thái chưa sử dụng cho một ô xúc xắc (dùng khi Hoàn tác / Undo).
    /// </summary>
    /// <param name="slot">Chỉ số ô xúc xắc cần khôi phục.</param>
    public void Restore(int slot)
    {
        if (Contains(slot)) used[slot] = false;
    }

    /// <summary>
    /// Chuẩn bị danh sách chỉ số các ô xúc xắc sẽ tham gia gieo lượt này.
    /// - Nếu là gieo đầu hiệp (<paramref name="reroll"/> = false): đặt lại toàn bộ trạng thái đã dùng và gieo tất cả ô.
    /// - Nếu là gieo lại (<paramref name="reroll"/> = true): gieo các ô đang được chọn (nếu có), ngược lại gieo toàn bộ ô chưa dùng.
    /// </summary>
    /// <param name="reroll">True nếu là thao tác Re-roll giữa lượt; False nếu là gieo mới đầu hiệp.</param>
    /// <returns>Danh sách chỉ số các ô cần gieo (tham chiếu tới rollBuffer nội bộ).</returns>
    public List<int> PrepareRoll(bool reroll)
    {
        // Đầu hiệp mới thì xóa cờ đã dùng của mọi ô
        if (!reroll) System.Array.Clear(used, 0, used.Length);
        rollBuffer.Clear();

        if (reroll && selected.Count > 0)
        {
            // Khi Re-roll có chọn cụ thể: chỉ gieo lại các ô được chọn mà chưa sử dụng
            for (int i = 0; i < selected.Count; i++)
            {
                int slot = selected[i];
                if (Contains(slot) && !used[slot]) rollBuffer.Add(slot);
            }
        }
        else
        {
            // Gieo toàn bộ các ô chưa sử dụng trên khay
            for (int slot = 0; slot < faces.Length; slot++)
                if (!used[slot]) rollBuffer.Add(slot);
        }

        // Xóa danh sách chọn sau khi đã chốt các ô cần gieo
        selected.Clear();
        return rollBuffer;
    }

    /// <summary>
    /// Tìm và tiêu thụ tự động 1 ô xúc xắc phòng thủ (Block hoặc IronWall) chưa sử dụng khác với ô đang xét.
    /// Thường dùng làm điều kiện phụ trợ (hy sinh 1 viên khiên) cho một số kỹ năng đặc biệt.
    /// </summary>
    /// <param name="excludeSlotIndex">Chỉ số ô xúc xắc cần loại trừ (ô đang được kích hoạt).</param>
    /// <param name="consumedSlotIndex">Trả ra chỉ số ô Block/IronWall vừa bị tiêu thụ (-1 nếu không tìm thấy).</param>
    /// <returns>True nếu tìm thấy và tiêu thụ thành công 1 ô phòng thủ; ngược lại False.</returns>
    public bool TryConsumeUnusedBlockSlot(int excludeSlotIndex, out int consumedSlotIndex)
    {
        consumedSlotIndex = -1;
        for (int i = 0; i < faces.Length; i++)
        {
            // Bỏ qua ô đang loại trừ, ô đã dùng hoặc ô rỗng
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