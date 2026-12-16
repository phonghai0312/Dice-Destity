using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// CommandManager — Quản lý Command Stack cho phép Undo các bước kéo thả/sử dụng xúc xắc trước khi bấm End Turn.
/// </summary>
public class CommandManager : MonoBehaviour
{
    private readonly Stack<string> commandStack = new Stack<string>();
    private readonly Stack<CombatCommandRecord> actionRecords = new Stack<CombatCommandRecord>();

    public event Action<int> OnStackCountChanged;

    public int UndoCount => actionRecords.Count;

    /// <summary>Đẩy bản ghi lên đỉnh lịch sử để hành động mới nhất được Undo trước.</summary>
    public void RecordDiceAction(CombatCommandRecord record)
    {
        actionRecords.Push(record);
        commandStack.Push(record.description);
        Debug.Log($"[CommandManager] Đã ghi lệnh: {record.description} (Undo khả dụng: {actionRecords.Count})");
        OnStackCountChanged?.Invoke(actionRecords.Count);
    }

    /// <summary>Lấy và bỏ bản ghi mới nhất; trả về false khi lượt này chưa có lệnh để Undo.</summary>
    public bool TryPopLastDiceAction(out CombatCommandRecord record)
    {
        if (actionRecords.Count > 0)
        {
            record = actionRecords.Pop();
            if (commandStack.Count > 0) commandStack.Pop();
            Debug.Log($"[CommandManager] Hoàn tác (Undo): {record.description} (Còn lại: {actionRecords.Count})");
            OnStackCountChanged?.Invoke(actionRecords.Count);
            return true;
        }

        record = default;
        return false;
    }

    /// <summary>Ghi một chuỗi mô tả vào ngăn xếp chữ của luồng lệnh cũ.</summary>
    public void ExecuteCommand(string command)
    {
        commandStack.Push(command);
        Debug.Log($"[CommandManager] Executed: {command}. Stack count: {commandStack.Count}");
    }

    /// <summary>Bỏ mô tả mới nhất trong luồng lệnh cũ; hàm Undo trong trận dùng TryPopLastDiceAction.</summary>
    public void UndoLastCommand()
    {
        if (commandStack.Count > 0)
        {
            string cmd = commandStack.Pop();
            Debug.Log($"[CommandManager] Undo: {cmd}. Stack count: {commandStack.Count}");
        }
        else
        {
            Debug.Log("[CommandManager] Nothing to undo.");
        }
    }

    /// <summary>Xóa lịch sử để các hành động của hiệp cũ không thể được Undo ở hiệp mới.</summary>
    public void ClearHistory()
    {
        commandStack.Clear();
        actionRecords.Clear();
        OnStackCountChanged?.Invoke(0);
    }

    /// <summary>Khi nhường lượt cho quái, đóng lượt người chơi bằng cách xóa lịch sử Undo.</summary>
    public void EndTurn()
    {
        Debug.Log("[CommandManager] Turn Ended. State transitions to EnemyExecution.");
        ClearHistory();
    }
}
