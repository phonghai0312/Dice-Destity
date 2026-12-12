using static ForgeCardStyle; // Import tĩnh các hàm lấy màu, nhãn và mô tả thẻ mặt xúc xắc cho Lò Rèn
using static ForgeWidgets; // Import tĩnh các hàm tiện ích tạo nhanh TextMeshPro và Button cho Lò Rèn
using UnityEngine; // Cung cấp MonoBehaviour, GameObject, Transform, Sprite, Canvas, Coroutine, Input, KeyCode, WaitForSeconds
using UnityEngine.UI; // Cung cấp Button cho các nút điều khiển trong Lò Rèn
using UnityEngine.SceneManagement; // Cung cấp SceneManager để chuyển về màn hình Bản Đồ (StageMap)
using System.Collections; // Cung cấp IEnumerator cho các Coroutine khởi tạo layout, trì hoãn ghép thẻ và ẩn thông báo toast
using System.Collections.Generic; // Cung cấp List<T> cho danh sách thẻ, nút tab và dữ liệu mặt xúc xắc
using TMPro; // Cung cấp TextMeshProUGUI cho toàn bộ nhãn văn bản trong giao diện Lò Rèn

/// <summary>
/// ForgeController — Điều phối Giao diện Lò Rèn Huyền Thuật mới:
/// - Bấm 1 mặt trong Pool để đánh dấu ĐÃ CHỌN, rồi bấm vào Ô Xúc Xắc để gán / thay thế / ghi đè.
/// - Mặt trong Pool KHÔNG BIẾN MẤT (đóng vai trò hiển thị thư viện để gán).
/// - Quy tắc kiểm tra logic rõ ràng:
///   + Mỗi loại mặt tối đa 2 lần trên cùng 1 viên xúc xắc.
///   + Mỗi loại mặt tối đa 4 lần trên toàn bộ 3 viên xúc xắc.
///   + Báo lỗi cụ thể lý do nếu vi phạm một trong các điều kiện trên.
/// - Bấm 2 mặt cùng loại trong Pool sẽ hiện NÚT KẾT HỢP.
/// - Nhấn KẾT HỢP sẽ hỏi: "Bạn có muốn cường hoá mặt xúc xắc này không?".
///   Nếu CÓ: Gộp 2 mặt trong Pool thành mặt Cấp cao hơn, VÀ TỰ ĐỘNG THAY THẾ tất cả các mặt cũ tương ứng
///   trên cả 3 viên xúc xắc thành mặt mới được cường hóa!
/// </summary>
public partial class ForgeController : MonoBehaviour
{
    /// <summary>
    /// Thể hiện Singleton của <see cref="ForgeController"/> trong scene TheForge để các thành phần con (như thẻ kéo-thả) truy cập nhanh.
    /// </summary>
    public static ForgeController Instance { get; private set; }

    /// <summary>Tham chiếu container phần thưởng cũ (giữ lại để tương thích với các Editor script dựng scene cũ).</summary>
    [Header("Legacy Compatibility Fields (Editor scripts)")]
    public Transform rewardsContainer;

    /// <summary>Tham chiếu container xúc xắc hiện tại cũ (giữ tương thích ngược).</summary>
    public Transform currentDiceContainer;

    /// <summary>Tham chiếu nút qua màn cũ (giữ tương thích ngược).</summary>
    public Button nextStageButton;

    /// <summary>Mảng danh sách tất cả các mặt xúc xắc có thể xuất hiện (giữ tương thích với cấu hình Inspector cũ).</summary>
    public DiceFaceData[] allPossibleFaces;

    /// <summary>
    /// Xử lý khi người chơi bấm nút rời Lò Rèn để quay lại Bản Đồ Ải (StageMap).
    /// </summary>
    public void OnNextStageClicked()
    {
        // Ưu tiên chuyển cảnh qua GameManager để bảo toàn luồng trạng thái, fallback sang SceneManager trực tiếp
        GameManager gm = GameManager.ResolveInstance();
        if (gm != null) gm.LoadStageMapScene();
        else SceneManager.LoadScene(SceneNames.StageMap);
    }

