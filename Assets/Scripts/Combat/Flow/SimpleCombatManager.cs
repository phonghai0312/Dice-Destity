using UnityEngine; // Thư viện lõi Unity: MonoBehaviour, GameObject, Transform, Color, Mathf, Random, Input, Coroutine, WaitForSeconds.
using UnityEngine.UI; // Cung cấp các thành phần giao diện UI như Image, Button, Outline.
using System.Collections; // Cung cấp giao diện IEnumerator cho các Coroutine điều phối chuỗi hoạt ảnh & vòng lặp lượt đánh.
using System.Collections.Generic; // Cung cấp List<T> và Dictionary<TKey, TValue> quản lý ô xúc xắc, màu gốc và coroutine thanh máu.

/// <summary>
/// SimpleCombatManager — Điều phối toàn bộ vòng lặp chiến đấu &amp; Giao diện Chiến thuật theo GDD:
/// - Máy trạng thái 5 pha (RoundStart -&gt; PlayerRoll -&gt; PlayerAction -&gt; EnemyExecution -&gt; RoundEnd)
/// - Hệ thống 3 viên xúc xắc 6 mặt từ GameManager.playerDiceBag + Strategy Pattern (IDiceAction)
/// - Hệ thống Hoạt ảnh Hành động Nhân vật riêng biệt cho từng loại Xúc xắc (Chém, Trọng kích, Hút máu,
///   Gồng hồi máu, Thanh tẩy, Dựng khiên, Bất khuất, Đâm độc, Giáng sấm choáng, Gồng cuồng nộ)
/// - Bố cục tổng quát 4 Phân khu (Top Header, Battlefield Arena với HUD dưới chân nhân vật,
///   Tactical Tooltip Bar, và Khay Xúc Xắc 3 cột cân đối).
/// </summary>
public partial class SimpleCombatManager : MonoBehaviour
{
    /// <summary>
    /// Các pha của máy trạng thái vòng lặp chiến đấu theo lượt (5 pha chính + trạng thái kết thúc).
    /// </summary>
    public enum CombatPhase
    {
        /// <summary>Đầu hiệp: cập nhật trạng thái đầu lượt, chọn Ý định của Quái vật, kiểm tra Choáng Hiệp Sĩ.</summary>
        RoundStart,
        /// <summary>Pha gieo xúc xắc: tung 3 viên xúc xắc từ túi người chơi kèm hiệu ứng lắc.</summary>
        PlayerRoll,
        /// <summary>Pha hành động của người chơi: kéo thả xúc xắc, dùng kỹ năng, Re-roll, Undo hoặc End Turn.</summary>
        PlayerAction,
        /// <summary>Pha hành động của Quái vật: kiểm tra Choáng Quái vật hoặc thực thi Ý định đã dự báo.</summary>
        EnemyExecution,
        /// <summary>Cuối hiệp: kích hoạt sát thương theo thời gian (Độc, Thiêu đốt) và giảm Suy yếu.</summary>
        RoundEnd,
        /// <summary>Trận đấu đã kết thúc (Thắng hoặc Thua), khóa toàn bộ tương tác chiến đấu.</summary>
        CombatOver
    }

    [Header("Entities")]
    /// <summary>Thực thể chiến đấu đại diện cho Hiệp Sĩ (Người chơi).</summary>
    public BattleEntity playerEntity;

    /// <summary>Thực thể chiến đấu đại diện cho Quái Vật hiện tại.</summary>
    public BattleEntity enemyEntity;

    [Header("HP Bar Fill Images")]
    /// <summary>Thanh fill máu của Hiệp Sĩ (tỉ lệ anchorMax.x = currentHP / maxHP).</summary>
    public Image playerHPFill;  // anchorMax.x = currentHP/maxHP

    /// <summary>Thanh fill máu của Quái Vật.</summary>
    public Image enemyHPFill;

    [Header("HP Label Text")]
    /// <summary>Nhãn chữ (TextMeshPro) hiển thị số máu của Hiệp Sĩ.</summary>
    public Component playerHPLabel;   // TMPro

    /// <summary>Nhãn chữ (TextMeshPro) hiển thị số máu của Quái Vật.</summary>
    public Component enemyHPLabel;

    [Header("Enemy Label")]
    /// <summary>Nhãn chữ hiển thị tên Quái Vật kèm tiến độ ải hiện tại.</summary>
    public Component enemyNameLabel;

    /// <summary>Ảnh nền đấu trường của CombatScene (thay đổi theo từng ải).</summary>
    public Image backgroundImage;

    /// <summary>Ảnh chân dung / sprite của Quái Vật trên đấu trường.</summary>
    public Image enemyPortraitImage;

    /// <summary>Ảnh chân dung / sprite của Hiệp Sĩ trên đấu trường.</summary>
    public Image playerPortraitImage;

    [Header("Dice Slots")]
    /// <summary>Danh sách các GameObject ô xúc xắc hiển thị trên khay xúc xắc.</summary>
    public List<GameObject> diceSlots = new List<GameObject>();

    [Header("Buttons")]
    /// <summary>Nút Kết thúc lượt (End Turn) để chốt hành động và chuyển sang pha Quái vật.</summary>
    public Button endTurnButton;

    /// <summary>Nút Gieo lại (Re-roll) để gieo lại các viên xúc xắc được chọn hoặc chưa dùng.</summary>
    public Button rerollButton;

    /// <summary>Nút Hoàn tác (Undo) để quay lại trạng thái trước bước hành động gần nhất.</summary>
    public Button undoButton;

    [Header("Dice Face Sprites (Assets/Art)")]
    /// <summary>Biểu tượng mặt xúc xắc nhóm Tấn công.</summary>
    public Sprite diceFaceAttackSprite;

    /// <summary>Biểu tượng mặt xúc xắc nhóm Phòng thủ / Giáp.</summary>
    public Sprite diceFaceShieldSprite;

    /// <summary>Biểu tượng mặt xúc xắc nhóm Độc.</summary>
    public Sprite diceFacePoisonSprite;

    /// <summary>Biểu tượng mặt xúc xắc nhóm Lửa / Thiêu đốt.</summary>
    public Sprite diceFaceFireSprite;

    /// <summary>Biểu tượng mặt xúc xắc nhóm Năng lượng.</summary>
    public Sprite diceFaceEnergySprite;

    /// <summary>Biểu tượng mặt xúc xắc nhóm Hồi máu / Thanh tẩy.</summary>
    public Sprite diceFaceHealSprite;

    /// <summary>Biểu tượng mặt xúc xắc nhóm Sét / Choáng.</summary>
    public Sprite diceFaceLightningSprite;

    /// <summary>Biểu tượng mặt xúc xắc Trống / Bị khóa.</summary>
    public Sprite diceFaceBlankSprite;

    [Header("Character Active Skills (Normal & Ultimate)")]
    /// <summary>Chi phí Năng lượng gốc của Kỹ năng Thường trong trận đấu hiện tại.</summary>
    public int normalSkillBaseCost = 2;

    /// <summary>Sát thương hiện tại của Kỹ năng Thường (đồng bộ theo cấp kỹ năng từ GameManager).</summary>
    public int normalSkillDamage = 5;

