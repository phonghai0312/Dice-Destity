using UnityEngine; // Thư viện lõi Unity: MonoBehaviour, GameObject, Mathf, Debug, DontDestroyOnLoad và các Attribute Inspector.
using UnityEngine.SceneManagement; // Quản lý chuyển đổi giữa các scene (MainMenu, CombatScene, StageMap, TheForge).
using System.Collections.Generic; // Cung cấp kiểu danh sách động List<T> cho túi xúc xắc, kho mặt và phần thưởng rèn.

/// <summary>
/// Singleton quản lý trạng thái xuyên suốt một lượt chơi (Run) của trò chơi Dice Destiny.
/// Lưu giữ chỉ số Hiệp Sĩ, cấp độ kỹ năng chủ động, túi xúc xắc (DiceInventory),
/// tiến trình qua các ải, danh sách quái vật từng ải và điều hướng chuyển scene.
/// </summary>
public class GameManager : MonoBehaviour
{
    /// <summary>
    /// Thực thể Singleton duy nhất của GameManager tồn tại xuyên suốt các scene.
    /// </summary>
    public static GameManager Instance { get; private set; }

    /// <summary>
    /// Lấy thực thể GameManager hiện có; nếu chưa có thì tìm trong scene hoặc tự động khởi tạo mới.
    /// Luôn đảm bảo túi xúc xắc (DiceInventory) đã được khởi tạo hợp lệ trước khi trả về.
    /// </summary>
    /// <returns>Thực thể Singleton của GameManager sẵn sàng sử dụng.</returns>
    public static GameManager ResolveInstance()
    {
        // Trường hợp Singleton đã tồn tại sẵn
        if (Instance != null)
        {
            Instance.EnsureDiceBagInitialized();
            return Instance;
        }

        // Thử tìm một GameManager đã được đặt sẵn trong scene hiện tại
        GameManager sceneManager = FindAnyObjectByType<GameManager>();
        if (sceneManager != null)
        {
            Instance = sceneManager;
            DontDestroyOnLoad(sceneManager.gameObject);
            Instance.EnsureDiceBagInitialized();
            return Instance;
        }

        // Nếu chưa có trong scene, tạo mới GameObject và gắn GameManager để tránh lỗi null
        GameObject go = new GameObject("GameManager");
        Instance = go.AddComponent<GameManager>();
        DontDestroyOnLoad(go);
        Instance.EnsureDiceBagInitialized();
        return Instance;
    }

    [Header("Player Data (GDD 3.1)")]
    /// <summary>Máu tối đa (Max HP) của Hiệp Sĩ theo thiết kế GDD 3.1.</summary>
    public int playerMaxHP = 70;

    /// <summary>Máu hiện tại của Hiệp Sĩ, được bảo lưu xuyên suốt các ải trong cùng một lượt chơi.</summary>
    public int playerCurrentHP = 70;

    /// <summary>Số lần gieo lại xúc xắc (Reroll) tối đa mỗi lượt theo GDD 3.1 (mặc định R_max = 1).</summary>
    public int maxRerollsPerTurn = 1; // GDD 3.1: Mặc định R_max = 1

    [Header("Character Active Skills Progression (GDD 3.1 & 3.2)")]
    /// <summary>Cấp độ hiện tại của Kỹ năng Thường (tăng ở Lò Rèn để tăng sát thương).</summary>
    public int normalSkillLevel = 1;

    /// <summary>Chi phí Năng lượng gốc của Kỹ năng Thường.</summary>
    public int normalSkillBaseCost = 2;

    /// <summary>Sát thương gốc ở cấp 1 của Kỹ năng Thường.</summary>
    public int normalSkillBaseDamage = 5;

    /// <summary>Cấp độ hiện tại của Kỹ năng Tối thượng (Ultimate).</summary>
    public int ultimateSkillLevel = 1;

    /// <summary>Chi phí Năng lượng gốc của Kỹ năng Tối thượng.</summary>
    public int ultimateSkillBaseCost = 6;

