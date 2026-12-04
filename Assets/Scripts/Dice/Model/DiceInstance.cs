using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// DiceInstance — Mô hình một viên xúc xắc lục diện (đúng 6 mặt) theo GDD mục 3.1 & 3.2.
/// </summary>
[Serializable]
public class DiceInstance
{
    public const int FACES_COUNT = 6;

    public string diceName = "Xúc Xắc Vận Mệnh";
    public DiceFaceData[] faces = new DiceFaceData[FACES_COUNT];
    public bool[] slotLocked = new bool[FACES_COUNT];

    [NonSerialized] public int currentRolledFaceIndex = 0;
    [NonSerialized] public bool isSelectedForReroll = false;
    [NonSerialized] public bool isConsumedThisTurn = false;

    public DiceFaceData CurrentRolledFace
    {
        get
        {
            if (faces == null || faces.Length == 0) return null;
            int idx = Mathf.Clamp(currentRolledFaceIndex, 0, faces.Length - 1);
            return faces[idx];
        }
    }

    public DiceInstance(string name, DiceFaceData[] initialFaces, bool[] lockedSlots = null)
    {
        diceName = name;
        faces = new DiceFaceData[FACES_COUNT];
        slotLocked = new bool[FACES_COUNT];

        if (initialFaces != null)
        {
            for (int i = 0; i < FACES_COUNT && i < initialFaces.Length; i++)
            {
                faces[i] = initialFaces[i];
            }
        }

        if (lockedSlots != null)
        {
            for (int i = 0; i < FACES_COUNT && i < lockedSlots.Length; i++)
            {
                slotLocked[i] = lockedSlots[i];
            }
        }
        else
        {
            // Mặc định: Ban đầu 4 mặt khả dụng (0..3), 2 mặt còn lại (4..5) bị khoá
            slotLocked[4] = true;
            slotLocked[5] = true;
        }
    }

    public bool IsSlotLocked(int slotIndex)
    {
        if (slotLocked == null || slotLocked.Length < FACES_COUNT)
        {
            bool[] newLocked = new bool[FACES_COUNT];
            if (slotLocked != null)
            {
                for (int i = 0; i < slotLocked.Length && i < FACES_COUNT; i++)
                    newLocked[i] = slotLocked[i];
            }
            slotLocked = newLocked;
        }
        if (slotIndex < 0 || slotIndex >= FACES_COUNT) return false;
        return slotLocked[slotIndex];
    }

    public void UnlockSlot(int slotIndex)
    {
        if (slotIndex >= 0 && slotIndex < FACES_COUNT)
        {
            if (slotLocked == null || slotLocked.Length < FACES_COUNT)
                IsSlotLocked(slotIndex);

            slotLocked[slotIndex] = false;
            if (faces[slotIndex] == null)
            {
                faces[slotIndex] = DiceFaceData.CreateRuntimeFace("Trống", DiceFaceType.Special, DiceSkillKind.Blank, 0, DiceFaceRarity.Common);
            }
        }
    }

    public int GetUnlockedSlotCount()
    {
        int count = 0;
        for (int i = 0; i < FACES_COUNT; i++)
        {
            if (!IsSlotLocked(i)) count++;
        }
        return count;
    }

    public int CountFaceKind(DiceSkillKind kind)
    {
        int count = 0;
        for (int i = 0; i < FACES_COUNT; i++)
        {
            if (!IsSlotLocked(i) && faces[i] != null && faces[i].GetResolvedSkillKind() == kind)
                count++;
        }
        return count;
    }

    public bool CanEquipFace(int targetSlot, DiceSkillKind newKind, out string reason)
    {
        if (targetSlot < 0 || targetSlot >= FACES_COUNT)
        {
            reason = "Vị trí ô không hợp lệ!";
            return false;
        }
        if (IsSlotLocked(targetSlot))
        {
            reason = "Ô này đang bị khóa! Vượt ải để mở khóa.";
            return false;
        }
        if (newKind == DiceSkillKind.Blank)
        {
            reason = "";
            return true;
        }

        DiceFaceData currentFace = faces[targetSlot];
        DiceSkillKind currentKind = currentFace != null ? currentFace.GetResolvedSkillKind() : DiceSkillKind.Blank;

        // Nếu thay thế vào ô đang chứa chính loại mặt này (ví dụ đè cấp cao hơn lên cùng loại), số lượng không tăng
        if (currentKind == newKind)
        {
            reason = "";
            return true;
        }

        int currentCountOfNewKind = CountFaceKind(newKind);
        if (currentCountOfNewKind >= 2)
        {
            reason = $"Mỗi viên xúc xắc chỉ được gắn tối đa 2 mặt cùng loại ({newKind})!";
            return false;
        }

        reason = "";
        return true;
    }

    /// <summary>
    /// Tung ngẫu nhiên trên cả 6 mặt của viên xúc xắc (bao gồm cả các mặt Trống bị khoá nếu chưa mở khoá & rèn đè).
    /// </summary>
    public DiceFaceData Roll()
    {
        List<int> availableIndices = new List<int>();
        for (int i = 0; i < FACES_COUNT; i++)
        {
            if (faces[i] != null)
            {
                availableIndices.Add(i);
            }
        }

        if (availableIndices.Count > 0)
        {
            currentRolledFaceIndex = availableIndices[UnityEngine.Random.Range(0, availableIndices.Count)];
        }
        else
        {
            currentRolledFaceIndex = 0;
        }

        isSelectedForReroll = false;
        isConsumedThisTurn = false;
        return CurrentRolledFace;
    }

    /// <summary>
    /// Rèn đè 1 mặt mới lên 1 mặt cũ của viên xúc xắc.
    /// Tuân thủ quy tắc: Không rèn vào ô bị khoá & Tối đa 2 mặt cùng loại/viên.
    /// </summary>
    public bool ReplaceFace(int slotIndex, DiceFaceData newFace)
    {
        if (newFace == null || slotIndex < 0 || slotIndex >= FACES_COUNT)
        {
            return false;
        }
        string reason;
        if (!CanEquipFace(slotIndex, newFace.GetResolvedSkillKind(), out reason))
        {
            Debug.LogWarning($"[DiceInstance] Không thể rèn đè vào ô #{slotIndex}: {reason}");
            return false;
        }

        faces[slotIndex] = newFace;
        return true;
    }
}