    /// <summary>Chi phí Năng lượng gốc của Kỹ năng Tối thượng trong trận đấu hiện tại.</summary>
    public int ultimateSkillBaseCost = 6;

    /// <summary>Sát thương hiện tại của Kỹ năng Tối thượng (đồng bộ từ GameManager).</summary>
    public int ultimateSkillDamage = 14;

    /// <summary>Số tầng Thiêu đốt hiện tại của Kỹ năng Tối thượng (đồng bộ từ GameManager).</summary>
    public int ultimateSkillBurnStacks = 4;

    [Header("Runtime Combat State")]
    /// <summary>Pha hiện tại của máy trạng thái chiến đấu.</summary>
    public CombatPhase currentPhase = CombatPhase.RoundStart;

    /// <summary>Số thứ tự hiệp đấu hiện tại (bắt đầu từ 1 khi bước vào hiệp đầu tiên).</summary>
    public int currentRound = 0;

    /// <summary>Số lượt Re-roll còn lại của người chơi trong hiệp hiện tại.</summary>
    private int rerollsLeft = 1;

    /// <summary>Mô hình khay xúc xắc quản lý mặt đã gieo, trạng thái đã dùng và danh sách ô đang chọn.</summary>
    private readonly CombatDiceTray tray = new CombatDiceTray();

    /// <summary>Màu nền gốc của từng ô xúc xắc dùng để khôi phục hiển thị khi làm mới UI.</summary>
    private readonly List<Color> slotBaseColors = new List<Color>();

    /// <summary>Dữ liệu ScriptableObject của Quái Vật ở ải hiện tại.</summary>
    private EnemyData currentEnemyData;

    /// <summary>Ý định hành động dự báo của Quái Vật trong hiệp đấu hiện tại.</summary>
    private EnemyIntentStep currentEnemyIntent;

    /// <summary>Chỉ số ải hiện tại đang chiến đấu (1..3).</summary>
    private int currentStage = 1;

    /// <summary>Tham chiếu tới CommandManager quản lý ngăn xếp Undo trong trận đấu.</summary>
    private CommandManager commandManager;

    /// <summary>Cờ khóa đầu vào khi hệ thống đang chạy hoạt ảnh gieo xúc xắc, kỹ năng hoặc chuyển pha.</summary>
    private bool isAnimating = false;

    /// <summary>Cờ đánh dấu trận đấu đã kết thúc (tránh gọi trùng luồng thắng/thua).</summary>
    private bool combatEnded = false;

    /// <summary>Bộ điều khiển hoạt ảnh hành động cho sprite Hiệp Sĩ.</summary>
    private CharacterSpriteAnimator playerAnimator;

    /// <summary>Bộ điều khiển hoạt ảnh hành động cho sprite Quái Vật.</summary>
    private CharacterSpriteAnimator enemyAnimator;

    /// <summary>Khoảng chờ tái sử dụng (0.05s) cho mỗi bước rung lắc khi gieo xúc xắc.</summary>
    private static readonly WaitForSeconds RollTickWait = new WaitForSeconds(0.05f);

    /// <summary>Bảng lưu Coroutine nội suy thanh máu đang chạy theo từng Image để hủy nếu có cập nhật mới.</summary>
    private readonly Dictionary<Image, Coroutine> hpLerpCoroutines = new Dictionary<Image, Coroutine>();

    // Runtime UI Elements
    /// <summary>Nhãn hiển thị trạng thái (Giáp, Độc, Thiêu đốt, Choáng, Suy yếu...) của Hiệp Sĩ.</summary>
    private TMPro.TextMeshProUGUI playerStatusLabel;

    /// <summary>Nhãn hiển thị trạng thái của Quái Vật.</summary>
    private TMPro.TextMeshProUGUI enemyStatusLabel;

    /// <summary>Nhãn hiển thị Ý định hành động (Intent) sắp tới của Quái Vật.</summary>
    private TMPro.TextMeshProUGUI enemyIntentLabel;

    /// <summary>Nhãn huy hiệu hiển thị số hiệp và pha hiện tại.</summary>
    private TMPro.TextMeshProUGUI turnBadgeLabel;

    /// <summary>Ảnh nền khung Ý định của Quái Vật (đổi màu nhấn mạnh theo loại chiêu).</summary>
    private Image enemyIntentBgImage;

    /// <summary>Viền Outline của khung Ý định Quái Vật.</summary>
    private Outline enemyIntentOutline;

    /// <summary>Nhãn chữ hiển thị gợi ý / Tooltip chiến thuật ở thanh giữa màn hình.</summary>
    private TMPro.TextMeshProUGUI tooltipLabel;

    /// <summary>Panel chứa thanh Tooltip chiến thuật.</summary>
    private GameObject tooltipPanel;

    /// <summary>Nhãn hiển thị tiến độ ải trên thanh tiêu đề.</summary>
    private TMPro.TextMeshProUGUI stageProgressLabel;

    /// <summary>Vòng tròn sáng dưới chân Hiệp Sĩ bật lên khi kéo xúc xắc hỗ trợ.</summary>
    private Image playerTargetRing;

    /// <summary>Vòng tròn sáng dưới chân Quái Vật bật lên khi kéo xúc xắc tấn công.</summary>
    private Image enemyTargetRing;

    // Character Skill & Energy Bar UI Elements
    /// <summary>Thành phần UI quản lý thanh Năng lượng và 2 nút Kỹ năng nhân vật (Thường &amp; Tối thượng).</summary>
    private CharacterSkillBarUI characterSkillBarUI;

    /// <summary>
    /// Tự động nạp các Sprite mặt xúc xắc từ thư mục Assets/Art/Dice/Faces khi chạy trong Unity Editor
    /// nếu trường tương ứng chưa được gán trên Inspector.
    /// </summary>
    private void EnsureDiceSpritesLoaded()
    {
#if UNITY_EDITOR
        if (diceFaceAttackSprite == null)
            diceFaceAttackSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Dice/Faces/Dice_Face_Attack.png");
        if (diceFaceShieldSprite == null)
            diceFaceShieldSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Dice/Faces/Dice_Face_Shield.png");
        if (diceFacePoisonSprite == null)
            diceFacePoisonSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Dice/Faces/Dice_Face_Poison.png");
        if (diceFaceFireSprite == null)
            diceFaceFireSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Dice/Faces/Dice_Face_Fire.png");
        if (diceFaceEnergySprite == null)
            diceFaceEnergySprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Dice/Faces/Dice_Face_Energy.png");
        if (diceFaceHealSprite == null)
            diceFaceHealSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Dice/Faces/Dice_Face_Heal.png");
        if (diceFaceLightningSprite == null)
            diceFaceLightningSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Dice/Faces/Dice_Face_Lightning.png");
        if (diceFaceBlankSprite == null)
            diceFaceBlankSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Dice/Faces/Dice_Face_Blank.png");
#endif
    }