    /// <summary>Sát thương gốc ở cấp 1 của Kỹ năng Tối thượng.</summary>
    public int ultimateSkillBaseDamage = 14;

    /// <summary>Số tầng Thiêu đốt (Burn) gốc ở cấp 1 của Kỹ năng Tối thượng.</summary>
    public int ultimateSkillBaseBurnStacks = 4;

    /// <summary>Kho lưu trữ toàn bộ xúc xắc đang mang theo và kho mặt xúc xắc dự phòng của người chơi.</summary>
    [SerializeField] private DiceInventory inventory = new DiceInventory();

    /// <summary>
    /// Danh sách các viên xúc xắc đang sử dụng trong chiến đấu (ủy quyền sang DiceInventory).
    /// </summary>
    public List<DiceInstance> playerDiceBag
    {
        get => inventory.playerDiceBag;
        set => inventory.playerDiceBag = value;
    }

    /// <summary>
    /// Kho mặt xúc xắc dự phòng (Reserve Pool) để lắp ghép hoặc hợp nhất tại Lò Rèn.
    /// </summary>
    public List<DiceFaceData> playerFacePool
    {
        get => inventory.playerFacePool;
        set => inventory.playerFacePool = value;
    }

    /// <summary>
    /// Danh sách mặt xúc xắc dạng phẳng (legacy) đồng bộ từ túi xúc xắc để tương thích hệ thống cũ.
    /// </summary>
    public List<DiceFaceData> currentDiceFaces
    {
        get => inventory.currentDiceFaces;
        set => inventory.currentDiceFaces = value;
    }

    [Header("Run Progression (GDD 4)")]
    /// <summary>Chỉ số ải hiện tại đang chuẩn bị hoặc đang chiến đấu (1=Goblin, 2=Orc, 3=Minotaur).</summary>
    public int currentStageIndex = 1; // 1=Goblin, 2=Orc, 3=Minotaur

    /// <summary>Vị trí hiện tại của biểu tượng Hiệp Sĩ trên Bản Đồ Ải (StageMap, từ 1..3).</summary>
    public int heroMapStageIndex = 1; // Vị trí hiện tại của Hiệp Sĩ trên Bản Đồ Ải (1..3)

    /// <summary>Chỉ số ải cao nhất đã được mở khóa trên Bản Đồ Ải.</summary>
    public int highestUnlockedStageIndex = 1; // Ải cao nhất đã mở khóa trên Bản Đồ Ải

    /// <summary>Chỉ số ải gần nhất mà người chơi vừa vượt qua (0 nghĩa là chưa qua ải nào).</summary>
    public int lastClearedStageIndex = 0; // Ải gần nhất vừa đánh thắng

    /// <summary>Số lượt nâng cấp / chọn thưởng tại Lò Rèn còn khả dụng sau khi vượt ải.</summary>
    public int pendingForgeUpgrades = 0; // Số lượt rèn xúc xắc khả dụng sau khi qua ải

    /// <summary>Cờ đánh dấu người chơi đã chinh phục toàn bộ các ải và chiến thắng lượt chơi.</summary>
    public bool isRunVictory = false; // Đã chiến thắng toàn bộ các ải

    /// <summary>Mảng cấu hình dữ liệu quái vật tương ứng với từng ải trong trò chơi.</summary>
    public EnemyData[] stageEnemies;

    /// <summary>Bộ nhớ đệm lưu các lựa chọn phần thưởng Lò Rèn đã tung ra để tránh bị đổi khi tải lại UI.</summary>
    private readonly List<DiceFaceData> cachedForgeRewards = new List<DiceFaceData>();

    /// <summary>
    /// Hàm vòng đời Unity: thiết lập mẫu Singleton với DontDestroyOnLoad.
    /// Nếu đã có GameManager khác đang hoạt động, kế thừa cấu hình quái vật (nếu thiếu) rồi hủy bản sao thừa.
    /// </summary>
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

