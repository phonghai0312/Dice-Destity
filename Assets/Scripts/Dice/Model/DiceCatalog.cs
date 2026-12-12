using UnityEngine; // Cung cấp RuntimeInitializeOnLoadMethod, UnityEngine.Random và UnityEngine.Object.Destroy
using System; // Cung cấp các kiểu cơ bản của .NET (giữ sẵn cho mở rộng)
using System.Collections.Generic; // Cung cấp lớp List<T> để quản lý tập hợp xúc xắc và mặt xúc xắc

/// <summary>
/// DiceCatalog — Lớp tĩnh cung cấp dữ liệu mẫu khởi tạo: bộ túi xúc xắc cơ bản (Starter Dice Bag),
/// kho mặt dự trữ ban đầu, phần thưởng sau khi vượt ải và danh mục toàn bộ mặt xúc xắc chuẩn GDD.
/// </summary>
public static class DiceCatalog
{
    /// <summary>
    /// Bộ nhớ đệm (cache) lưu danh sách mặt xúc xắc phần thưởng dùng trong Xưởng Rèn để tránh tạo lại nhiều lần.
    /// </summary>
    private static List<DiceFaceData> cachedRewardPool;

    /// <summary>
    /// Bộ nhớ đệm (cache) lưu danh sách các mặt xúc xắc chuẩn không trùng lặp dùng cho Bách Khoa Xúc Xắc (Codex).
    /// </summary>
    private static List<DiceFaceData> cachedCanonicalFaces;

    /// <summary>
    /// Tự động đặt lại các bộ nhớ đệm tĩnh khi Unity khởi chạy lại phiên chơi (hỗ trợ Enter Play Mode không Domain Reload).
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCaches()
    {
        cachedRewardPool = null;
        cachedCanonicalFaces = null;
    }