    /// <summary>
    /// Hàm vòng đời Unity: khởi tạo toàn bộ hạ tầng trận đấu theo đúng trình tự:
    /// đảm bảo GameManager/CameraShake/CommandManager, tái cấu trúc bố cục UI đấu trường, gắn Animator,
    /// nạp dữ liệu ải, đăng ký sự kiện thực thể, thiết lập khay xúc xắc/nút bấm và bắt đầu Hiệp 1.
    /// </summary>
    private void Start()
    {
        GameManager.ResolveInstance();
        EnsureDiceSpritesLoaded();

        // Đảm bảo Camera chính có component CameraShake để rung màn hình khi trúng đòn
        if (Camera.main != null && Camera.main.GetComponent<CameraShake>() == null)
        {
            Camera.main.gameObject.AddComponent<CameraShake>();
        }

        // Tìm hoặc tạo mới CommandManager để quản lý lịch sử Undo trong trận
        commandManager = FindAnyObjectByType<CommandManager>();
        if (commandManager == null)
        {
            GameObject cmdObj = new GameObject("CommandManager");
            commandManager = cmdObj.AddComponent<CommandManager>();
        }

        // Tự động dò tìm ảnh chân dung Hiệp Sĩ và Quái Vật nếu chưa gán sẵn
        if (playerPortraitImage == null && playerEntity != null)
        {
            Transform pImg = playerEntity.transform.Find("PlayerSprite");
            if (pImg != null) playerPortraitImage = pImg.GetComponent<Image>();
        }

        if (enemyPortraitImage == null && enemyEntity != null)
        {
            Transform eImg = enemyEntity.transform.Find("EnemySprite");
            if (eImg != null) enemyPortraitImage = eImg.GetComponent<Image>();
        }

        // Thiết kế lại bố cục tổng quát của CombatScene trước khi gắn Animator để lấy đúng tọa độ chuẩn
        ApplyRedesignedCombatLayout();
        EnsureDropTargetsConfigured();
        EnsureRuntimeCombatOverlays();

        // Gắn và làm mới gốc tọa độ cho CharacterSpriteAnimator
        if (playerPortraitImage != null)
        {
            playerPortraitImage.preserveAspect = true;
            playerAnimator = playerPortraitImage.GetComponent<CharacterSpriteAnimator>();
            if (playerAnimator == null) playerAnimator = playerPortraitImage.gameObject.AddComponent<CharacterSpriteAnimator>();
            playerAnimator.RefreshOriginTransform();
        }
        if (enemyPortraitImage != null)
        {
            enemyPortraitImage.preserveAspect = true;
            enemyAnimator = enemyPortraitImage.GetComponent<CharacterSpriteAnimator>();
            if (enemyAnimator == null) enemyAnimator = enemyPortraitImage.gameObject.AddComponent<CharacterSpriteAnimator>();
            enemyAnimator.RefreshOriginTransform();
        }

        // Nạp chỉ số ải, kết nối Observer Event, cấu hình khay xúc xắc và bắt đầu hiệp đấu đầu tiên
        LoadStageData();
        RegisterEntityEvents();
        playerEntity?.NotifyAllStats();
        enemyEntity?.NotifyAllStats();
        SetupDiceSlots();
        SetupActionButtons();

        StartCoroutine(BeginRoundCoroutine());
    }

    /// <summary>
    /// Hàm vòng đời Unity: hủy đăng ký toàn bộ sự kiện khỏi BattleEntity để tránh rò rỉ bộ nhớ hoặc callback lỗi.
    /// </summary>
    private void OnDestroy()
    {
        UnregisterEntityEvents();
    }