    /// <summary>Biểu tượng mặt xúc xắc nhóm Tấn Công (Strike, HeavySlash, Vampiric).</summary>
    [Header("Sprite Icons (Assets/Art)")]
    public Sprite diceFaceAttackSprite;

    /// <summary>Biểu tượng mặt xúc xắc nhóm Phòng Thủ / Giáp (Block, IronWall).</summary>
    public Sprite diceFaceShieldSprite;

    /// <summary>Biểu tượng mặt xúc xắc kỹ năng Độc (PoisonSting).</summary>
    public Sprite diceFacePoisonSprite;

    /// <summary>Biểu tượng mặt xúc xắc kỹ năng Thiêu Đốt (Ignite).</summary>
    public Sprite diceFaceFireSprite;

    /// <summary>Biểu tượng mặt xúc xắc nhóm Năng Lượng (ManaSpark, ArcaneSurge, Overcharge).</summary>
    public Sprite diceFaceEnergySprite;

    /// <summary>Biểu tượng mặt xúc xắc nhóm Hồi Phục / Thanh Tẩy (Regenerate, Purify).</summary>
    public Sprite diceFaceHealSprite;

    /// <summary>Biểu tượng mặt xúc xắc kỹ năng Sốc Điện / Choáng (ShockStun).</summary>
    public Sprite diceFaceLightningSprite;

    /// <summary>Biểu tượng mặc định cho mặt Trống (Blank).</summary>
    public Sprite diceFaceBlankSprite;

    /// <summary>Chỉ số viên xúc xắc đang được xem trên bảng bên phải (0 = Viên 1, 1 = Viên 2, 2 = Viên 3).</summary>
    private int selectedDiceIndex = 0;       // 0=Viên 1, 1=Viên 2, 2=Viên 3

    /// <summary>Chỉ số mặt thứ nhất đang được chọn trong Pool (-1 nếu chưa chọn mặt nào).</summary>
    private int selectedPoolIndexA = -1;     // Mặt thứ nhất được chọn trong Pool

    /// <summary>Chỉ số mặt thứ hai đang được chọn trong Pool để ghép cường hóa (-1 nếu chưa chọn cặp).</summary>
    private int selectedPoolIndexB = -1;     // Mặt thứ hai được chọn trong Pool (để kết hợp)

    // UI Root references
    /// <summary>GameObject gốc chứa toàn bộ giao diện Lò Rèn mới được dựng động.</summary>
    private GameObject forgeRootGo;

    /// <summary>Canvas gốc của scene Lò Rèn.</summary>
    private Canvas rootCanvas;

    /// <summary>Nhãn hiển thị thông báo trạng thái (Toast) cho mọi thao tác chọn, gán, báo lỗi hoặc cường hóa.</summary>
    private TextMeshProUGUI statusToastText;

    /// <summary>Coroutine hiện đang chạy bộ đếm tự động đặt lại nội dung thanh thông báo Toast.</summary>
    private Coroutine statusToastCoroutine;

    // Left Panel (Pool)
    /// <summary>Nhãn hiển thị tổng số mặt xúc xắc đang có trong kho dự trữ (Pool).</summary>
    private TextMeshProUGUI poolCountText;

    /// <summary>Transform nội dung của lưới (Grid) chứa các thẻ mặt xúc xắc trong Pool.</summary>
    private Transform poolGridContent;

    /// <summary>Danh sách các GameObject thẻ mặt trong Pool đã được sinh ra để tiện dọn dẹp khi vẽ lại.</summary>
    private readonly List<GameObject> spawnedPoolCardGos = new List<GameObject>();

    // Action Bar (Kết Hợp Cường Hóa)
    /// <summary>Thanh hành động phía dưới bảng Pool, hiển thị hướng dẫn hoặc nút Kết Hợp Cường Hóa.</summary>
    private GameObject combineActionBarGo;