    /// <summary>
    /// Tạo bộ 3 viên xúc xắc khởi đầu chuẩn New Game theo GDD:
    /// - Chỉ bao gồm 4 hệ cơ bản: Tấn công (Strike), Giáp (Block), Hồi máu (Regenerate), Năng lượng (Mana Spark).
    /// - Mỗi viên ban đầu chỉ mở 4 mặt (ô 0..3), 2 mặt còn lại (ô 4..5) là mặt Trống đang bị khóa.
    /// - Mỗi loại mặt xuất hiện tối đa 2 lần trên cùng 1 viên.
    /// </summary>
    /// <returns>Danh sách gồm 3 <see cref="DiceInstance"/> khởi đầu cho người chơi.</returns>
    public static List<DiceInstance> CreateStarterDiceBag()
    {
        // Khởi tạo danh sách túi chứa đúng 3 viên và mảng đánh dấu khóa ô #5, #6 (chỉ số 4, 5)
        List<DiceInstance> bag = new List<DiceInstance>(3);
        bool[] locked4and5 = new bool[] { false, false, false, false, true, true };

        // Viên 1: Xúc Xắc Chiến Binh (2 Công, 1 Thủ, 1 Năng lượng, 2 Ô Khoá)
        bag.Add(new DiceInstance("Xúc Xắc Chiến Binh", new DiceFaceData[]
        {
            DiceFaceData.CreateRuntimeFace("Strike",     DiceFaceType.Attack,  DiceSkillKind.Strike,    3, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Strike",     DiceFaceType.Attack,  DiceSkillKind.Strike,    3, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Block",      DiceFaceType.Defend,  DiceSkillKind.Block,     3, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Mana Spark", DiceFaceType.Energy,  DiceSkillKind.ManaSpark, 1, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Trống",      DiceFaceType.Special, DiceSkillKind.Blank,     0, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Trống",      DiceFaceType.Special, DiceSkillKind.Blank,     0, DiceFaceRarity.Common, null, null, 1)
        }, locked4and5));

        // Viên 2: Xúc Xắc Hộ Vệ (2 Thủ, 1 Công, 1 Hồi máu, 2 Ô Khoá)
        bag.Add(new DiceInstance("Xúc Xắc Hộ Vệ", new DiceFaceData[]
        {
            DiceFaceData.CreateRuntimeFace("Block",      DiceFaceType.Defend,  DiceSkillKind.Block,      3, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Block",      DiceFaceType.Defend,  DiceSkillKind.Block,      3, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Strike",     DiceFaceType.Attack,  DiceSkillKind.Strike,     3, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Regenerate", DiceFaceType.Heal,    DiceSkillKind.Regenerate, 2, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Trống",      DiceFaceType.Special, DiceSkillKind.Blank,      0, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Trống",      DiceFaceType.Special, DiceSkillKind.Blank,      0, DiceFaceRarity.Common, null, null, 1)
        }, locked4and5));

        // Viên 3: Xúc Xắc Cân Bằng (1 Công, 1 Thủ, 1 Hồi máu, 1 Năng lượng, 2 Ô Khoá)
        bag.Add(new DiceInstance("Xúc Xắc Cân Bằng", new DiceFaceData[]
        {
            DiceFaceData.CreateRuntimeFace("Strike",     DiceFaceType.Attack,  DiceSkillKind.Strike,     3, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Block",      DiceFaceType.Defend,  DiceSkillKind.Block,      3, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Regenerate", DiceFaceType.Heal,    DiceSkillKind.Regenerate, 2, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Mana Spark", DiceFaceType.Energy,  DiceSkillKind.ManaSpark,  1, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Trống",      DiceFaceType.Special, DiceSkillKind.Blank,      0, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Trống",      DiceFaceType.Special, DiceSkillKind.Blank,      0, DiceFaceRarity.Common, null, null, 1)
        }, locked4and5));

        return bag;
    }

    /// <summary>
    /// Tạo kho mặt dự trữ khởi đầu (Starter Reserve Pool) khi bắt đầu New Game.
    /// Chỉ gồm 4 hệ cơ bản và cho sẵn 2 mặt Strike Lv.1 để người chơi có thể thử nghiệm tính năng Cường Hóa ngay từ đầu.
    /// </summary>
    /// <returns>Danh sách các <see cref="DiceFaceData"/> dự trữ ban đầu.</returns>
    public static List<DiceFaceData> CreateStarterReservePool()
    {
        return new List<DiceFaceData>
        {
            DiceFaceData.CreateRuntimeFace("Strike",     DiceFaceType.Attack, DiceSkillKind.Strike,     3, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Strike",     DiceFaceType.Attack, DiceSkillKind.Strike,     3, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Block",      DiceFaceType.Defend, DiceSkillKind.Block,      3, DiceFaceRarity.Common, null, null, 1),
            DiceFaceData.CreateRuntimeFace("Mana Spark", DiceFaceType.Energy, DiceSkillKind.ManaSpark,  1, DiceFaceRarity.Common, null, null, 1)
        };
    }

    /// <summary>
    /// Sinh ngẫu nhiên danh sách phần thưởng mặt xúc xắc sau khi vượt ải để người chơi chọn 1 trong số đó.
    /// - Ải 1 xong: Cung cấp mặt nâng cấp Lv.2 của Công/Thủ/Hồi/Năng lượng và bắt đầu xuất hiện Độc/Lửa.
    /// - Từ Ải 2 trở đi: Cung cấp mặt Lv.3 và các kỹ năng Hiếm/Sử thi (Heavy Slash, Iron Wall, Vampiric, Shock).
    /// </summary>
    /// <param name="clearedStage">Số thứ tự ải vừa vượt qua.</param>
    /// <param name="count">Số lượng lựa chọn phần thưởng cần rút ngẫu nhiên (mặc định 3).</param>
    /// <returns>Danh sách <paramref name="count"/> mặt xúc xắc ngẫu nhiên không trùng nhau.</returns>
    public static List<DiceFaceData> RollStageRewardOptions(int clearedStage, int count = 3)
    {
        // Xây dựng bể phần thưởng phù hợp với tiến độ ải vừa hoàn thành
        List<DiceFaceData> rewardPool = new List<DiceFaceData>();

        if (clearedStage <= 1)
        {
            rewardPool.Add(DiceFaceData.CreateRuntimeFace("Strike Lv.2",     DiceFaceType.Attack,  DiceSkillKind.Strike,     5, DiceFaceRarity.Rare,   null, null, 2));
            rewardPool.Add(DiceFaceData.CreateRuntimeFace("Block Lv.2",      DiceFaceType.Defend,  DiceSkillKind.Block,      5, DiceFaceRarity.Rare,   null, null, 2));
            rewardPool.Add(DiceFaceData.CreateRuntimeFace("Regenerate Lv.2", DiceFaceType.Heal,    DiceSkillKind.Regenerate, 4, DiceFaceRarity.Rare,   null, null, 2));
            rewardPool.Add(DiceFaceData.CreateRuntimeFace("Mana Spark Lv.2", DiceFaceType.Energy,  DiceSkillKind.ManaSpark,  2, DiceFaceRarity.Rare,   null, null, 2));
            rewardPool.Add(DiceFaceData.CreateRuntimeFace("Poison Sting",    DiceFaceType.Status,  DiceSkillKind.PoisonSting,2, DiceFaceRarity.Rare,   null, null, 1));
            rewardPool.Add(DiceFaceData.CreateRuntimeFace("Ignite",          DiceFaceType.Status,  DiceSkillKind.Ignite,     2, DiceFaceRarity.Rare,   null, null, 1));
        }
        else
        {
            rewardPool.Add(DiceFaceData.CreateRuntimeFace("Heavy Slash",     DiceFaceType.Attack,  DiceSkillKind.HeavySlash, 7, DiceFaceRarity.Rare,   null, null, 1));
            rewardPool.Add(DiceFaceData.CreateRuntimeFace("Iron Wall",       DiceFaceType.Defend,  DiceSkillKind.IronWall,   4, DiceFaceRarity.Rare,   null, null, 1));
            rewardPool.Add(DiceFaceData.CreateRuntimeFace("Vampiric",        DiceFaceType.Attack,  DiceSkillKind.Vampiric,   4, DiceFaceRarity.Epic,   null, null, 1));
            rewardPool.Add(DiceFaceData.CreateRuntimeFace("Shock / Stun",    DiceFaceType.Status,  DiceSkillKind.ShockStun,  1, DiceFaceRarity.Epic,   null, null, 1));
            rewardPool.Add(DiceFaceData.CreateRuntimeFace("Arcane Surge",    DiceFaceType.Energy,  DiceSkillKind.ArcaneSurge,3, DiceFaceRarity.Rare,   null, null, 1));
            rewardPool.Add(DiceFaceData.CreateRuntimeFace("Strike Lv.3",     DiceFaceType.Attack,  DiceSkillKind.Strike,     8, DiceFaceRarity.Epic,   null, null, 3));
            rewardPool.Add(DiceFaceData.CreateRuntimeFace("Block Lv.3",      DiceFaceType.Defend,  DiceSkillKind.Block,      8, DiceFaceRarity.Epic,   null, null, 3));
        }

        // Rút ngẫu nhiên không hoàn lại để đảm bảo các lựa chọn không bị trùng lặp
        List<DiceFaceData> picked = new List<DiceFaceData>();
        for (int i = 0; i < count && rewardPool.Count > 0; i++)
        {
            int rIdx = UnityEngine.Random.Range(0, rewardPool.Count);
            picked.Add(rewardPool[rIdx]);
            rewardPool.RemoveAt(rIdx);
        }
        // Dọn các ScriptableObject không được chọn để tránh rò rỉ bộ nhớ
        for (int i = 0; i < rewardPool.Count; i++)
        {
            if (rewardPool[i] != null) UnityEngine.Object.Destroy(rewardPool[i]);
        }
        return picked;
    }

    /// <summary>
    /// Lấy danh sách đầy đủ các mặt xúc xắc nâng cấp dùng làm bể phần thưởng trong Xưởng Rèn (được cache lại).
    /// </summary>
    /// <returns>Danh sách <see cref="DiceFaceData"/> dùng cho bể phần thưởng Lò Rèn.</returns>
    public static List<DiceFaceData> GetForgeRewardPool()
    {
        // Trả về ngay nếu bộ nhớ đệm đã được khởi tạo trước đó
        if (cachedRewardPool != null && cachedRewardPool.Count > 0)
        {
            return cachedRewardPool;
        }

        // Khởi tạo bể phần thưởng gồm các biến thể kỹ năng chuẩn GDD
        cachedRewardPool = new List<DiceFaceData>
        {
            DiceFaceData.CreateRuntimeFace("Heavy Slash",  DiceFaceType.Attack, DiceSkillKind.HeavySlash,  7, DiceFaceRarity.Rare),
            DiceFaceData.CreateRuntimeFace("Heavy Slash",  DiceFaceType.Attack, DiceSkillKind.HeavySlash,  8, DiceFaceRarity.Rare),
            DiceFaceData.CreateRuntimeFace("Vampiric",     DiceFaceType.Attack, DiceSkillKind.Vampiric,    4, DiceFaceRarity.Epic),
            DiceFaceData.CreateRuntimeFace("Iron Wall",    DiceFaceType.Defend, DiceSkillKind.IronWall,    4, DiceFaceRarity.Rare),
            DiceFaceData.CreateRuntimeFace("Block",        DiceFaceType.Defend, DiceSkillKind.Block,       5, DiceFaceRarity.Common),
            DiceFaceData.CreateRuntimeFace("Regenerate",   DiceFaceType.Heal,   DiceSkillKind.Regenerate,  4, DiceFaceRarity.Common),
            DiceFaceData.CreateRuntimeFace("Purify",       DiceFaceType.Heal,   DiceSkillKind.Purify,      0, DiceFaceRarity.Rare),
            DiceFaceData.CreateRuntimeFace("Poison Sting", DiceFaceType.Status, DiceSkillKind.PoisonSting, 3, DiceFaceRarity.Rare),
            DiceFaceData.CreateRuntimeFace("Shock / Stun", DiceFaceType.Status, DiceSkillKind.ShockStun,   1, DiceFaceRarity.Epic),
            DiceFaceData.CreateRuntimeFace("Strike",       DiceFaceType.Attack, DiceSkillKind.Strike,      4, DiceFaceRarity.Common),
            DiceFaceData.CreateRuntimeFace("Mana Spark",   DiceFaceType.Energy, DiceSkillKind.ManaSpark,   2, DiceFaceRarity.Common),
            DiceFaceData.CreateRuntimeFace("Arcane Surge", DiceFaceType.Energy, DiceSkillKind.ArcaneSurge, 3, DiceFaceRarity.Rare),
            DiceFaceData.CreateRuntimeFace("Overcharge",   DiceFaceType.Energy, DiceSkillKind.Overcharge,  4, DiceFaceRarity.Epic),
            DiceFaceData.CreateRuntimeFace("Ignite",       DiceFaceType.Status, DiceSkillKind.Ignite,      3, DiceFaceRarity.Rare)
        };

        return cachedRewardPool;
    }

    /// <summary>
    /// Lấy danh sách chuẩn tất cả các mặt xúc xắc (không trùng lặp) dùng cho Bách Khoa Xúc Xắc (Codex), có bộ nhớ đệm.
    /// </summary>
    /// <returns>Danh sách <see cref="DiceFaceData"/> chuẩn hiển thị trong Codex.</returns>
    public static List<DiceFaceData> GetAllCanonicalFaces()
    {
        // Kiểm tra cache hợp lệ và phần tử đầu tiên chưa bị Unity hủy
        if (cachedCanonicalFaces != null && cachedCanonicalFaces.Count > 0 && cachedCanonicalFaces[0] != null)
        {
            return cachedCanonicalFaces;
        }

        // Khởi tạo danh mục đầy đủ các mặt chuẩn để hiển thị trong Từ Điển
        cachedCanonicalFaces = new List<DiceFaceData>
        {
            DiceFaceData.CreateRuntimeFace("Strike",       DiceFaceType.Attack,  DiceSkillKind.Strike,      4, DiceFaceRarity.Common),
            DiceFaceData.CreateRuntimeFace("Heavy Slash",  DiceFaceType.Attack,  DiceSkillKind.HeavySlash,  7, DiceFaceRarity.Rare),
            DiceFaceData.CreateRuntimeFace("Vampiric",     DiceFaceType.Attack,  DiceSkillKind.Vampiric,    4, DiceFaceRarity.Epic),
            DiceFaceData.CreateRuntimeFace("Block",        DiceFaceType.Defend,  DiceSkillKind.Block,       4, DiceFaceRarity.Common),
            DiceFaceData.CreateRuntimeFace("Iron Wall",    DiceFaceType.Defend,  DiceSkillKind.IronWall,    4, DiceFaceRarity.Rare),
            DiceFaceData.CreateRuntimeFace("Regenerate",   DiceFaceType.Heal,    DiceSkillKind.Regenerate,  3, DiceFaceRarity.Common),
            DiceFaceData.CreateRuntimeFace("Purify",       DiceFaceType.Heal,    DiceSkillKind.Purify,      0, DiceFaceRarity.Rare),
            DiceFaceData.CreateRuntimeFace("Poison Sting", DiceFaceType.Status,  DiceSkillKind.PoisonSting, 2, DiceFaceRarity.Rare),
            DiceFaceData.CreateRuntimeFace("Shock / Stun", DiceFaceType.Status,  DiceSkillKind.ShockStun,   1, DiceFaceRarity.Epic),
            DiceFaceData.CreateRuntimeFace("Blank",        DiceFaceType.Special, DiceSkillKind.Blank,       0, DiceFaceRarity.Common),
            DiceFaceData.CreateRuntimeFace("Mana Spark",   DiceFaceType.Energy,  DiceSkillKind.ManaSpark,   2, DiceFaceRarity.Common),
            DiceFaceData.CreateRuntimeFace("Arcane Surge", DiceFaceType.Energy,  DiceSkillKind.ArcaneSurge, 3, DiceFaceRarity.Rare),
            DiceFaceData.CreateRuntimeFace("Overcharge",   DiceFaceType.Energy,  DiceSkillKind.Overcharge,  4, DiceFaceRarity.Epic),
            DiceFaceData.CreateRuntimeFace("Ignite",       DiceFaceType.Status,  DiceSkillKind.Ignite,      3, DiceFaceRarity.Rare)
        };
        return cachedCanonicalFaces;
    }

    /// <summary>
    /// Rút ngẫu nhiên <paramref name="count"/> mặt xúc xắc khác nhau từ bể phần thưởng Lò Rèn.
    /// </summary>
    /// <param name="count">Số lượng mặt xúc xắc cần rút (mặc định 3).</param>
    /// <returns>Danh sách các mặt xúc xắc được chọn ngẫu nhiên.</returns>
    public static List<DiceFaceData> RollRandomRewards(int count = 3)
    {
        // Tạo bản sao danh sách bể phần thưởng để rút ngẫu nhiên không làm thay đổi cache gốc
        List<DiceFaceData> pool = new List<DiceFaceData>(GetForgeRewardPool());
        List<DiceFaceData> result = new List<DiceFaceData>(count);

        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            int idx = UnityEngine.Random.Range(0, pool.Count);
            result.Add(pool[idx]);
            pool.RemoveAt(idx);
        }

        return result;
    }
}