    /// <summary>
    /// Hàm vòng đời Unity chạy mỗi khung hình: lắng nghe phím tắt trong pha PlayerAction
    /// (Z = Hoàn tác, 1 = Kỹ năng Thường, 2 = Kỹ năng Tối thượng) khi không có bảng Cài đặt mở.
    /// </summary>
    private void Update()
    {
        if (SettingsModalUI.IsAnyModalOpen) return;

        // Phím tắt trong pha PlayerAction: Z = Undo, 1 = Skill Thường, 2 = Skill Tối Thượng
        if (!isAnimating && !combatEnded && currentPhase == CombatPhase.PlayerAction)
        {
            if (Input.GetKeyDown(KeyCode.Z))
            {
                UndoLastDiceAction();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            {
                TryCastNormalSkill();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            {
                TryCastUltimateSkill();
            }
        }
    }

    // =========================================================================
    // 2. KHỞI TẠO DỮ LIỆU MÀN CHƠI & UI ĐỘNG
    // =========================================================================

    /// <summary>
    /// Nạp dữ liệu ải hiện tại từ GameManager: cập nhật thông số kỹ năng nhân vật, lấy EnemyData tương ứng,
    /// khởi tạo chỉ số HP/Giáp cho Quái Vật và Hiệp Sĩ, cập nhật hình nền/chân dung/tiêu đề và phát nhạc nền chiến đấu.
    /// </summary>
    private void LoadStageData()
    {
        GameManager gm = GameManager.ResolveInstance();
        if (gm != null)
        {
            gm.EnsureDiceBagInitialized();
            currentStage = Mathf.Max(1, gm.currentStageIndex);

            // Đồng bộ thông số 2 kỹ năng nhân vật theo cấp độ đã nâng ở Lò Rèn
            normalSkillBaseCost = GameManager.Instance.normalSkillBaseCost;
            normalSkillDamage = GameManager.Instance.GetNormalSkillDamage();
            ultimateSkillBaseCost = GameManager.Instance.ultimateSkillBaseCost;
            ultimateSkillDamage = GameManager.Instance.GetUltimateSkillDamage();
            ultimateSkillBurnStacks = GameManager.Instance.GetUltimateSkillBurnStacks();

            // Lấy dữ liệu quái vật tương ứng với ải hiện tại (1-based -> 0-based)
            if (GameManager.Instance.stageEnemies != null &&
                currentStage - 1 < GameManager.Instance.stageEnemies.Length)
            {
                currentEnemyData = GameManager.Instance.stageEnemies[currentStage - 1];
            }
        }
        else
        {
            currentStage = 1;
            currentEnemyData = null;
        }

        // Giá trị dự phòng chuẩn GDD theo từng ải trong trường hợp thiếu EnemyData
        string displayEnemyName = currentStage == 3 ? "Minotaur Boss" : (currentStage == 2 ? "Armored Orc" : "Goblin Scout");
        int canonicalEnemyHP = currentStage == 3 ? 60 : (currentStage == 2 ? 35 : 20);
        int startingShield = currentStage == 2 ? 5 : 0;

        if (currentEnemyData != null)
        {
            if (!string.IsNullOrWhiteSpace(currentEnemyData.enemyName))
            {
                displayEnemyName = currentEnemyData.enemyName;
            }
            currentEnemyData.GetCanonicalStats(currentStage, out canonicalEnemyHP, out startingShield);

            if (backgroundImage != null && currentEnemyData.backgroundSprite != null)
                backgroundImage.sprite = currentEnemyData.backgroundSprite;
            if (enemyPortraitImage != null && currentEnemyData.enemySprite != null)
                enemyPortraitImage.sprite = currentEnemyData.enemySprite;
        }

        if (enemyEntity != null)
        {
            enemyEntity.Initialize(currentEnemyData, canonicalEnemyHP, startingShield);
        }

        int totalStages = gm != null ? gm.GetTotalStages() : 3;
        if (enemyNameLabel != null)
        {
            SetTMPText(enemyNameLabel, $"{displayEnemyName.ToUpper()} (ẢI {currentStage}/{totalStages})");
        }

        // Khởi tạo chỉ số Hiệp Sĩ (giữ lượng HP hiện tại xuyên suốt hành trình)
        if (playerEntity != null)
        {
            int maxHP = GameManager.Instance != null ? GameManager.Instance.playerMaxHP : 70;
            int curHP = GameManager.Instance != null && GameManager.Instance.playerCurrentHP > 0
                ? GameManager.Instance.playerCurrentHP
                : maxHP;

            playerEntity.Initialize(null, maxHP, 0);
            playerEntity.SetHP(Mathf.Clamp(curHP, 1, maxHP), maxHP);
        }

        UpdateStageProgressUI();
        AudioManager.ResolveInstance().PlayCombatBgmForStage(currentStage, totalStages);
    }

    /// <summary>
    /// Đảm bảo cả đối tượng thực thể và ảnh chân dung của Hiệp Sĩ lẫn Quái Vật đều có component DropTarget
    /// để nhận sự kiện kéo thả xúc xắc.
    /// </summary>
    private void EnsureDropTargetsConfigured()
    {
        if (enemyEntity != null)
        {
            EnsureDropTargetOnObject(enemyEntity.gameObject, DropTarget.TargetType.Enemy);
        }
        if (enemyPortraitImage != null)
        {
            EnsureDropTargetOnObject(enemyPortraitImage.gameObject, DropTarget.TargetType.Enemy);
        }

        if (playerEntity != null)
        {
            EnsureDropTargetOnObject(playerEntity.gameObject, DropTarget.TargetType.Player);
        }
        if (playerPortraitImage != null)
        {
            EnsureDropTargetOnObject(playerPortraitImage.gameObject, DropTarget.TargetType.Player);
        }
    }

    /// <summary>
    /// Gắn (nếu chưa có) và cấu hình loại mục tiêu cùng tham chiếu SimpleCombatManager cho một GameObject nhận kéo thả.
    /// </summary>
    /// <param name="targetObj">GameObject cần gắn DropTarget.</param>
    /// <param name="type">Loại mục tiêu (Player hoặc Enemy).</param>
    private void EnsureDropTargetOnObject(GameObject targetObj, DropTarget.TargetType type)
    {
        if (targetObj == null) return;
        DropTarget dt = targetObj.GetComponent<DropTarget>();
        if (dt == null) dt = targetObj.AddComponent<DropTarget>();
        dt.targetType = type;
        dt.combatManager = this;
    }

    /// <summary>
    /// Đăng ký lắng nghe các sự kiện Observer (HP, Sát thương, Hồi máu, Giáp, Năng lượng, Trạng thái)
    /// từ cả Hiệp Sĩ và Quái Vật.
    /// </summary>
    private void RegisterEntityEvents()
    {
        if (playerEntity != null)
        {
            playerEntity.OnHPChanged += HandlePlayerHPChanged;
            playerEntity.OnDamageTaken += HandlePlayerDamageTaken;
            playerEntity.OnHealed += HandlePlayerHealed;
            playerEntity.OnShieldChanged += HandlePlayerShieldChanged;
            playerEntity.OnEnergyChanged += HandlePlayerEnergyChanged;
            playerEntity.OnStatusChanged += HandlePlayerStatusChanged;
        }

        if (enemyEntity != null)
        {
            enemyEntity.OnHPChanged += HandleEnemyHPChanged;
            enemyEntity.OnDamageTaken += HandleEnemyDamageTaken;
            enemyEntity.OnHealed += HandleEnemyHealed;
            enemyEntity.OnShieldChanged += HandleEnemyShieldChanged;
            enemyEntity.OnStatusChanged += HandleEnemyStatusChanged;
        }
    }

    /// <summary>
    /// Hủy đăng ký toàn bộ các sự kiện Observer đã gắn trong RegisterEntityEvents.
    /// </summary>
    private void UnregisterEntityEvents()
    {
        if (playerEntity != null)
        {
            playerEntity.OnHPChanged -= HandlePlayerHPChanged;
            playerEntity.OnDamageTaken -= HandlePlayerDamageTaken;
            playerEntity.OnHealed -= HandlePlayerHealed;
            playerEntity.OnShieldChanged -= HandlePlayerShieldChanged;
            playerEntity.OnEnergyChanged -= HandlePlayerEnergyChanged;
            playerEntity.OnStatusChanged -= HandlePlayerStatusChanged;
        }

        if (enemyEntity != null)
        {
            enemyEntity.OnHPChanged -= HandleEnemyHPChanged;
            enemyEntity.OnDamageTaken -= HandleEnemyDamageTaken;
            enemyEntity.OnHealed -= HandleEnemyHealed;
            enemyEntity.OnShieldChanged -= HandleEnemyShieldChanged;
            enemyEntity.OnStatusChanged -= HandleEnemyStatusChanged;
        }
    }

    /// <summary>
    /// Xử lý khi máu Hiệp Sĩ thay đổi: cập nhật thanh máu/nhãn/trạng thái, lưu vào GameManager
    /// và kích hoạt luồng thất bại nếu HP giảm về 0.
    /// </summary>
    /// <param name="current">Máu hiện tại của Hiệp Sĩ.</param>
    /// <param name="max">Máu tối đa của Hiệp Sĩ.</param>
    private void HandlePlayerHPChanged(int current, int max)
    {
        UpdateHPBar(playerHPFill, current, max);
        UpdateHPLabel(playerHPLabel, current, max);
        RefreshEntityStatusDisplay(playerEntity, playerStatusLabel);
        if (GameManager.Instance != null) GameManager.Instance.playerCurrentHP = current;
        if (current <= 0 && !combatEnded) StartCoroutine(HandlePlayerDefeated());
    }

    /// <summary>
    /// Xử lý phản hồi trực quan khi Hiệp Sĩ nhận sát thương: chữ bay sát thương, hoạt ảnh trúng đòn và rung camera.
    /// </summary>
    /// <param name="dmg">Lượng sát thương trừ trực tiếp vào máu.</param>
    private void HandlePlayerDamageTaken(int dmg)
    {
        if (playerEntity != null) SpawnFloatingText(playerEntity.transform, dmg, false);
        if (playerAnimator != null) playerAnimator.PlayTakeDamage();
        if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.22f, 9f);
    }

    /// <summary>
    /// Xử lý phản hồi trực quan khi Hiệp Sĩ được hồi máu: hiển thị chữ bay màu xanh lá.
    /// </summary>
    /// <param name="healAmount">Lượng máu thực tế vừa hồi.</param>
    private void HandlePlayerHealed(int healAmount)
    {
        if (playerEntity != null) SpawnCustomFloatingText(playerEntity.transform, $"+{healAmount} HP", new Color(0.25f, 0.98f, 0.5f));
    }

    /// <summary>
    /// Xử lý khi Giáp Hiệp Sĩ thay đổi: làm mới nhãn trạng thái của Hiệp Sĩ.
    /// </summary>
    /// <param name="shield">Lượng giáp hiện tại.</param>
    private void HandlePlayerShieldChanged(int shield) => RefreshEntityStatusDisplay(playerEntity, playerStatusLabel);

    /// <summary>
    /// Xử lý khi Năng lượng Hiệp Sĩ thay đổi: cập nhật thanh kỹ năng chủ động và nhãn trạng thái.
    /// </summary>
    /// <param name="curEnergy">Năng lượng hiện tại.</param>
    /// <param name="maxEnergy">Năng lượng tối đa.</param>
    private void HandlePlayerEnergyChanged(int curEnergy, int maxEnergy)
    {
        UpdateCharacterSkillsUI();
        RefreshEntityStatusDisplay(playerEntity, playerStatusLabel);
    }

    /// <summary>
    /// Xử lý khi hiệu ứng trạng thái của Hiệp Sĩ thay đổi: làm mới trạng thái, UI kỹ năng
    /// và cập nhật lại mô tả Intent Quái Vật (ví dụ sát thương Chém Kích Nổ Độc thay đổi nếu Hiệp Sĩ vừa Thanh tẩy Độc).
    /// </summary>
    private void HandlePlayerStatusChanged()
    {
        RefreshEntityStatusDisplay(playerEntity, playerStatusLabel);
        UpdateCharacterSkillsUI();
        UpdateEnemyIntentUI();
    }

    /// <summary>
    /// Xử lý khi máu Quái Vật thay đổi: cập nhật thanh máu/nhãn/trạng thái và kích hoạt luồng chiến thắng nếu HP &lt;= 0.
    /// </summary>
    /// <param name="current">Máu hiện tại của Quái Vật.</param>
    /// <param name="max">Máu tối đa của Quái Vật.</param>
    private void HandleEnemyHPChanged(int current, int max)
    {
        UpdateHPBar(enemyHPFill, current, max);
        UpdateHPLabel(enemyHPLabel, current, max);
        RefreshEntityStatusDisplay(enemyEntity, enemyStatusLabel);
        if (current <= 0 && !combatEnded) StartCoroutine(HandleEnemyDefeated());
    }

    /// <summary>
    /// Xử lý phản hồi trực quan khi Quái Vật nhận sát thương: chữ bay sát thương, hoạt ảnh trúng đòn và rung camera.
    /// </summary>
    /// <param name="dmg">Lượng sát thương trừ trực tiếp vào máu Quái Vật.</param>
    private void HandleEnemyDamageTaken(int dmg)
    {
        if (enemyEntity != null) SpawnFloatingText(enemyEntity.transform, dmg, false);
        if (enemyAnimator != null) enemyAnimator.PlayTakeDamage();
        if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.22f, 9f);
    }