        // Đăng ký thực thể này làm Singleton duy nhất và giữ lại khi chuyển scene
        Instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureDiceBagInitialized();
    }

    /// <summary>
    /// Kiểm tra mảng cấu hình quái vật các ải (stageEnemies) có hợp lệ và không chứa phần tử null hay không.
    /// </summary>
    /// <returns>True nếu mảng stageEnemies có ít nhất 1 phần tử và tất cả đều đã được gán.</returns>
    private bool HasStageConfiguration()
    {
        if (stageEnemies == null || stageEnemies.Length == 0)
        {
            return false;
        }

        // Duyệt toàn bộ mảng để chắc chắn không có slot quái vật nào bị bỏ trống
        for (int i = 0; i < stageEnemies.Length; i++)
        {
            if (stageEnemies[i] == null)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Khởi tạo một lượt chơi mới hoàn toàn (New Run): kiểm tra dữ liệu quái vật, đặt lại toàn bộ
    /// tiến trình ải, cấp kỹ năng, máu, túi xúc xắc khởi đầu và chuyển ngay vào CombatScene.
    /// </summary>
    public void StartNewRun()
    {
        // Kiểm tra cấu hình quái vật trước khi bắt đầu để tránh lỗi runtime trong CombatScene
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

        // Đặt lại cấp độ kỹ năng chủ động về cấp 1
        normalSkillLevel = 1;
        ultimateSkillLevel = 1;

        // Hồi đầy máu và cấp phát túi xúc xắc + kho mặt khởi đầu theo GDD
        playerCurrentHP = playerMaxHP;
        playerDiceBag = DiceCatalog.CreateStarterDiceBag();
        playerFacePool = DiceCatalog.CreateStarterReservePool();
        SyncLegacyDiceFaceList();

        Debug.Log($"[GameManager] StartNewRun → stage={currentStageIndex}, hp={playerCurrentHP}, diceCount={playerDiceBag.Count}, enemies={stageEnemies.Length}");
        LoadCombatScene();
    }

    /// <summary>
    /// Lấy tổng số ải của lượt chơi hiện tại (mặc định trả về 3 nếu chưa gán mảng stageEnemies).
    /// </summary>
    /// <returns>Tổng số ải trong lượt chơi.</returns>
    public int GetTotalStages()
    {
        return (stageEnemies != null && stageEnemies.Length > 0) ? stageEnemies.Length : 3;
    }

    /// <summary>
    /// Trả về danh sách mặt xúc xắc thưởng tại Lò Rèn; nếu cache chưa khớp số lượng yêu cầu thì quay ngẫu nhiên mới.
    /// Trả về bản sao danh sách để bên gọi không vô tình sửa trực tiếp bộ nhớ đệm.
    /// </summary>
    /// <param name="count">Số lượng lựa chọn phần thưởng cần lấy.</param>
    /// <returns>Danh sách mới chứa các mặt xúc xắc phần thưởng.</returns>
    public List<DiceFaceData> GetOrRollForgeRewards(int count)
    {
        // Chỉ tung thưởng mới khi số lượng trong cache khác với số lượng yêu cầu
        if (cachedForgeRewards.Count != count)
        {
            cachedForgeRewards.Clear();
            // Quay ngẫu nhiên bộ phần thưởng từ DiceCatalog
            List<DiceFaceData> rolled = DiceCatalog.RollRandomRewards(count);
            if (rolled != null)
            {
                cachedForgeRewards.AddRange(rolled);
            }
        }
        return new List<DiceFaceData>(cachedForgeRewards);
    }

    /// <summary>
    /// Tiêu thụ 1 lượt nâng cấp Lò Rèn sau khi người chơi đã chọn phần thưởng và xóa cache thưởng hiện tại.
    /// </summary>
    public void ConsumeForgeUpgrade()
    {
        if (pendingForgeUpgrades > 0)
        {
            pendingForgeUpgrades--;
        }
        cachedForgeRewards.Clear();
    }

    /// <summary>
    /// Tính sát thương hiện tại của Kỹ năng Thường theo công thức: sát thương gốc + (cấp - 1) * 3.
    /// </summary>
    /// <returns>Lượng sát thương gây ra của Kỹ năng Thường.</returns>
    public int GetNormalSkillDamage()
    {
        return normalSkillBaseDamage + Mathf.Max(0, normalSkillLevel - 1) * 3;
    }

    /// <summary>
    /// Tính sát thương hiện tại của Kỹ năng Tối thượng theo công thức: sát thương gốc + (cấp - 1) * 4.
    /// </summary>
    /// <returns>Lượng sát thương gây ra của Kỹ năng Tối thượng.</returns>
    public int GetUltimateSkillDamage()
    {
        return ultimateSkillBaseDamage + Mathf.Max(0, ultimateSkillLevel - 1) * 4;
    }

    /// <summary>
    /// Tính số tầng Thiêu đốt (Burn) hiện tại của Kỹ năng Tối thượng theo công thức: gốc + (cấp - 1) * 2.
    /// </summary>
    /// <returns>Số tầng Thiêu đốt áp dụng lên kẻ địch.</returns>
    public int GetUltimateSkillBurnStacks()
    {
        return ultimateSkillBaseBurnStacks + Mathf.Max(0, ultimateSkillLevel - 1) * 2;
    }

    /// <summary>
    /// Tăng cấp Kỹ năng Thường lên 1 bậc và ghi log thông số mới.
    /// </summary>
    public void UpgradeNormalSkill()
    {
        normalSkillLevel = Mathf.Max(1, normalSkillLevel) + 1;
        Debug.Log($"[GameManager] Nâng cấp Kỹ năng Thường lên Cấp {normalSkillLevel}: Gây {GetNormalSkillDamage()} sát thương!");
    }

    /// <summary>
    /// Tăng cấp Kỹ năng Tối thượng lên 1 bậc và ghi log sát thương cùng số tầng Thiêu đốt mới.
    /// </summary>
    public void UpgradeUltimateSkill()
    {
        ultimateSkillLevel = Mathf.Max(1, ultimateSkillLevel) + 1;
        Debug.Log($"[GameManager] Nâng cấp Kỹ năng Tối thượng lên Cấp {ultimateSkillLevel}: Gây {GetUltimateSkillDamage()} sát thương + {GetUltimateSkillBurnStacks()} Thiêu đốt!");
    }

    /// <summary>Chuyển sang scene chiến đấu (CombatScene).</summary>
    public void LoadCombatScene()   => SceneManager.LoadScene(SceneNames.CombatScene);

    /// <summary>Chuyển sang scene Bản Đồ Ải (StageMap).</summary>
    public void LoadStageMapScene() => SceneManager.LoadScene(SceneNames.StageMap);

    /// <summary>Chuyển sang scene Lò Rèn (TheForge).</summary>
    public void LoadForgeScene()    => SceneManager.LoadScene(SceneNames.TheForge);

    /// <summary>Quay về scene Màn Hình Chính (MainMenu).</summary>
    public void LoadMainMenu()      => SceneManager.LoadScene(SceneNames.MainMenu);

    /// <summary>
    /// Callback dự phòng khi quái vật bị hạ gục mà không có SimpleCombatManager xử lý trực tiếp:
    /// hoàn thành ải hiện tại và chuyển về Bản Đồ Ải.
    /// </summary>
    public void OnEnemyDefeated()
    {
        CompleteStage(currentStageIndex, playerCurrentHP, out _);
        LoadStageMapScene();
    }

    /// <summary>
    /// Ghi nhận hoàn thành một ải: cập nhật HP còn lại, tiến trình bản đồ, cộng lượt Lò Rèn,
    /// kiểm tra điều kiện thắng cả lượt chơi và mở khóa thêm 1 ô mặt bị khóa trên toàn bộ xúc xắc.
    /// </summary>
    /// <param name="clearedStage">Chỉ số ải vừa đánh thắng.</param>
    /// <param name="remainingHP">Lượng máu còn lại của Hiệp Sĩ sau trận đấu.</param>
    /// <param name="firstUnlockedSlot">Trả ra chỉ số ô mặt đầu tiên vừa được mở khóa (-1 nếu không mở ô nào).</param>
    /// <returns>Số lượng viên xúc xắc đã được mở khóa thêm 1 ô mặt.</returns>
    public int CompleteStage(int clearedStage, int remainingHP, out int firstUnlockedSlot)
    {
        firstUnlockedSlot = -1;
        // Chống xử lý trùng lặp nếu ải này đã được ghi nhận hoàn thành trước đó
        if (clearedStage <= lastClearedStageIndex) return 0;

        int totalStages = GetTotalStages();
        // Lưu lại máu hiện tại, mốc ải đã qua và cộng lượt nâng cấp Lò Rèn
        playerCurrentHP = remainingHP;
        lastClearedStageIndex = clearedStage;
        heroMapStageIndex = clearedStage;
        pendingForgeUpgrades = Mathf.Max(1, pendingForgeUpgrades + 1);
        cachedForgeRewards.Clear();

        // Kiểm tra xem đây có phải ải cuối cùng của lượt chơi hay không
        isRunVictory = clearedStage >= totalStages;
        if (isRunVictory)
        {
            highestUnlockedStageIndex = totalStages;
            return 0;
        }

        // Chưa phải ải cuối: mở khóa ải tiếp theo và mở thêm 1 ô mặt trên tất cả xúc xắc
        currentStageIndex = clearedStage + 1;
        highestUnlockedStageIndex = Mathf.Max(highestUnlockedStageIndex, currentStageIndex);
        return UnlockOneSlotOnAllDice(out firstUnlockedSlot);
    }

    /// <summary>Đảm bảo túi xúc xắc và kho mặt đã được khởi tạo hợp lệ trong DiceInventory.</summary>
    public void EnsureDiceBagInitialized()
        => inventory.EnsureDiceBagInitialized();

    /// <summary>Đồng bộ danh sách mặt xúc xắc legacy từ túi xúc xắc hiện tại.</summary>
    public void SyncLegacyDiceFaceList()
        => inventory.SyncLegacyDiceFaceList();

    /// <summary>
    /// Thay thế một mặt xúc xắc tại vị trí chỉ định trên viên xúc xắc của người chơi.
    /// </summary>
    /// <param name="diceIndex">Chỉ số viên xúc xắc trong túi.</param>
    /// <param name="faceSlotIndex">Chỉ số ô mặt (0..5) trên viên xúc xắc.</param>
    /// <param name="newFace">Dữ liệu mặt xúc xắc mới cần lắp.</param>
    /// <returns>True nếu thay thế thành công.</returns>
    public bool ReplacePlayerDiceFace(int diceIndex, int faceSlotIndex, DiceFaceData newFace)
        => inventory.ReplacePlayerDiceFace(diceIndex, faceSlotIndex, newFace);

    /// <summary>
    /// Mở khóa thêm 1 ô mặt bị khóa (Blank) trên tất cả các viên xúc xắc trong túi.
    /// </summary>
    /// <param name="firstUnlockedSlotIndex">Chỉ số ô mặt đầu tiên vừa được mở khóa.</param>
    /// <returns>Số viên xúc xắc đã mở khóa được ô mặt.</returns>
    public int UnlockOneSlotOnAllDice(out int firstUnlockedSlotIndex)
        => inventory.UnlockOneSlotOnAllDice(out firstUnlockedSlotIndex);

    /// <summary>
    /// Mở khóa ô mặt bị khóa tiếp theo trên viên xúc xắc đầu tiên tìm thấy.
    /// </summary>
    /// <param name="unlockedDieIndex">Chỉ số viên xúc xắc vừa mở khóa ô.</param>
    /// <param name="unlockedSlotIndex">Chỉ số ô mặt vừa được mở khóa.</param>
    /// <returns>True nếu tìm thấy và mở khóa thành công 1 ô.</returns>
    public bool UnlockNextLockedSlot(out int unlockedDieIndex, out int unlockedSlotIndex)
        => inventory.UnlockNextLockedSlot(out unlockedDieIndex, out unlockedSlotIndex);

    /// <summary>
    /// Thêm một mặt xúc xắc mới vào kho mặt dự phòng (playerFacePool).
    /// </summary>
    /// <param name="face">Mặt xúc xắc cần thêm vào kho.</param>
    public void AddFaceToPool(DiceFaceData face)
        => inventory.AddFaceToPool(face);

    /// <summary>
    /// Đếm tổng số mặt thuộc một loại kỹ năng cụ thể trên toàn bộ các viên xúc xắc đang sở hữu.
    /// </summary>
    /// <param name="kind">Loại kỹ năng xúc xắc cần đếm.</param>
    /// <returns>Tổng số lượng mặt khớp loại kỹ năng.</returns>
    public int CountTotalFaceKindAcrossAllDice(DiceSkillKind kind)
        => inventory.CountTotalFaceKindAcrossAllDice(kind);

    /// <summary>
    /// Trang bị một mặt xúc xắc từ kho dự phòng vào một ô cụ thể trên viên xúc xắc.
    /// </summary>
    /// <param name="poolIndex">Chỉ số mặt trong kho dự phòng.</param>
    /// <param name="dieIndex">Chỉ số viên xúc xắc đích.</param>
    /// <param name="slotIndex">Chỉ số ô mặt đích trên viên xúc xắc.</param>
    /// <param name="errorMessage">Thông báo lỗi chi tiết nếu thao tác thất bại.</param>
    /// <returns>True nếu trang bị thành công.</returns>
    public bool EquipFaceFromPoolToDie(int poolIndex, int dieIndex, int slotIndex, out string errorMessage)
        => inventory.EquipFaceFromPoolToDie(poolIndex, dieIndex, slotIndex, out errorMessage);

    /// <summary>
    /// Hợp nhất hai mặt xúc xắc giống nhau trong kho dự phòng để nâng bậc, đồng thời tự động nâng cấp
    /// các mặt tương ứng đang gắn trên xúc xắc (nếu thỏa điều kiện).
    /// </summary>
    /// <param name="indexA">Chỉ số mặt thứ nhất trong kho.</param>
    /// <param name="indexB">Chỉ số mặt thứ hai trong kho.</param>
    /// <param name="upgradedFace">Mặt xúc xắc sau khi nâng cấp.</param>
    /// <param name="autoUpgradedDiceCount">Số mặt trên xúc xắc được tự động nâng cấp theo.</param>
    /// <returns>True nếu hợp nhất thành công.</returns>
    public bool MergeFacesInPoolAndUpgradeDice(int indexA, int indexB, out DiceFaceData upgradedFace, out int autoUpgradedDiceCount)
        => inventory.MergeFacesInPoolAndUpgradeDice(indexA, indexB, out upgradedFace, out autoUpgradedDiceCount);

    /// <summary>
    /// Hợp nhất hai mặt xúc xắc giống nhau trong kho dự phòng thành một mặt bậc cao hơn.
    /// </summary>
    /// <param name="indexA">Chỉ số mặt thứ nhất trong kho.</param>
    /// <param name="indexB">Chỉ số mặt thứ hai trong kho.</param>
    /// <param name="upgradedFace">Mặt xúc xắc mới tạo ra sau khi hợp nhất.</param>
    /// <returns>True nếu hợp nhất thành công.</returns>
    public bool MergeFacesInPool(int indexA, int indexB, out DiceFaceData upgradedFace)
        => inventory.MergeFacesInPool(indexA, indexB, out upgradedFace);
}