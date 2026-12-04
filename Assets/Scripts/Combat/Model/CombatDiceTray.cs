using System.Collections.Generic;

/// <summary>Rolled faces, spent slots and selection order for the current round.</summary>
internal sealed class CombatDiceTray
{
    private DiceFaceData[] faces = new DiceFaceData[0];
    private bool[] used = new bool[0];
    private readonly List<int> selected = new List<int>();

    public IReadOnlyList<int> Selected => selected;
    public bool HasUnused => System.Array.IndexOf(used, false) >= 0;

    public void Initialize(int count)
    {
        faces = new DiceFaceData[count];
        used = new bool[count];
        selected.Clear();
    }

    private bool Contains(int slot) => slot >= 0 && slot < faces.Length;
    public DiceFaceData FaceAt(int slot) => Contains(slot) ? faces[slot] : null;
    public bool IsUsed(int slot) => Contains(slot) && used[slot];
    public bool IsSelected(int slot) => selected.Contains(slot);
    public void SetFace(int slot, DiceFaceData face) => faces[slot] = face;

    public void ToggleSelection(int slot)
    {
        if (!selected.Remove(slot)) selected.Add(slot);
    }

    public void Consume(int slot)
    {
        used[slot] = true;
        selected.Remove(slot);
    }

    public void Restore(int slot)
    {
        if (Contains(slot)) used[slot] = false;
    }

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