    /// <summary>
    /// Xử lý phản hồi trực quan khi Quái Vật hồi máu: hiển thị chữ bay màu xanh lá.
    /// </summary>
    /// <param name="healAmount">Lượng máu thực tế Quái Vật vừa hồi.</param>
    private void HandleEnemyHealed(int healAmount)
    {
        if (enemyEntity != null) SpawnCustomFloatingText(enemyEntity.transform, $"+{healAmount} HP", new Color(0.25f, 0.98f, 0.5f));
    }

    /// <summary>
    /// Xử lý khi Giáp Quái Vật thay đổi: làm mới nhãn trạng thái của Quái Vật.
    /// </summary>
    /// <param name="shield">Lượng giáp hiện tại của Quái Vật.</param>
    private void HandleEnemyShieldChanged(int shield) => RefreshEntityStatusDisplay(enemyEntity, enemyStatusLabel);

    /// <summary>
    /// Xử lý khi hiệu ứng trạng thái của Quái Vật thay đổi: làm mới nhãn trạng thái và cập nhật lại sát thương dự báo trên Intent.
    /// </summary>
    private void HandleEnemyStatusChanged()
    {
        RefreshEntityStatusDisplay(enemyEntity, enemyStatusLabel);
        UpdateEnemyIntentUI();
    }