    /// <summary>Văn bản hướng dẫn thao tác trên thanh hành động khi chưa chọn đủ cặp mặt cùng loại.</summary>
    private TextMeshProUGUI combineGuideText;

    /// <summary>Nút bấm kích hoạt quy trình Kết Hợp Cường Hóa 2 mặt giống nhau.</summary>
    private Button combineExecuteBtn;

    /// <summary>Nhãn chữ trên nút Kết Hợp Cường Hóa hiển thị tên và cấp mặt đích.</summary>
    private TextMeshProUGUI combineExecuteBtnText;

    // Right Panel (Dice)
    /// <summary>Danh sách 3 nút Tab chọn chuyển đổi giữa Viên xúc xắc 1, 2 và 3.</summary>
    private readonly List<Button> diceTabButtons = new List<Button>();

    /// <summary>Danh sách nhãn chữ tương ứng của 3 nút Tab viên xúc xắc.</summary>
    private readonly List<TextMeshProUGUI> diceTabLabels = new List<TextMeshProUGUI>();

    /// <summary>Tiêu đề tóm tắt tên viên xúc xắc đang xem và số ô đã mở khóa / còn khóa.</summary>
    private TextMeshProUGUI dieSummaryTitleText;

    /// <summary>Dòng thống kê số lượng từng loại mặt trên viên hiện tại (tối đa 2) và toàn bộ 3 viên (tối đa 4).</summary>
    private TextMeshProUGUI dieSummaryRuleText;

    /// <summary>Transform container chứa 6 ô mặt của viên xúc xắc đang chọn.</summary>
    private Transform dieSlotsContainer;

    /// <summary>Danh sách các GameObject ô mặt xúc xắc đã sinh ra để tiện hủy và dựng lại khi đổi viên hoặc gán mặt.</summary>
    private readonly List<GameObject> spawnedDieSlotGos = new List<GameObject>();

    // Skill Bar
    /// <summary>Thanh công cụ nâng cấp 2 kỹ năng chủ động của nhân vật (Kỹ năng Thường &amp; Tối Thượng).</summary>
    private GameObject skillBarGo;

    /// <summary>Nút nâng cấp Kỹ Năng Thường.</summary>
    private Button upgradeNormalSkillBtn;

    /// <summary>Nhãn chữ trên nút nâng cấp Kỹ Năng Thường (hiển thị cấp hiện tại -> cấp kế và sát thương mới).</summary>
    private TextMeshProUGUI upgradeNormalSkillText;

    /// <summary>Nút nâng cấp Kỹ Năng Tối Thượng (Ultimate).</summary>
    private Button upgradeUltimateSkillBtn;

    /// <summary>Nhãn chữ trên nút nâng cấp Kỹ Năng Tối Thượng.</summary>
    private TextMeshProUGUI upgradeUltimateSkillText;

    /// <summary>Nhãn hiển thị số lượt rèn nâng cấp kỹ năng còn lại (<c>pendingForgeUpgrades</c>).</summary>
    private TextMeshProUGUI pendingUpgradesBadgeText;

    // Confirmation Modal (Hộp thoại xác nhận Cường Hóa)
    /// <summary>Cửa sổ hộp thoại xác nhận trước khi thực hiện gộp cường hóa 2 mặt xúc xắc.</summary>
    private GameObject confirmModalGo;

    /// <summary>Nội dung chi tiết trong hộp thoại xác nhận (mặt nguồn, mặt cấp mới và lưu ý tự nâng cấp trên 3 viên).</summary>
    private TextMeshProUGUI confirmModalBodyText;

    /// <summary>Nút "Có / Xác nhận" trong hộp thoại cường hóa.</summary>
    private Button confirmModalYesBtn;

    /// <summary>Nút "Không / Hủy" trong hộp thoại cường hóa.</summary>
    private Button confirmModalNoBtn;

    /// <summary>
    /// Thuộc tính công khai trả về <see cref="Canvas"/> gốc của giao diện Lò Rèn (dùng cho <see cref="ForgeDraggableCard"/>).
    /// </summary>
    public Canvas RootCanvas => rootCanvas;

