using UnityEngine;
using System.Collections.Generic;

public partial class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    /// <summary>Lấy GameManager dùng chung hoặc tạo mới khi scene chưa có bộ quản lý tiến trình.</summary>
    public static GameManager ResolveInstance()
    {
        if (Instance != null)
        {
            // Nếu có bản sao GameManager thứ hai trong scene hiện tại (do đặt sẵn trong Scene Editor), dọn dẹp nó
            GameManager[] allGms = FindObjectsByType<GameManager>();
            for (int i = 0; i < allGms.Length; i++)
            {
                if (allGms[i] != null && allGms[i] != Instance)
                {
                    // Nếu Instance hiện tại chưa có stageEnemies, kế thừa từ scene trước khi hủy bản sao thừa
                    if ((Instance.stageEnemies == null || Instance.stageEnemies.Length == 0) && allGms[i].HasStageConfiguration())
                    {
                        Instance.stageEnemies = allGms[i].stageEnemies;
                    }
                    Destroy(allGms[i].gameObject);
                }
            }

            Instance.EnsureDiceBagInitialized();
            return Instance;
        }

        GameManager sceneManager = FindAnyObjectByType<GameManager>();
        if (sceneManager != null)
        {
            Instance = sceneManager;
            DontDestroyOnLoad(sceneManager.gameObject);
            Instance.EnsureDiceBagInitialized();
            return Instance;
        }

        GameObject go = new GameObject("GameManager");
        Instance = go.AddComponent<GameManager>();
        DontDestroyOnLoad(go);
        Instance.EnsureDiceBagInitialized();
        return Instance;
    }

    [Header("Player Data (GDD 3.1)")]
    public int playerMaxHP = 70;
    public int playerCurrentHP = 70;
    public int maxRerollsPerTurn = 1; // GDD 3.1: Mặc định R_max = 1

    [Header("Character Active Skills Progression (GDD 3.1 & 3.2)")]
    public int normalSkillLevel = 1;
    public int normalSkillBaseCost = 2;
    public int normalSkillBaseDamage = 5;

    public int ultimateSkillLevel = 1;
    public int ultimateSkillBaseCost = 6;
    public int ultimateSkillBaseDamage = 14;
    public int ultimateSkillBaseBurnStacks = 4;

    [SerializeField] private DiceInventory inventory = new DiceInventory();

    public List<DiceInstance> playerDiceBag
    {
        get => inventory.playerDiceBag;
        set => inventory.playerDiceBag = value;
    }

    public List<DiceFaceData> playerFacePool
    {
        get => inventory.playerFacePool;
        set => inventory.playerFacePool = value;
    }

    public List<DiceFaceData> currentDiceFaces
    {
        get => inventory.currentDiceFaces;
        set => inventory.currentDiceFaces = value;
    }

    [Header("Run Progression (GDD 4)")]
    public int currentStageIndex = 1; // 1=Goblin, 2=Orc, 3=Minotaur
    public int heroMapStageIndex = 1; // Vị trí hiện tại của Hiệp Sĩ trên Bản Đồ Ải (1..3)
    public int highestUnlockedStageIndex = 1; // Ải cao nhất đã mở khóa trên Bản Đồ Ải
    public int lastClearedStageIndex = 0; // Ải gần nhất vừa đánh thắng
    public int pendingForgeUpgrades = 0; // Số lượt rèn xúc xắc khả dụng sau khi qua ải
    public bool isRunVictory = false; // Đã chiến thắng toàn bộ các ải
    public EnemyData[] stageEnemies;

    private readonly List<DiceFaceData> cachedForgeRewards = new List<DiceFaceData>();

    /// <summary>Giữ một GameManager xuyên các scene và tiếp nhận cấu hình quái khi gặp bản sao trong scene mới.</summary>
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Đã có Singleton đang hoạt động (chứa túi xúc xắc, pool mặt và tiến trình chơi của game thủ)
            // Kế thừa stageEnemies nếu Singleton chưa có
            if ((Instance.stageEnemies == null || Instance.stageEnemies.Length == 0) && HasStageConfiguration())
            {
                Instance.stageEnemies = stageEnemies;
            }

            // Hủy bản sao thừa trong scene này để TUYỆT ĐỐI KHÔNG làm mất dữ liệu người chơi
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureDiceBagInitialized();
    }

    /// <summary>Kiểm tra danh sách quái đã được gán đầy đủ cho các ải.</summary>
    private bool HasStageConfiguration()
    {
        if (stageEnemies == null || stageEnemies.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < stageEnemies.Length; i++)
        {
            if (stageEnemies[i] == null)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Khi bấm chơi mới, đặt lại tiến trình, máu, kỹ năng và bộ xúc xắc trước khi mở trận đầu.</summary>
    public void StartNewRun()
    {
        if (stageEnemies == null || stageEnemies.Length == 0)
        {
            Debug.LogError("[GameManager] Cannot start a run: Stage Enemies is empty. Assign the three enemy assets in the MainMenu scene.");
            return;
        }

        for (int i = 0; i < stageEnemies.Length; i++)
        {
            if (stageEnemies[i] == null)
            {
                Debug.LogError($"[GameManager] Cannot start a run: Stage Enemies element {i} is unassigned.");
                return;
            }
        }

        // FULL RESET — xóa sạch state cũ và cấp lại bộ xúc xắc khởi đầu chuẩn GDD
        currentStageIndex = 1;
        heroMapStageIndex = 1;
        highestUnlockedStageIndex = 1;
        lastClearedStageIndex = 0;
        pendingForgeUpgrades = 0;
        isRunVictory = false;
        cachedForgeRewards.Clear();

        normalSkillLevel = 1;
        ultimateSkillLevel = 1;

        playerCurrentHP = playerMaxHP;
        playerDiceBag = DiceCatalog.CreateStarterDiceBag();
        playerFacePool = DiceCatalog.CreateStarterReservePool();
        SyncLegacyDiceFaceList();

        Debug.Log($"[GameManager] StartNewRun → stage={currentStageIndex}, hp={playerCurrentHP}, diceCount={playerDiceBag.Count}, enemies={stageEnemies.Length}");
        LoadCombatScene();
    }

    /// <summary>Đếm số ải theo danh sách quái; dùng ba ải mặc định khi thiếu cấu hình.</summary>
    public int GetTotalStages()
    {
        return (stageEnemies != null && stageEnemies.Length > 0) ? stageEnemies.Length : 3;
    }

    /// <summary>Gieo danh sách thưởng khi cần và dùng lại kết quả đã lưu cho cùng số lượng thẻ.</summary>
    public List<DiceFaceData> GetOrRollForgeRewards(int count)
    {
        if (cachedForgeRewards.Count != count)
        {
            cachedForgeRewards.Clear();
            List<DiceFaceData> rolled = DiceCatalog.RollRandomRewards(count);
            if (rolled != null)
            {
                cachedForgeRewards.AddRange(rolled);
            }
        }
        return new List<DiceFaceData>(cachedForgeRewards);
    }

    /// <summary>Tiêu một lượt nâng cấp nếu còn và xóa danh sách thưởng đã lưu.</summary>
    public void ConsumeForgeUpgrade()
    {
        if (pendingForgeUpgrades > 0)
        {
            pendingForgeUpgrades--;
        }
        cachedForgeRewards.Clear();
    }

    /// <summary>Tính sát thương kỹ năng thường ở cấp hiện tại.</summary>
    public int GetNormalSkillDamage()
    {
        return normalSkillBaseDamage + Mathf.Max(0, normalSkillLevel - 1) * 3;
    }

    /// <summary>Tính sát thương chiêu cuối ở cấp hiện tại.</summary>
    public int GetUltimateSkillDamage()
    {
        return ultimateSkillBaseDamage + Mathf.Max(0, ultimateSkillLevel - 1) * 4;
    }

    /// <summary>Tính số tầng thiêu đốt chiêu cuối gây ra ở cấp hiện tại.</summary>
    public int GetUltimateSkillBurnStacks()
    {
        return ultimateSkillBaseBurnStacks + Mathf.Max(0, ultimateSkillLevel - 1) * 2;
    }

    /// <summary>Nâng cấp kỹ năng thường để tăng sát thương cho những lần dùng sau.</summary>
    public void UpgradeNormalSkill()
    {
        normalSkillLevel = Mathf.Max(1, normalSkillLevel) + 1;
        Debug.Log($"[GameManager] Nâng cấp Kỹ năng Thường lên Cấp {normalSkillLevel}: Gây {GetNormalSkillDamage()} sát thương!");
    }

    /// <summary>Nâng cấp chiêu cuối để tăng sát thương và số tầng thiêu đốt.</summary>
    public void UpgradeUltimateSkill()
    {
        ultimateSkillLevel = Mathf.Max(1, ultimateSkillLevel) + 1;
        Debug.Log($"[GameManager] Nâng cấp Kỹ năng Tối thượng lên Cấp {ultimateSkillLevel}: Gây {GetUltimateSkillDamage()} sát thương + {GetUltimateSkillBurnStacks()} Thiêu đốt!");
    }

    /// <summary>Yêu cầu kho xúc xắc chuẩn bị bộ ban đầu và các mặt dự trữ khi cần.</summary>
    public void EnsureDiceBagInitialized()
        => inventory.EnsureDiceBagInitialized();

    /// <summary>Cập nhật danh sách mặt dùng bởi code cũ từ bộ xúc xắc hiện tại.</summary>
    public void SyncLegacyDiceFaceList()
        => inventory.SyncLegacyDiceFaceList();

    /// <summary>Thay mặt ở vị trí được chỉ định trên một viên trong túi.</summary>
    public bool ReplacePlayerDiceFace(int diceIndex, int faceSlotIndex, DiceFaceData newFace)
        => inventory.ReplacePlayerDiceFace(diceIndex, faceSlotIndex, newFace);

    /// <summary>Sau chiến thắng, mở thêm một ô trên mỗi viên còn ô khóa và trả số viên vừa mở.</summary>
    public int UnlockOneSlotOnAllDice(out int firstUnlockedSlotIndex)
        => inventory.UnlockOneSlotOnAllDice(out firstUnlockedSlotIndex);

    /// <summary>Điểm gọi tương thích với code cũ, chuyển sang quy tắc mở ô trên mọi viên.</summary>
    public bool UnlockNextLockedSlot(out int unlockedDieIndex, out int unlockedSlotIndex)
        => inventory.UnlockNextLockedSlot(out unlockedDieIndex, out unlockedSlotIndex);

    /// <summary>Thêm mặt nhận được vào túi dự trữ để có thể trang bị tại xưởng rèn.</summary>
    public void AddFaceToPool(DiceFaceData face)
        => inventory.AddFaceToPool(face);

    /// <summary>Đếm số mặt cùng loại đang trang bị để kiểm tra giới hạn của bộ xúc xắc.</summary>
    public int CountTotalFaceKindAcrossAllDice(DiceSkillKind kind)
        => inventory.CountTotalFaceKindAcrossAllDice(kind);

    /// <summary>Yêu cầu kho kiểm tra giới hạn và gán mặt dự trữ vào ô đã mở.</summary>
    public bool EquipFaceFromPoolToDie(int poolIndex, int dieIndex, int slotIndex, out string errorMessage)
        => inventory.EquipFaceFromPoolToDie(poolIndex, dieIndex, slotIndex, out errorMessage);

    /// <summary>Gộp hai mặt dự trữ phù hợp và nâng cấp các mặt đang trang bị cùng loại, cùng cấp.</summary>
    public bool MergeFacesInPoolAndUpgradeDice(int indexA, int indexB, out DiceFaceData upgradedFace, out int autoUpgradedDiceCount)
        => inventory.MergeFacesInPoolAndUpgradeDice(indexA, indexB, out upgradedFace, out autoUpgradedDiceCount);

    /// <summary>Gọi cơ chế gộp mặt khi bên gọi chỉ cần biết mặt mới được tạo.</summary>
    public bool MergeFacesInPool(int indexA, int indexB, out DiceFaceData upgradedFace)
        => inventory.MergeFacesInPool(indexA, indexB, out upgradedFace);
}
