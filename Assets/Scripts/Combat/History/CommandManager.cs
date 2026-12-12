using UnityEngine; // Thư viện lõi Unity: cung cấp MonoBehaviour và Debug.Log.
using System.Collections.Generic; // Cung cấp cấu trúc ngăn xếp Stack<T> để triển khai Command Pattern (LIFO).

/// <summary>
/// CommandManager — Quản lý ngăn xếp lệnh (Command Stack) theo cơ chế LIFO,
/// cho phép người chơi Hoàn tác (Undo) các bước kéo thả xúc xắc hoặc dùng kỹ năng trước khi bấm End Turn.
/// </summary>
public class CommandManager : MonoBehaviour
{
    /// <summary>Ngăn xếp lưu trữ lịch sử các hành động đã thực hiện trong lượt hiện tại.</summary>
    private readonly Stack<CombatCommandRecord> actionRecords = new Stack<CombatCommandRecord>();

    /// <summary>Số lượng hành động hiện có thể hoàn tác (Undo) trong lượt.</summary>
    public int UndoCount => actionRecords.Count;

    /// <summary>
    /// Đẩy một bản ghi hành động (kèm snapshot trạng thái trước đó của Hiệp Sĩ & Quái vật) vào ngăn xếp lịch sử.
    /// </summary>
    /// <param name="record">Bản ghi lệnh chiến đấu cần lưu để phục vụ hoàn tác.</param>
    public void RecordDiceAction(CombatCommandRecord record)
    {
        actionRecords.Push(record);
        Debug.Log($"[CommandManager] Đã ghi lệnh: {record.description} (Undo khả dụng: {actionRecords.Count})");
    }

    /// <summary>
    /// Lấy ra (pop) hành động gần nhất khỏi ngăn xếp để hoàn tác.
    /// </summary>
    /// <param name="record">Bản ghi lệnh vừa lấy ra (hoặc default nếu ngăn xếp rỗng).</param>
    /// <returns>True nếu có lệnh để hoàn tác; False nếu lịch sử đang trống.</returns>
    public bool TryPopLastDiceAction(out CombatCommandRecord record)
    {
        if (actionRecords.Count > 0)
        {
            record = actionRecords.Pop();
            Debug.Log($"[CommandManager] Hoàn tác (Undo): {record.description} (Còn lại: {actionRecords.Count})");
            return true;
        }

        record = default;
        return false;
    }

    /// <summary>
    /// Xóa toàn bộ lịch sử hành động hiện tại (dùng khi bắt đầu hiệp mới hoặc chốt lượt).
    /// </summary>
    public void ClearHistory()
    {
        actionRecords.Clear();
    }

    /// <summary>
    /// Chốt lượt hành động của người chơi: ghi log chuyển pha sang EnemyExecution và xóa lịch sử Undo.
    /// </summary>
    public void EndTurn()
    {
        Debug.Log("[CommandManager] Turn Ended. State transitions to EnemyExecution.");
        ClearHistory();
    }
}