    /// <summary>
    /// Khởi tạo mô hình khay xúc xắc (CombatDiceTray), lưu màu gốc của từng ô,
    /// gắn component DraggableDice và đăng ký sự kiện click chuột trái để chọn/bỏ chọn xúc xắc.
    /// </summary>
    private void SetupDiceSlots()
    {
        tray.Initialize(diceSlots.Count);
        slotBaseColors.Clear();

        for (int i = 0; i < diceSlots.Count; i++)
        {
            GameObject slotObj = diceSlots[i];
            if (slotObj == null)
            {
                slotBaseColors.Add(Color.white);
                continue;
            }

            // Lưu màu nền gốc của ô xúc xắc
            Image img = slotObj.GetComponent<Image>();
            slotBaseColors.Add(img != null ? img.color : Color.white);

            // Gắn hoặc lấy component kéo thả DraggableDice và truyền chỉ số ô
            DraggableDice drag = slotObj.GetComponent<DraggableDice>();
            if (drag == null) drag = slotObj.AddComponent<DraggableDice>();
            drag.combatManager = this;
            drag.slotIndex = i;

            // Gắn sự kiện click chuột trái (bắt biến cục bộ capturedIndex để tránh lỗi closure trong vòng lặp)
            int capturedIndex = i;
            Button btn = slotObj.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnDiceSlotLeftClicked(capturedIndex));
            }
        }
    }

    /// <summary>
    /// Gắn sự kiện bấm nút cho 3 nút điều khiển chiến thuật: End Turn, Re-roll và Undo.
    /// Chỉ cho phép kích hoạt khi đang ở pha PlayerAction, không có animation và trận đấu chưa kết thúc.
    /// </summary>
    private void SetupActionButtons()
    {
        if (endTurnButton != null)
        {
            endTurnButton.onClick.RemoveAllListeners();
            endTurnButton.onClick.AddListener(() =>
            {
                if (!isAnimating && !combatEnded && currentPhase == CombatPhase.PlayerAction)
                {
                    StartCoroutine(ExecuteEndTurnSequence());
                }
            });
        }

        if (rerollButton != null)
        {
            rerollButton.onClick.RemoveAllListeners();
            rerollButton.onClick.AddListener(() =>
            {
                if (!isAnimating && !combatEnded && currentPhase == CombatPhase.PlayerAction)
                {
                    StartCoroutine(AnimateReroll());
                }
            });
        }

        if (undoButton != null)
        {
            undoButton.onClick.RemoveAllListeners();
            undoButton.onClick.AddListener(() =>
            {
                if (!isAnimating && !combatEnded && currentPhase == CombatPhase.PlayerAction)
                {
                    UndoLastDiceAction();
                }
            });
        }
    }

    // =========================================================================
    // 5. MÁY TRẠNG THÁI 5 PHA (5-PHASE TURN STATE MACHINE)
    // =========================================================================

    /// <summary>
    /// Coroutine mở đầu một hiệp đấu mới:
    /// 1. Pha RoundStart: tăng số hiệp, cập nhật trạng thái đầu lượt, xóa lịch sử Undo, hồi lượt Re-roll và chọn Intent Quái Vật.
    ///    Nếu Hiệp Sĩ đang bị Choáng thì bỏ qua lượt người chơi và chuyển thẳng sang pha Quái vật.
    /// 2. Pha PlayerRoll: tung tất cả xúc xắc trên khay.
    /// 3. Pha PlayerAction: mở khóa thao tác cho người chơi.
    /// </summary>
    /// <returns>IEnumerator cho Unity Coroutine.</returns>
    private IEnumerator BeginRoundCoroutine()
    {
        if (combatEnded) yield break;

        isAnimating = true;
        currentPhase = CombatPhase.RoundStart;
        currentRound++;

        // Cập nhật trạng thái đầu lượt (bảo lưu giáp & đếm lượt liên tiếp nhiễm Độc)
        if (playerEntity != null) playerEntity.ResetShieldForNewTurn();
        if (enemyEntity != null) enemyEntity.ResetShieldForNewTurn();

        // Xóa lịch sử Undo của hiệp trước và khôi phục số lượt Re-roll
        if (commandManager != null) commandManager.ClearHistory();
        rerollsLeft = GameManager.Instance != null ? Mathf.Max(1, GameManager.Instance.maxRerollsPerTurn) : 1;

        // Chọn Ý định hành động dự báo cho Quái Vật ở hiệp này
        currentEnemyIntent = EnemyIntentSelector.Select(currentRound, currentStage, currentEnemyData, playerEntity);

        UpdateEnemyIntentUI();
        UpdateControlButtonsUI();

        yield return new WaitForSeconds(0.2f);

        // Kiểm tra nếu Người chơi bị Choáng (Stun)
        if (playerEntity != null && playerEntity.CheckAndConsumeStun())
        {
            SpawnCustomFloatingText(playerEntity.transform, "BỊ CHOÁNG!", new Color(1f, 0.85f, 0.2f));
            yield return new WaitForSeconds(0.8f);
            yield return StartCoroutine(ExecuteEnemyAndRoundEndCoroutine());
            yield break;
        }

        // 2. Pha Gieo Xúc Xắc (PlayerRoll)
        currentPhase = CombatPhase.PlayerRoll;
        UpdateEnemyIntentUI();
        yield return StartCoroutine(RollAllDiceCoroutine(false));

        // 3. Mở Pha Hành Động (PlayerAction)
        currentPhase = CombatPhase.PlayerAction;
        isAnimating = false;
        SetDefaultHintText();
        UpdateEnemyIntentUI();
        UpdateControlButtonsUI();
    }

    /// <summary>
    /// Coroutine thực hiện hiệu ứng lắc xúc xắc (0.35s) và quay ngẫu nhiên mặt mới từ túi xúc xắc của người chơi.
    /// </summary>
    /// <param name="onlySelectedOrUnused">False để gieo toàn bộ xúc xắc đầu hiệp; True để Re-roll các ô được chọn hoặc chưa dùng.</param>
    /// <returns>IEnumerator cho Unity Coroutine.</returns>
    private IEnumerator RollAllDiceCoroutine(bool onlySelectedOrUnused)
    {
        // Lấy danh sách chỉ số các ô cần gieo từ khay xúc xắc
        List<int> indicesToRoll = tray.PrepareRoll(onlySelectedOrUnused);

        // Hiệu ứng lắc và nhảy số ngẫu nhiên (0.35s)
        AudioManager.ResolveInstance().PlayDiceRoll();
        float duration = 0.35f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            foreach (int i in indicesToRoll)
            {
                CombatDiceSlotView.SetText(diceSlots[i], "ĐANG GIEO...", Random.Range(1, 9).ToString());
                if (i >= 0 && i < diceSlots.Count && diceSlots[i] != null)
                {
                    float tilt = Mathf.Sin((elapsed * 45f) + i) * 9f;
                    diceSlots[i].transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
                }
            }
            elapsed += 0.05f;
            yield return RollTickWait;
        }

        // Trả góc xoay các ô xúc xắc về thẳng đứng sau khi lắc xong
        foreach (int i in indicesToRoll)
        {
            if (i >= 0 && i < diceSlots.Count && diceSlots[i] != null)
            {
                diceSlots[i].transform.localRotation = Quaternion.identity;
            }
        }

        // Lấy túi xúc xắc hiện tại của người chơi (hoặc tạo túi khởi đầu dự phòng nếu trống)
        GameManager gm = GameManager.ResolveInstance();
        List<DiceInstance> bag = gm != null && gm.playerDiceBag != null && gm.playerDiceBag.Count > 0
            ? gm.playerDiceBag
            : DiceCatalog.CreateStarterDiceBag();

        // Quay kết quả thực tế cho từng viên xúc xắc và lưu vào khay
        foreach (int i in indicesToRoll)
        {
            DiceFaceData rolled = null;
            if (bag != null && i < bag.Count && bag[i] != null)
            {
                rolled = bag[i].Roll();
            }
            else
            {
                rolled = DiceFaceData.CreateRuntimeFace("Strike", DiceFaceType.Attack, DiceSkillKind.Strike, 4, DiceFaceRarity.Common);
            }

            tray.SetFace(i, rolled);
        }

        RefreshDiceSlotVisuals();
    }

    /// <summary>
    /// Coroutine thực thi khi người chơi bấm End Turn:
    /// tự động kích hoạt tuần tự các viên xúc xắc đang được click chọn (nếu có), sau đó chuyển sang pha Quái Vật và Kết Thúc Hiệp.
    /// </summary>
    /// <returns>IEnumerator cho Unity Coroutine.</returns>
    private IEnumerator ExecuteEndTurnSequence()
    {
        if (enemyEntity == null || playerEntity == null || combatEnded) yield break;
        isAnimating = true;
        UpdateControlButtonsUI();

        // Nếu người chơi đã Click chọn các viên xúc xắc mà chưa Kéo-Thả, tự động kích hoạt tuần tự kèm hoạt ảnh!
        if (tray.Selected.Count > 0)
        {
            List<int> pendingSlots = new List<int>(tray.Selected);
            foreach (int slotIdx in pendingSlots)
            {
                if (combatEnded || !enemyEntity.IsAlive()) break;
                if (!tray.IsUsed(slotIdx))
                {
                    DiceFaceData face = tray.FaceAt(slotIdx);
                    if (face != null)
                    {
                        TryExecuteDiceSlotInternal(slotIdx, bypassAnimatingGuard: true);
                        yield return new WaitForSeconds(0.45f);
                    }
                }
            }
        }

        if (combatEnded || !enemyEntity.IsAlive()) yield break;

        yield return StartCoroutine(ExecuteEnemyAndRoundEndCoroutine());
    }

    /// <summary>
    /// Coroutine xử lý Pha 4 (EnemyExecution) và Pha 5 (RoundEnd):
    /// - Chốt lịch sử Undo, kiểm tra Choáng của Quái Vật hoặc chạy hoạt ảnh &amp; thực thi Ý định của Quái.
    /// - Kích hoạt Độc và Thiêu đốt cuối hiệp lên Quái Vật rồi tới Hiệp Sĩ kèm chữ bay.
    /// - Nếu cả hai vẫn còn sống, tự động khởi chạy hiệp đấu kế tiếp.
    /// </summary>
    /// <returns>IEnumerator cho Unity Coroutine.</returns>
    private IEnumerator ExecuteEnemyAndRoundEndCoroutine()
    {
        // 4. Pha Quái Hành Động (EnemyExecution)
        currentPhase = CombatPhase.EnemyExecution;
        if (commandManager != null) commandManager.EndTurn();
        UpdateEnemyIntentUI();
        UpdateControlButtonsUI();

        yield return new WaitForSeconds(0.45f);

        if (enemyEntity != null && enemyEntity.IsAlive() && !combatEnded)
        {
            if (enemyEntity.CheckAndConsumeStun())
            {
                SpawnCustomFloatingText(enemyEntity.transform, "BỊ CHOÁNG (MẤT LƯỢT)!", new Color(1f, 0.9f, 0.25f));
                yield return new WaitForSeconds(0.75f);
            }
            else
            {
                // Kích hoạt hoạt ảnh hành động của Quái Vật theo đúng loại Intent của nó!
                yield return StartCoroutine(PlayEnemyIntentAnimationAndExecute());
            }
        }

        if (combatEnded || playerEntity == null || !playerEntity.IsAlive() || enemyEntity == null || !enemyEntity.IsAlive())
        {
            yield break;
        }

        // 5. Pha Kết Thúc Hiệp (RoundEnd): Kích hoạt Độc (Poison) & Thiêu đốt (Burn) xuyên giáp, giảm Suy Yếu
        currentPhase = CombatPhase.RoundEnd;
        UpdateEnemyIntentUI();

        // Xử lý DoT trên Quái Vật trước
        enemyEntity.ProcessRoundEndStatuses(out int enemyPoisonDmg, out int enemyBurnDmg, false);
        if (enemyPoisonDmg > 0)
            SpawnCustomFloatingText(enemyEntity.transform, $"ĐỘC -{enemyPoisonDmg}", new Color(0.68f, 0.32f, 0.95f));
        if (enemyBurnDmg > 0)
            SpawnCustomFloatingText(enemyEntity.transform, $"THIÊU ĐỐT -{enemyBurnDmg}", new Color(1f, 0.45f, 0.15f));

        if (combatEnded || !enemyEntity.IsAlive()) yield break;

        // Xử lý DoT trên Hiệp Sĩ
        playerEntity.ProcessRoundEndStatuses(out int playerPoisonDmg, out int playerBurnDmg, false);
        if (playerPoisonDmg > 0)
            SpawnCustomFloatingText(playerEntity.transform, $"ĐỘC -{playerPoisonDmg}", new Color(0.68f, 0.32f, 0.95f));
        if (playerBurnDmg > 0)
            SpawnCustomFloatingText(playerEntity.transform, $"THIÊU ĐỐT -{playerBurnDmg}", new Color(1f, 0.45f, 0.15f));

        if (combatEnded || !playerEntity.IsAlive()) yield break;

        yield return new WaitForSeconds(0.38f);

        // Chuyển sang hiệp kế tiếp
        StartCoroutine(BeginRoundCoroutine());
    }

    /// <summary>
    /// Coroutine phát hoạt ảnh tấn công/phòng thủ/gồng chiêu của Quái Vật khớp với loại Intent hiện tại,
    /// chờ đến đúng nhịp va chạm rồi gọi ExecuteCurrentEnemyIntent để áp dụng hiệu ứng logic.
    /// </summary>
    /// <returns>IEnumerator cho Unity Coroutine.</returns>
    private IEnumerator PlayEnemyIntentAnimationAndExecute()
    {
        CharacterSpriteAnimator eAnim = enemyAnimator;

        // Xác định Transform đích của Hiệp Sĩ để hoạt ảnh lao tới đúng vị trí hình ảnh
        Transform playerVisualTr = playerPortraitImage != null
            ? playerPortraitImage.transform
            : (playerEntity != null ? playerEntity.transform : null);

        if (eAnim != null)
        {
            switch (currentEnemyIntent.intentType)
            {
                case EnemyIntentType.Attack:
                    eAnim.PlaySlashAttack(playerVisualTr, isHeavySlash: currentStage >= 3);
                    yield return new WaitForSeconds(0.22f);
                    break;

                case EnemyIntentType.Defend:
                    eAnim.PlayGuardBrace(isIronWall: false);
                    yield return new WaitForSeconds(0.18f);
                    break;

                case EnemyIntentType.AttackAndPoison:
                    eAnim.PlayPoisonStrike(playerVisualTr);
                    yield return new WaitForSeconds(0.18f);
                    break;

                case EnemyIntentType.ChargeBuffAttack:
                    eAnim.PlayEnrageCharge();
                    yield return new WaitForSeconds(0.24f);
                    break;

                case EnemyIntentType.AttackAndHeal:
                    eAnim.PlayVampiricAttack(playerVisualTr);
                    yield return new WaitForSeconds(0.22f);
                    break;

                case EnemyIntentType.DetonatePoison:
                    eAnim.PlayPoisonStrike(playerVisualTr);
                    yield return new WaitForSeconds(0.22f);
                    break;
            }
        }

        // Áp dụng sát thương / hiệu ứng ngay thời điểm đòn đánh chạm mục tiêu
        ExecuteCurrentEnemyIntent();
        yield return new WaitForSeconds(0.62f);
    }

    /// <summary>
    /// Thực thi logic chiến đấu của Ý định hành động hiện tại của Quái Vật (tính sát thương, dựng giáp,
    /// gây độc, tích tụ công, hút máu hoặc kích nổ độc xuyên giáp).
    /// </summary>
    private void ExecuteCurrentEnemyIntent()
    {
        if (enemyEntity == null || playerEntity == null) return;

        switch (currentEnemyIntent.intentType)
        {
            case EnemyIntentType.Attack:
            {
                int dmg = enemyEntity.CalculateOutgoingDamage(currentEnemyIntent.primaryValue);
                playerEntity.TakeDamage(dmg);
                break;
            }
            case EnemyIntentType.Defend:
            {
                enemyEntity.AddShield(currentEnemyIntent.primaryValue);
                SpawnCustomFloatingText(enemyEntity.transform, $"+{currentEnemyIntent.primaryValue} DỰNG GIÁP", new Color(0.4f, 0.82f, 1f));
                break;
            }
            case EnemyIntentType.AttackAndPoison:
            {
                int dmg = enemyEntity.CalculateOutgoingDamage(currentEnemyIntent.primaryValue);
                playerEntity.TakeDamage(dmg);
                playerEntity.AddPoison(currentEnemyIntent.secondaryValue);
                SpawnCustomFloatingText(playerEntity.transform, $"+{currentEnemyIntent.secondaryValue} TRÚNG ĐỘC", new Color(0.75f, 0.35f, 0.98f));
                break;
            }
            case EnemyIntentType.ChargeBuffAttack:
            {
                enemyEntity.AddBonusAttack(currentEnemyIntent.primaryValue);
                SpawnCustomFloatingText(enemyEntity.transform, $"CUỒNG NỘ +{currentEnemyIntent.primaryValue} CÔNG!", new Color(1f, 0.5f, 0.2f));
                break;
            }
            case EnemyIntentType.AttackAndHeal:
            {
                int dmg = enemyEntity.CalculateOutgoingDamage(currentEnemyIntent.primaryValue);
                playerEntity.TakeDamage(dmg);
                int actualHealed = enemyEntity.Heal(currentEnemyIntent.secondaryValue);
                if (enemyEntity.BurnStacks > 0)
                {
                    SpawnCustomFloatingText(enemyEntity.transform, $"BỎNG LỬA (HỒI -50%: +{actualHealed} HP)", new Color(1f, 0.5f, 0.15f));
                }
                break;
            }
            case EnemyIntentType.DetonatePoison:
            {
                int stacks = playerEntity.PoisonStacks;
                // Nếu người chơi đã kịp thời dùng Purify giải độc ở lượt trước, chiêu nổ độc mất tác dụng và chỉ gây 2 sát thương cào cấu
                int burstDmg = stacks > 0 ? Mathf.Max(4, Mathf.RoundToInt(stacks * 2f)) : 2;
                playerEntity.TakeDirectDamage(burstDmg);
                playerEntity.ClearPoison();
                SpawnCustomFloatingText(playerEntity.transform, $"CHÉM KÍCH NỔ ĐỘC -{burstDmg}!", new Color(0.85f, 0.2f, 0.95f));
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.35f, 15f);
                break;
            }
        }
    }

    /// <summary>
    /// Kiểm tra người chơi hiện có được phép thi triển Kỹ năng nhân vật (Thường / Tối thượng) hay không.
    /// </summary>
    /// <returns>True nếu không đang chạy animation, trận chưa kết thúc và đang ở pha PlayerAction.</returns>
    public bool CanPlayerCastCharacterSkills()
    {
        return !isAnimating && !combatEnded && currentPhase == CombatPhase.PlayerAction;
    }

    /// <summary>
    /// Coroutine xử lý khi Quái Vật bị tiêu diệt:
    /// khóa trận đấu, phát nhạc &amp; hoạt ảnh ăn mừng, ghi nhận hoàn thành ải vào GameManager (kèm mở khóa ô mặt xúc xắc)
    /// và hiển thị bảng kết quả Chiến Thắng (CombatResultModalUI) hoặc chuyển về Bản Đồ Ải.
    /// </summary>
    /// <returns>IEnumerator cho Unity Coroutine.</returns>
    private IEnumerator HandleEnemyDefeated()
    {
        if (combatEnded) yield break;
        combatEnded = true;
        currentPhase = CombatPhase.CombatOver;
        isAnimating = true;
        UpdateControlButtonsUI();

        UpdateEnemyIntentUI();
        if (enemyIntentLabel != null)
        {
            SetTMPText(enemyIntentLabel, "CHIẾN THẮNG! QUÁI VẬT ĐÃ BỊ TIÊU DIỆT!");
        }

        // Hiệp sĩ gồng ăn mừng chiến thắng (chờ thu thân xong nếu vừa lướt Tối Thượng)
        AudioManager.ResolveInstance().PlayVictory();
        if (playerAnimator != null)
        {
            float waitGuard = 0f;
            while (playerAnimator.IsExecutingAction && waitGuard < 0.5f)
            {
                waitGuard += Time.deltaTime;
                yield return null;
            }
            playerAnimator.PlayHealPowerUp(isPurify: true);
        }

        yield return new WaitForSeconds(0.75f);

        // Thu thập thông tin tổng kết ải và cập nhật tiến trình vào GameManager
        int clearedStage = currentStage;
        int remHP = playerEntity != null ? Mathf.Max(1, playerEntity.CurrentHP) : 70;
        int maxHP = playerEntity != null ? playerEntity.MaxHP : 70;
        string eName = currentEnemyData != null && !string.IsNullOrWhiteSpace(currentEnemyData.enemyName)
            ? currentEnemyData.enemyName
            : (clearedStage == 3 ? "Minotaur Boss" : (clearedStage == 2 ? "Armored Orc" : "Goblin Scout"));

        GameManager gm = GameManager.ResolveInstance();
        int unlockedSlot = -1;
        int unlockedDiceCount = gm != null ? gm.CompleteStage(clearedStage, remHP, out unlockedSlot) : 0;

        // Hiển thị modal tổng kết Chiến thắng nếu tìm thấy Canvas gốc
        Canvas rootCanvas = UIBuilder.FindRootCanvas();
        if (rootCanvas != null)
        {
            CombatResultModalUI modal = CombatResultModalUI.ShowOrCreate(rootCanvas.transform);
            if (modal != null)
            {
                modal.ShowVictory(clearedStage, currentRound, remHP, maxHP, eName, unlockedDiceCount, unlockedSlot);
                yield break;
            }
        }

        // Dự phòng nếu không mở được modal: chuyển thẳng về Bản Đồ Ải
        if (gm != null) gm.LoadStageMapScene();
        else UnityEngine.SceneManagement.SceneManager.LoadScene(SceneNames.StageMap);
    }

    /// <summary>
    /// Coroutine xử lý khi Hiệp Sĩ ngã xuống (HP về 0):
    /// khóa trận đấu, phát nhạc thất bại, hiển thị bảng kết quả Thất Bại (CombatResultModalUI) hoặc quay về MainMenu.
    /// </summary>
    /// <returns>IEnumerator cho Unity Coroutine.</returns>
    private IEnumerator HandlePlayerDefeated()
    {
        if (combatEnded) yield break;
        combatEnded = true;
        currentPhase = CombatPhase.CombatOver;
        isAnimating = true;
        UpdateControlButtonsUI();

        UpdateEnemyIntentUI();
        AudioManager.ResolveInstance().PlayDefeat();
        if (enemyIntentLabel != null)
        {
            SetTMPText(enemyIntentLabel, "HIỆP SĨ ĐÃ NGÃ XUỐNG — HÀNH TRÌNH KHÉP LẠI!");
        }

        yield return new WaitForSeconds(0.95f);

        string eName = currentEnemyData != null && !string.IsNullOrWhiteSpace(currentEnemyData.enemyName)
            ? currentEnemyData.enemyName
            : (currentStage == 3 ? "Minotaur Boss" : (currentStage == 2 ? "Armored Orc" : "Goblin Scout"));

        // Hiển thị modal tổng kết Thất bại nếu tìm thấy Canvas gốc
        Canvas rootCanvas = UIBuilder.FindRootCanvas();
        if (rootCanvas != null)
        {
            CombatResultModalUI modal = CombatResultModalUI.ShowOrCreate(rootCanvas.transform);
            if (modal != null)
            {
                modal.ShowDefeat(currentStage, currentRound, eName);
                yield break;
            }
        }

        // Dự phòng nếu không mở được modal: quay về Màn Hình Chính
        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadMainMenu();
        }
    }
}