    /// <summary>
    /// Thiết lập thể hiện Singleton <see cref="Instance"/> và hủy bản sao trùng lặp nếu có.
    /// </summary>
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Giải phóng tham chiếu Singleton tĩnh khi đối tượng bị hủy (ví dụ khi rời scene TheForge).
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// Đảm bảo dữ liệu túi xúc xắc đã được khởi tạo trong <see cref="GameManager"/> và bắt đầu Coroutine dựng giao diện Lò Rèn.
    /// </summary>
    private void Start()
    {
        GameManager gm = GameManager.ResolveInstance();
        if (gm != null)
        {
            gm.EnsureDiceBagInitialized();
        }

        StartCoroutine(InitLayoutRoutine());
    }

    /// <summary>
    /// Kiểm tra phím Escape mỗi khung hình để mở cửa sổ Cài Đặt (Settings) theo ngữ cảnh Forge nếu chưa có modal nào đang mở.
    /// </summary>
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (!SettingsModalUI.WasEscapeConsumedThisFrame && !SettingsModalUI.IsAnyModalOpen)
            {
                AudioManager.ResolveInstance().PlayButtonClick();
                SettingsModalUI.ToggleOrCreate(
                    rootCanvas != null ? rootCanvas.transform : null,
                    SettingsModalUI.SettingsContext.Forge);
            }
        }
    }

    /// <summary>
    /// Coroutine đợi 1 khung hình để các đối tượng scene sẵn sàng, sau đó ẩn UI cũ, dựng bố cục Lò Rèn mới và vẽ dữ liệu ban đầu.
    /// </summary>
    /// <returns>Enumerator phục vụ Unity Coroutine.</returns>
    private IEnumerator InitLayoutRoutine()
    {
        yield return null;

        HideLegacyUIElements();
        BuildNewForgeLayout();
        RefreshAllUI();
        ShowToast("Nhấp 1 mặt trong Túi rồi nhấp Ô Xúc Xắc để Gán • Nhấp 2 mặt giống nhau để hiện nút Kết Hợp Cường Hóa.");
    }

    /// <summary>
    /// Xử lý khi người chơi nhấp vào một thẻ mặt xúc xắc trong kho dự trữ (Pool) bên trái:
    /// hỗ trợ chọn đơn để gán, bấm lại để bỏ chọn, hoặc chọn thêm mặt thứ hai cùng loại và cùng cấp để ghép cường hóa.
    /// </summary>
    /// <param name="clickedIdx">Chỉ số của thẻ vừa được nhấp trong <c>playerFacePool</c>.</param>
    public void OnPoolCardClicked(int clickedIdx)
    {
        GameManager gm = GameManager.ResolveInstance();
        List<DiceFaceData> pool = gm != null ? gm.playerFacePool : null;
        if (pool == null || clickedIdx < 0 || clickedIdx >= pool.Count) return;

        DiceFaceData clickedFace = pool[clickedIdx];
        if (clickedFace == null) return;

        // CASE 1: Chưa chọn mặt nào -> Chọn mặt thứ nhất
        if (selectedPoolIndexA < 0)
        {
            selectedPoolIndexA = clickedIdx;
            selectedPoolIndexB = -1;
            RefreshLeftPoolUI();
            RefreshCombineActionBar();
            ShowToast($"Đã chọn <b>{clickedFace.faceName} Cấp {clickedFace.level}</b>. Hãy nhấp Ô Xúc Xắc bên phải để gán, hoặc nhấp mặt giống nhau để Kết Hợp.");
            return;
        }

        // CASE 2: Bấm lại chính mặt thứ nhất -> Bỏ chọn toàn bộ
        if (selectedPoolIndexA == clickedIdx)
        {
            selectedPoolIndexA = -1;
            selectedPoolIndexB = -1;
            RefreshLeftPoolUI();
            RefreshCombineActionBar();
            ShowToast("Đã hủy chọn mặt xúc xắc.");
            return;
        }

        // CASE 3: Bấm lại chính mặt thứ hai -> Chỉ bỏ chọn mặt thứ hai, giữ nguyên mặt thứ nhất
        if (selectedPoolIndexB == clickedIdx)
        {
            selectedPoolIndexB = -1;
            RefreshLeftPoolUI();
            RefreshCombineActionBar();
            if (selectedPoolIndexA >= 0 && selectedPoolIndexA < pool.Count && pool[selectedPoolIndexA] != null)
            {
                ShowToast($"Đã hủy chọn mặt thứ hai. Vẫn đang chọn <b>{pool[selectedPoolIndexA].faceName} Cấp {pool[selectedPoolIndexA].level}</b>.");
            }
            return;
        }

        // CASE 4: Đã có mặt thứ nhất, bấm mặt khác -> Kiểm tra có trùng loại và cấp để kết hợp không
        DiceFaceData faceA = (selectedPoolIndexA >= 0 && selectedPoolIndexA < pool.Count) ? pool[selectedPoolIndexA] : null;
        if (faceA != null && faceA.CanMergeWith(clickedFace))
        {
            // Trùng loại & cùng cấp -> Chọn thành cặp kết hợp!
            selectedPoolIndexB = clickedIdx;
            RefreshLeftPoolUI();
            RefreshCombineActionBar();
            ShowToast($"Đã chọn 2 mặt <b>{faceA.faceName} Cấp {faceA.level}</b>. Hãy nhấn nút <b>[ KẾT HỢP ]</b> bên dưới để Cường Hóa!");
        }
        else
        {
            // Không cùng loại / khác cấp -> Chuyển sang chọn mặt mới này làm mặt đơn để gán
            selectedPoolIndexA = clickedIdx;
            selectedPoolIndexB = -1;
            RefreshLeftPoolUI();
            RefreshCombineActionBar();
            ShowToast($"Đã chuyển sang chọn <b>{clickedFace.faceName} Cấp {clickedFace.level}</b>. Nhấp vào Ô Xúc Xắc bên phải để gán.");
        }
    }

    /// <summary>
    /// Xử lý khi người chơi nhấp vào một ô mặt trên viên xúc xắc bên phải:
    /// nếu đang chọn sẵn một mặt trong Pool thì thực hiện gán đè vào ô đó; ngược lại hiển thị thông tin hướng dẫn của ô.
    /// </summary>
    /// <param name="dieIdx">Chỉ số viên xúc xắc chứa ô được nhấp (0..2).</param>
    /// <param name="slotIdx">Chỉ số ô mặt trên viên xúc xắc (0..5).</param>
    public void OnDieSlotClicked(int dieIdx, int slotIdx)
    {
        GameManager gm = GameManager.ResolveInstance();
        if (gm == null) return;

        // Nếu đã có mặt được chọn trong Pool -> Thực hiện gán qua GameManager và phản hồi kết quả qua Toast
        if (selectedPoolIndexA >= 0 && selectedPoolIndexA < gm.playerFacePool.Count)
        {
            DiceFaceData faceToEquip = gm.playerFacePool[selectedPoolIndexA];
            bool success = gm.EquipFaceFromPoolToDie(selectedPoolIndexA, dieIdx, slotIdx, out string errorMessage);

            if (success)
            {
                ShowToast($"[GÁN THÀNH CÔNG] Đã gán <b>{faceToEquip.faceName} Cấp {faceToEquip.level}</b> vào Ô #{slotIdx + 1}! Mặt trong Pool vẫn được giữ nguyên.");
                RefreshRightDiceUI();
            }
            else
            {
                ShowToast($"[KHÔNG THỂ GÁN] {errorMessage}");
            }
            return;
        }

        // Nếu chưa chọn mặt nào trong Pool -> Hiển thị trạng thái hiện tại của ô (Khóa / Đã có mặt / Trống)
        if (dieIdx >= 0 && dieIdx < gm.playerDiceBag.Count && slotIdx >= 0 && slotIdx < DiceInstance.FACES_COUNT)
        {
            DiceInstance die = gm.playerDiceBag[dieIdx];
            if (die == null) return;
            if (die.IsSlotLocked(slotIdx))
            {
                ShowToast("[KHÓA] Ô này đang bị khóa! Vượt thêm Ải trên Bản Đồ để mở khóa.");
            }
            else if (die.faces[slotIdx] != null && die.faces[slotIdx].GetResolvedSkillKind() != DiceSkillKind.Blank)
            {
                ShowToast($"Ô #{slotIdx + 1}: <b>{die.faces[slotIdx].faceName} Cấp {die.faces[slotIdx].level}</b>. Hãy chọn 1 mặt trong Túi bên trái rồi nhấp vào đây để thay thế.");
            }
            else
            {
                ShowToast($"Ô #{slotIdx + 1} đang trống. Hãy chọn 1 mặt trong Túi bên trái rồi nhấp vào đây để gán.");
            }
        }
    }

    // =========================================================================
    // 8. XỬ LÝ NÚT KẾT HỢP & HỘP THOẠI XÁC NHẬN CƯỜNG HÓA
    // =========================================================================

    /// <summary>
    /// Xử lý khi người chơi nhấn nút [KẾT HỢP CƯỜNG HÓA]: kiểm tra hợp lệ cặp mặt A-B,
    /// tính trước thông số mặt cấp tiếp theo và bật hộp thoại xác nhận.
    /// </summary>
    private void OnCombineExecuteButtonClicked()
    {
        GameManager gm = GameManager.ResolveInstance();
        List<DiceFaceData> pool = gm != null ? gm.playerFacePool : null;
        if (pool == null ||
            selectedPoolIndexA < 0 || selectedPoolIndexA >= pool.Count ||
            selectedPoolIndexB < 0 || selectedPoolIndexB >= pool.Count ||
            selectedPoolIndexA == selectedPoolIndexB)
        {
            return;
        }

        DiceFaceData faceA = pool[selectedPoolIndexA];
        DiceFaceData faceB = pool[selectedPoolIndexB];
        if (faceA == null || faceB == null || !faceA.CanMergeWith(faceB))
        {
            ShowToast("[CHÚ Ý] Chỉ có thể kết hợp 2 mặt CÙNG LOẠI và CÙNG CẤP!");
            return;
        }

        // Tính toán trước cấp độ và giá trị V mới để hiển thị xem trước trong hộp thoại xác nhận
        int nextLevel = faceA.level + 1;
        int nextValue = DiceFaceData.CalculateUpgradedValue(faceA.GetResolvedSkillKind(), nextLevel, faceA.valueV);

        // Hiển thị hộp thoại hỏi người chơi (tính preview trực tiếp, không tạo ScriptableObject thừa)
        if (confirmModalGo != null && confirmModalBodyText != null)
        {
            confirmModalBodyText.text =
                $"<b>Bạn có muốn cường hoá mặt xúc xắc này không?</b>\n\n" +
                $"Gộp 2 mặt: <b>{faceA.faceName} Cấp {faceA.level}</b>\n" +
                $"---> Tạo thành: <b><color=#fbbf24>{faceA.faceName} Cấp {nextLevel}</color></b> (+{nextValue})\n\n" +
                $"<i>(Lưu ý: Tất cả các mặt '{faceA.faceName} Cấp {faceA.level}' đang gắn trên cả 3 viên xúc xắc sẽ <b>tự động thay thế thành mặt Cấp {nextLevel}</b> mới này!)</i>";

            confirmModalGo.SetActive(true);
        }
    }

    /// <summary>
    /// Xử lý khi người chơi xác nhận "Có" trên hộp thoại cường hóa: gọi <see cref="GameManager.MergeFacesInPoolAndUpgradeDice"/>,
    /// đóng hộp thoại, đặt lại lựa chọn và làm mới toàn bộ giao diện Lò Rèn.
    /// </summary>
    private void OnConfirmMergeYesClicked()
    {
        GameManager gm = GameManager.ResolveInstance();
        if (gm == null) return;

        // Thực hiện gộp 2 mặt trong Pool và tự động nâng cấp các mặt tương ứng trên cả 3 viên xúc xắc
        bool merged = gm.MergeFacesInPoolAndUpgradeDice(selectedPoolIndexA, selectedPoolIndexB, out DiceFaceData upgradedFace, out int autoUpgradedCount);

        if (confirmModalGo != null)
        {
            confirmModalGo.SetActive(false);
        }

        if (merged && upgradedFace != null)
        {
            // Xóa trạng thái chọn cũ vì danh sách Pool vừa thay đổi chỉ số
            selectedPoolIndexA = -1;
            selectedPoolIndexB = -1;
            RefreshAllUI();
            ShowToast($"[CƯỜNG HÓA THÀNH CÔNG] Đã tạo <b>{upgradedFace.faceName} Cấp {upgradedFace.level}</b> (+{upgradedFace.valueV})! Tự động nâng cấp {autoUpgradedCount} mặt trên các viên xúc xắc.");
        }
        else
        {
            ShowToast("[CHÚ Ý] Không thể cường hóa mặt xúc xắc!");
        }
    }

    // =========================================================================
    // 9. HỖ TRỢ KÉO THẢ (DRAG & DROP) TƯƠNG THÍCH ĐỒNG BỘ
    // =========================================================================

    /// <summary>
    /// Xử lý nghiệp vụ khi một thẻ <see cref="ForgeDraggableCard"/> được thả lên một thẻ/ô khác:
    /// - Thả từ Pool vào DieSlot: gán mặt đó vào ô xúc xắc.
    /// - Thả từ Pool vào thẻ khác trong Pool: kiểm tra điều kiện ghép và mở hộp thoại cường hóa ở frame kế tiếp.
    /// </summary>
    /// <param name="source">Thẻ nguồn đang được người chơi kéo.</param>
    /// <param name="target">Thẻ hoặc ô đích nhận sự kiện thả.</param>
    public void HandleCardDrop(ForgeDraggableCard source, ForgeDraggableCard target)
    {
        if (source == null || target == null) return;
        GameManager gm = GameManager.ResolveInstance();
        if (gm == null) return;

        // Kéo thẻ trong Pool thả vào Ô Xúc Xắc -> Gán đè mặt vào ô đích
        if (source.location == ForgeDraggableCard.CardLocation.Pool && target.location == ForgeDraggableCard.CardLocation.DieSlot)
        {
            bool success = gm.EquipFaceFromPoolToDie(source.poolIndex, target.dieIndex, target.slotIndex, out string errorMsg);
            if (success)
            {
                ShowToast($"[GÁN THÀNH CÔNG] Đã gán mặt vào Ô #{target.slotIndex + 1}! Mặt trong Pool vẫn được giữ nguyên.");
                RefreshRightDiceUI();
            }
            else
            {
                ShowToast($"[KHÔNG THỂ GÁN] {errorMsg}");
            }
            return;
        }

        // Kéo thẻ trong Pool thả vào thẻ khác trong Pool để Cường Hóa (trì hoãn 1 frame để OnEndDrag kết thúc an toàn)
        if (source.location == ForgeDraggableCard.CardLocation.Pool && target.location == ForgeDraggableCard.CardLocation.Pool)
        {
            int idxA = source.poolIndex;
            int idxB = target.poolIndex;
            List<DiceFaceData> pool = gm.playerFacePool;
            if (idxA != idxB && pool != null && idxA >= 0 && idxA < pool.Count && idxB >= 0 && idxB < pool.Count)
            {
                DiceFaceData faceA = pool[idxA];
                DiceFaceData faceB = pool[idxB];
                if (faceA != null && faceB != null && faceA.CanMergeWith(faceB))
                {
                    StartCoroutine(DeferredCombineDropRoutine(idxA, idxB));
                }
                else
                {
                    ShowToast("[CHÚ Ý] Chỉ có thể kết hợp 2 mặt CÙNG LOẠI và CÙNG CẤP!");
                }
            }
        }
    }

    /// <summary>
    /// Coroutine trì hoãn 1 khung hình sau thao tác kéo-thả ghép đôi để <c>OnEndDrag</c> hoàn tất trả thẻ về vị trí cũ
    /// trước khi làm mới UI Pool và mở hộp thoại xác nhận cường hóa.
    /// </summary>
    /// <param name="idxA">Chỉ số mặt thứ nhất trong Pool.</param>
    /// <param name="idxB">Chỉ số mặt thứ hai trong Pool.</param>
    /// <returns>Enumerator phục vụ Unity Coroutine.</returns>
    private IEnumerator DeferredCombineDropRoutine(int idxA, int idxB)
    {
        yield return null;
        selectedPoolIndexA = idxA;
        selectedPoolIndexB = idxB;
        RefreshLeftPoolUI();
        RefreshCombineActionBar();
        OnCombineExecuteButtonClicked();
    }

    /// <summary>
    /// Hiển thị thông báo ngắn (Toast) trên thanh trạng thái Lò Rèn và đặt bộ đếm tự khôi phục hướng dẫn mặc định sau 6 giây.
    /// </summary>
    /// <param name="message">Nội dung thông báo cần hiển thị (hỗ trợ RichText).</param>
    public void ShowToast(string message)
    {
        if (statusToastText == null) return;
        statusToastText.text = message;

        // Dừng bộ đếm cũ (nếu có) để gia hạn đủ 6 giây cho thông báo mới nhất
        if (statusToastCoroutine != null)
        {
            StopCoroutine(statusToastCoroutine);
        }
        statusToastCoroutine = StartCoroutine(ToastFadeRoutine());
    }

    /// <summary>
    /// Coroutine chờ 6 giây sau khi hiện thông báo Toast rồi trả thanh trạng thái về dòng hướng dẫn mặc định.
    /// </summary>
    /// <returns>Enumerator phục vụ Unity Coroutine.</returns>
    private IEnumerator ToastFadeRoutine()
    {
        yield return new WaitForSeconds(6f);
        if (statusToastText != null)
        {
            statusToastText.text = "Nhấp 1 mặt trong Túi rồi nhấp Ô Xúc Xắc để Gán • Nhấp 2 mặt giống nhau để Kết Hợp Cường Hóa.";
        }
    }

    // =========================================================================
    // 10. HELPER UI METHODS
    // =========================================================================

    /// <summary>
    /// Ánh xạ loại kỹ năng mặt xúc xắc sang hình ảnh <see cref="Sprite"/> biểu tượng tương ứng đã gán trong Inspector.
    /// </summary>
    /// <param name="kind">Loại kỹ năng của mặt xúc xắc.</param>
    /// <returns>Sprite biểu tượng phù hợp (hoặc <see cref="diceFaceBlankSprite"/> cho mặt trống/mặc định).</returns>
    private Sprite GetSpriteForSkill(DiceSkillKind kind)
    {
        switch (kind)
        {
            case DiceSkillKind.Strike:
            case DiceSkillKind.HeavySlash:
            case DiceSkillKind.Vampiric:
                return diceFaceAttackSprite;
            case DiceSkillKind.Block:
            case DiceSkillKind.IronWall:
                return diceFaceShieldSprite;
            case DiceSkillKind.Regenerate:
            case DiceSkillKind.Purify:
                return diceFaceHealSprite;
            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
            case DiceSkillKind.Overcharge:
                return diceFaceEnergySprite;
            case DiceSkillKind.PoisonSting:
                return diceFacePoisonSprite;
            case DiceSkillKind.Ignite:
                return diceFaceFireSprite;
            case DiceSkillKind.ShockStun:
                return diceFaceLightningSprite;
            default:
                return diceFaceBlankSprite;
        }
    }

}
