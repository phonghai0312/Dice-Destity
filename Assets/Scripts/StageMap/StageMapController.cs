using static StageMapRoute; // Nhập tĩnh các tọa độ ải, đường đi và hàm nội suy tuyến đường từ StageMapRoute
using TMPro; // Thư viện TextMeshPro hiển thị văn bản UI (TextMeshProUGUI, TextAlignmentOptions)
using UnityEngine; // Thư viện lõi của Unity (MonoBehaviour, Sprite, Canvas, RectTransform, Vector2, Vector3, Color, Mathf, Time, Input, Camera, AudioListener)
using UnityEngine.UI; // Thư viện UI của Unity (Image, Button, Outline)
using UnityEngine.EventSystems; // Thư viện xử lý sự kiện giao diện Unity (EventSystem, StandaloneInputModule)
using UnityEngine.SceneManagement; // Thư viện chuyển đổi Scene của Unity (SceneManager)
using System.Collections; // Thư viện hỗ trợ IEnumerator cho Coroutine di chuyển và chuyển cảnh
using System.Collections.Generic; // Thư viện cấu trúc dữ liệu danh sách (List)

/// <summary>
/// StageMapController — Điều phối màn hình Bản Đồ Ải (StageMap):
/// - Bố cục chuẩn Dark Fantasy: Thanh Header gọn gàng trên đỉnh, Bản Đồ 3 Ải với đường nối ở giữa,
///   và Thanh Điều Khiển đáy gồm Khung Thông Tin Ải bên trái &amp; Cụm 3 Nút Hành Động bên phải.
/// - Cho phép di chuyển Hiệp Sĩ qua các ải, mở Xưởng Rèn Xúc Xắc và tiến tới khiêu chiến ải kế tiếp.
/// Đây là phần logic điều khiển của partial class (phần dựng UI nằm ở StageMapController.Layout.cs).
/// </summary>
public partial class StageMapController : MonoBehaviour
{
    /// <summary>Hình nền bản đồ thế giới 3 ải, kiểu Sprite.</summary>
    [Header("Map Visual Assets")]
    public Sprite mapBackgroundSprite;

    /// <summary>Sprite chân dung quân cờ Hiệp Sĩ đứng trên bản đồ, kiểu Sprite.</summary>
    public Sprite heroTokenSprite;

    /// <summary>Sprite chân dung quái Goblin Scout (Ải 1), kiểu Sprite.</summary>
    public Sprite goblinSprite;

    /// <summary>Sprite chân dung quái Armored Orc (Ải 2), kiểu Sprite.</summary>
    public Sprite orcSprite;

    /// <summary>Sprite chân dung trùm Minotaur Boss (Ải 3), kiểu Sprite.</summary>
    public Sprite minotaurSprite;

    /// <summary>Sprite biểu tượng Lò Rèn tùy chọn gán qua Inspector, kiểu Sprite.</summary>
    public Sprite forgeIconSprite;

    /// <summary>Sprite biểu tượng Tấn Công tùy chọn gán qua Inspector, kiểu Sprite.</summary>
    public Sprite attackIconSprite;

    /// <summary>Sprite biểu tượng Khiên tùy chọn gán qua Inspector, kiểu Sprite.</summary>
    public Sprite shieldIconSprite;

    /// <summary>Tham chiếu tới Canvas gốc chứa toàn bộ giao diện Bản Đồ Ải, kiểu Canvas.</summary>
    private Canvas rootCanvas;

    // Trạng thái tiến trình trên Map
    /// <summary>Chỉ số ải mục tiêu tiếp theo cần chinh phục (1..3), kiểu int.</summary>
    private int currentTargetStage = 2;

    /// <summary>Chỉ số ải mà quân cờ Hiệp Sĩ hiện đang đứng trên bản đồ (1..3), kiểu int.</summary>
    private int heroMapStage = 1;

    /// <summary>Chỉ số ải cao nhất đã được mở khóa trong hành trình hiện tại (1..3), kiểu int.</summary>
    private int highestUnlockedStage = 2;

    /// <summary>Chỉ số ải đang được người chơi chọn để xem thông tin ở khung đáy, kiểu int.</summary>
    private int selectedInspectStage = 2;

    /// <summary>Cờ báo quân cờ Hiệp Sĩ đang di chuyển dọc tuyến đường (khóa thao tác khác), kiểu bool.</summary>
    private bool isHeroMoving = false;

    /// <summary>Cờ báo Scene đang trong quá trình chuyển sang màn khác (tránh nhấn trùng), kiểu bool.</summary>
    private bool isTransitioningScene = false;

    // Tham chiếu UI động
    /// <summary>RectTransform của quân cờ Hiệp Sĩ dùng để cập nhật vị trí và hiệu ứng phóng to khi vào trận, kiểu RectTransform.</summary>
    private RectTransform heroTokenRect;

    /// <summary>Ảnh vòng hào quang vàng dưới chân quân cờ Hiệp Sĩ dùng cho hiệu ứng nhịp thở, kiểu Image.</summary>
    private Image heroHaloImage;

    /// <summary>Nhãn hiển thị HP hiện tại / tối đa của Hiệp Sĩ trên thanh Header, kiểu TextMeshProUGUI.</summary>
    private TextMeshProUGUI hpStatusLabel;

    /// <summary>Nhãn chữ trên nút Lượt Rèn ở thanh Header, kiểu TextMeshProUGUI.</summary>
    private TextMeshProUGUI forgeHeaderButtonLabel;

    /// <summary>Nhãn tiêu đề tên ải và tên kẻ địch đang xem ở hộp thông tin đáy, kiểu TextMeshProUGUI.</summary>
    private TextMeshProUGUI stageDetailTitleLabel;

    /// <summary>Nhãn tiến độ tổng số ải và số ải đã vượt qua ở hộp thông tin đáy, kiểu TextMeshProUGUI.</summary>
    private TextMeshProUGUI stageProgressLabel;

    /// <summary>Nút hành động di chuyển Hiệp Sĩ đến ải mục tiêu, kiểu Button.</summary>
    private Button moveNextStageButton;

    /// <summary>Nút hành động tiến tới và bước vào trận chiến ải mục tiêu, kiểu Button.</summary>
    private Button enterCombatButton;

    /// <summary>Nút hành động mở Lò Rèn để nâng cấp xúc xắc, kiểu Button.</summary>
    private Button openForgeButton;

    /// <summary>Ảnh nền nút Mở Lò Rèn dùng để tạo hiệu ứng phát sáng nhấp nháy khi còn lượt rèn, kiểu Image.</summary>
    private Image openForgeGlowOutlineImg;

    /// <summary>Danh sách GameObject của 3 nút ải (Ải 1, Ải 2, Ải 3) trên bản đồ, kiểu List&lt;GameObject&gt;.</summary>
    private readonly List<GameObject> stageNodeObjects = new List<GameObject>();

    /// <summary>Danh sách viền Outline tương ứng với 3 nút ải để cập nhật màu sắc theo trạng thái, kiểu List&lt;Outline&gt;.</summary>
    private readonly List<Outline> stageNodeOutlines = new List<Outline>();

    /// <summary>Danh sách ảnh các chấm đường đi nối giữa Ải 1 và Ải 2, kiểu List&lt;Image&gt;.</summary>
    private readonly List<Image> pathSegmentImages1To2 = new List<Image>();

    /// <summary>Danh sách ảnh các chấm đường đi nối giữa Ải 2 và Ải 3, kiểu List&lt;Image&gt;.</summary>
    private readonly List<Image> pathSegmentImages2To3 = new List<Image>();

    /// <summary>
    /// Đảm bảo Scene luôn có Camera chính và EventSystem trước khi dựng giao diện.
    /// </summary>
    private void Awake()
    {
        EnsureCameraAndEventSystem();
    }

    /// <summary>
    /// Đồng bộ tiến trình từ GameManager, bổ sung sprite dự phòng, dựng cây UI bản đồ và cập nhật trạng thái hiển thị ban đầu.
    /// </summary>
    private void Start()
    {
        GameManager gm = GameManager.ResolveInstance();
        SyncProgressionStateFromGameManager(gm);
        ResolveFallbackSpritesFromGameManager(gm);

        BuildOrRefreshMapSceneUI();
        RefreshAllMapVisuals();
    }

    /// <summary>
    /// Cập nhật hiệu ứng động (hào quang, nhịp thở nút mục tiêu, nhấp nháy nút rèn) và lắng nghe phím tắt mỗi frame.
    /// </summary>
    private void Update()
    {
        AnimateHeroTokenAndTargetNodes();
        HandleKeyboardShortcuts();
    }

    // =========================================================================
    // 1. ĐỒNG BỘ DỮ LIỆU TIẾN TRÌNH TỪ GAMEMANAGER
    // =========================================================================

    /// <summary>
    /// Đọc trạng thái hành trình hiện tại (ải mục tiêu, ải cao nhất mở khóa, vị trí Hiệp Sĩ) từ GameManager
    /// và gán giá trị mẫu khi chạy thử trực tiếp Scene StageMap trong Editor.
    /// </summary>
    /// <param name="gm">Thể hiện GameManager đang hoạt động (có thể null khi test độc lập).</param>
    private void SyncProgressionStateFromGameManager(GameManager gm)
    {
        if (gm != null)
        {
            gm.EnsureDiceBagInitialized();

#if UNITY_EDITOR
            // Nếu người chơi mở trực tiếp scene StageMap trong Editor để test khi chưa đánh trận nào
            if (gm.lastClearedStageIndex == 0 && gm.currentStageIndex <= 1 && !gm.isRunVictory)
            {
                gm.lastClearedStageIndex = 1;
                gm.heroMapStageIndex = 1;
                gm.currentStageIndex = 2;
                gm.highestUnlockedStageIndex = 2;
                gm.pendingForgeUpgrades = Mathf.Max(1, gm.pendingForgeUpgrades);
            }
#endif

            // Kẹp toàn bộ chỉ số ải trong phạm vi hợp lệ [1, totalStages]
            int totalStages = gm.GetTotalStages();
            currentTargetStage = Mathf.Clamp(gm.currentStageIndex, 1, totalStages);
            highestUnlockedStage = Mathf.Clamp(Mathf.Max(gm.highestUnlockedStageIndex, currentTargetStage), 1, totalStages);
            heroMapStage = Mathf.Clamp(gm.heroMapStageIndex, 1, highestUnlockedStage);
            selectedInspectStage = currentTargetStage;
        }
        else
        {
            // Giá trị mặc định dự phòng nếu thiếu GameManager
            currentTargetStage = 2;
            highestUnlockedStage = 2;
            heroMapStage = 1;
            selectedInspectStage = 2;
        }
    }

    /// <summary>
    /// Lấy tự động sprite chân dung quái vật từ cấu hình stageEnemies của GameManager nếu các trường sprite chưa được gán trong Inspector.
    /// </summary>
    /// <param name="gm">Thể hiện GameManager chứa mảng cấu hình kẻ địch theo ải.</param>
    private void ResolveFallbackSpritesFromGameManager(GameManager gm)
    {
        if (gm == null || gm.stageEnemies == null) return;

        if (goblinSprite == null && gm.stageEnemies.Length > 0 && gm.stageEnemies[0] != null)
            goblinSprite = gm.stageEnemies[0].enemySprite;

        if (orcSprite == null && gm.stageEnemies.Length > 1 && gm.stageEnemies[1] != null)
            orcSprite = gm.stageEnemies[1].enemySprite;

        if (minotaurSprite == null && gm.stageEnemies.Length > 2 && gm.stageEnemies[2] != null)
            minotaurSprite = gm.stageEnemies[2].enemySprite;
    }

    // =========================================================================
    // 2. XÂY DỰNG GIAO DIỆN BẢN ĐỒ ẢI CHUẨN DARK FANTASY (HEADER, MAP, FOOTER)
    // =========================================================================

    /// <summary>
    /// Làm mới toàn bộ phần tử hiển thị trên Bản Đồ Ải: thanh máu, số lượt rèn, màu sắc các đoạn đường nối,
    /// màu viền các nút ải, thẻ chi tiết ải và trạng thái tương tác của 3 nút hành động đáy.
    /// </summary>
    private void RefreshAllMapVisuals()
    {
        // Lấy thông số mới nhất từ GameManager (hoặc dùng giá trị dự phòng)
        GameManager gm = GameManager.Instance;
        int curHP = gm != null ? gm.playerCurrentHP : 70;
        int maxHP = gm != null ? gm.playerMaxHP : 70;
        int forgeCount = gm != null ? gm.pendingForgeUpgrades : 1;
        int lastCleared = gm != null ? gm.lastClearedStageIndex : 1;
        bool isVictory = gm != null && gm.isRunVictory;

        // 1. Cập nhật Máu & Nút Lượt Rèn trên Top Header
        if (hpStatusLabel != null)
        {
            SetTMPText(hpStatusLabel, $"♥ HP HIỆP SĨ: {curHP}/{maxHP}");
        }

        if (forgeHeaderButtonLabel != null)
        {
            SetTMPText(forgeHeaderButtonLabel, forgeCount > 0 ? $"⚔ LƯỢT RÈN ({forgeCount})" : "⚔ LƯỢT RÈN");
        }

        // 2. Cập nhật màu sắc Tuyến Đường (Road Segments) theo tiến độ mở khóa và vị trí Hiệp Sĩ
        bool stage1Cleared = lastCleared >= 1;
        bool stage2Cleared = lastCleared >= 2;

        foreach (Image seg in pathSegmentImages1To2)
        {
            if (seg == null) continue;
            if (heroMapStage >= 2 || stage2Cleared)
                seg.color = new Color(0.25f, 0.95f, 0.58f, 0.92f); // Đã đi qua (Xanh ngọc)
            else if (stage1Cleared)
                seg.color = new Color(0.98f, 0.78f, 0.22f, 0.92f); // Đường mở khóa tới Ải 2 (Vàng rực)
            else
                seg.color = new Color(0.45f, 0.38f, 0.58f, 0.45f); // Chưa mở khóa (Tím xám mờ)
        }

        foreach (Image seg in pathSegmentImages2To3)
        {
            if (seg == null) continue;
            if (heroMapStage >= 3 || isVictory)
                seg.color = new Color(0.25f, 0.95f, 0.58f, 0.92f); // Đã đi qua (Xanh ngọc)
            else if (stage2Cleared || highestUnlockedStage >= 3)
                seg.color = new Color(0.98f, 0.42f, 0.35f, 0.95f); // Đường mở khóa tới Boss (Đỏ cam)
            else
                seg.color = new Color(0.35f, 0.30f, 0.45f, 0.38f); // Chưa mở khóa
        }

        // 3. Cập nhật viền các Nút Ải theo chủ đề màu riêng của từng ải
        for (int i = 0; i < stageNodeObjects.Count; i++)
        {
            int stageNum = i + 1;
            Outline ol = stageNodeOutlines[i];
            if (ol != null)
            {
                if (stageNum == 1)
                    ol.effectColor = new Color(0.25f, 0.95f, 0.55f, 1f); // Xanh lục ngọc
                else if (stageNum == 2)
                    ol.effectColor = new Color(1f, 0.82f, 0.25f, 1f);   // Vàng hổ phách
                else
                    ol.effectColor = new Color(0.95f, 0.22f, 0.22f, 1f); // Đỏ huyết
            }
        }

        // 4. Cập nhật Thẻ Thông Tin Ải ở Bottom Panel
        UpdateStageDetailCard(selectedInspectStage);

        // 5. Cập nhật trạng thái tương tác và nhãn chữ của 3 Nút Hành Động chính
        if (openForgeButton != null)
        {
            openForgeButton.interactable = !isHeroMoving && !isTransitioningScene;
            string forgeBtnText = forgeCount > 0
                ? $"RÈN XÚC XẮC NGAY (+{forgeCount} Lượt rèn mới)"
                : "RÈN XÚC XẮC (VÀO LÒ RÈN)";
            UpdateButtonText(openForgeButton, forgeBtnText);
        }

        // Nút di chuyển chỉ bật khi Hiệp Sĩ vẫn đứng sau ải mục tiêu
        bool needsMove = heroMapStage < currentTargetStage;
        if (moveNextStageButton != null)
        {
            moveNextStageButton.interactable = !isHeroMoving && !isTransitioningScene && needsMove;
            UpdateButtonText(moveNextStageButton, needsMove
                ? $"DI CHUYỂN ĐẾN ẢI {currentTargetStage}"
                : $"ĐÃ ĐẾN ẢI {currentTargetStage}");
        }

        if (enterCombatButton != null)
        {
            enterCombatButton.interactable = !isHeroMoving && !isTransitioningScene;
            UpdateButtonText(enterCombatButton, $"TIẾN TỚI & ĐÁNH ẢI {currentTargetStage}");
        }
    }

    /// <summary>
    /// Cập nhật tiêu đề tên ải/quái vật và chuỗi tiến độ số ải đã vượt qua trong khung thông tin phía dưới.
    /// </summary>
    /// <param name="stageNum">Chỉ số ải đang được chọn xem (1, 2 hoặc 3).</param>
    private void UpdateStageDetailCard(int stageNum)
    {
        string title;
        switch (stageNum)
        {
            case 1:
                title = "ẢI 1: CỬA RỪNG NGUYỀN RỦA - GOBLIN SCOUT";
                break;
            case 2:
                title = "ẢI 2: THÁP HẮC ÁM - ARMORED ORC";
                break;
            default:
                title = "BOSS ẢI 3: PHÁO ĐÀI BOSS - MINOTAUR BOSS";
                break;
        }

        SetTMPText(stageDetailTitleLabel, title);

        GameManager gm = GameManager.Instance;
        int cleared = gm != null ? gm.lastClearedStageIndex : 1;
        int totalStages = gm != null ? gm.GetTotalStages() : 3;
        SetTMPText(stageProgressLabel, $"Số ải: {totalStages}    Ải đã qua: {cleared}");
    }

    // =========================================================================
    // 4. XỬ LÝ DI CHUYỂN HIỆP SĨ TRÊN MAP & CHUYỂN SCENE
    // =========================================================================

    /// <summary>
    /// Xử lý khi người chơi nhấp vào một nút ải trên bản đồ:
    /// cập nhật thông tin ải, di chuyển Hiệp Sĩ tới ải đã mở khóa, hoặc vào chiến đấu nếu đã đứng sẵn tại ải mục tiêu.
    /// </summary>
    /// <param name="clickedStage">Chỉ số ải vừa được nhấp (1..3).</param>
    public void OnStageNodeClicked(int clickedStage)
    {
        if (isHeroMoving || isTransitioningScene) return;

        selectedInspectStage = clickedStage;

        // Nếu click vào ải chưa mở khóa thì chỉ xem thông tin, không di chuyển
        if (clickedStage > highestUnlockedStage)
        {
            RefreshAllMapVisuals();
            return;
        }

        // Nếu Hiệp Sĩ đang ở ải khác với ải vừa click -> Di chuyển Hiệp Sĩ tới ải đó!
        if (heroMapStage != clickedStage)
        {
            StartCoroutine(MoveHeroAlongPathCoroutine(heroMapStage, clickedStage, autoEnterCombatAfterMove: false));
            return;
        }

        // Nếu Hiệp Sĩ ĐÃ đứng ngay tại ải mục tiêu và người chơi click lần nữa -> Vào chiến đấu!
        if (clickedStage == currentTargetStage)
        {
            OnEnterCombatClicked();
        }
        else
        {
            RefreshAllMapVisuals();
        }
    }

    /// <summary>
    /// Xử lý khi nhấn nút "Di Chuyển Đến Ải": cho quân cờ Hiệp Sĩ đi dọc tuyến đường tới ải mục tiêu mà chưa vào trận ngay.
    /// </summary>
    public void OnMoveToNextStageClicked()
    {
        if (isHeroMoving || isTransitioningScene) return;

        selectedInspectStage = currentTargetStage;
        if (heroMapStage != currentTargetStage)
        {
            StartCoroutine(MoveHeroAlongPathCoroutine(heroMapStage, currentTargetStage, autoEnterCombatAfterMove: false));
        }
        else
        {
            RefreshAllMapVisuals();
        }
    }

    /// <summary>
    /// Xử lý khi nhấn nút "Tiến Tới &amp; Đánh Ải": tự động di chuyển Hiệp Sĩ nếu chưa đứng tại ải mục tiêu, rồi phát hiệu ứng và vào trận.
    /// </summary>
    public void OnEnterCombatClicked()
    {
        if (isHeroMoving || isTransitioningScene) return;

        selectedInspectStage = currentTargetStage;

        // Nếu Hiệp Sĩ chưa di chuyển đến ải tiếp theo thì tự động di chuyển trên Map rồi vào trận
        if (heroMapStage != currentTargetStage)
        {
            StartCoroutine(MoveHeroAlongPathCoroutine(heroMapStage, currentTargetStage, autoEnterCombatAfterMove: true));
        }
        else
        {
            StartCoroutine(LaunchCombatAfterBriefEffect());
        }
    }

    /// <summary>
    /// Xử lý khi nhấn nút mở Lò Rèn: lưu lại vị trí hiện tại của Hiệp Sĩ vào GameManager và chuyển sang Scene TheForge.
    /// </summary>
    public void OnOpenForgeClicked()
    {
        if (isHeroMoving || isTransitioningScene) return;
        isTransitioningScene = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.heroMapStageIndex = heroMapStage;
            GameManager.Instance.LoadForgeScene();
        }
        else
        {
            SceneManager.LoadScene(SceneNames.TheForge);
        }
    }

    /// <summary>
    /// Xử lý khi nhấn nút Cài Đặt (hoặc phím Escape): mở hộp thoại SettingsModalUI theo ngữ cảnh StageMap.
    /// </summary>
    public void OnSettingsClicked()
    {
        if (isTransitioningScene) return;
        AudioManager.ResolveInstance().PlayButtonClick();
        SettingsModalUI.ToggleOrCreate(
            rootCanvas != null ? rootCanvas.transform : null,
            SettingsModalUI.SettingsContext.StageMap);
    }

    /// <summary>
    /// Xử lý khi nhấn nút Menu Chính: phát âm thanh và quay về Scene MainMenu.
    /// </summary>
    public void OnMainMenuClicked()
    {
        if (isHeroMoving || isTransitioningScene) return;
        AudioManager.ResolveInstance().PlayButtonClick();
        isTransitioningScene = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadMainMenu();
        }
        else
        {
            SceneManager.LoadScene(SceneNames.MainMenu);
        }
    }

    /// <summary>
    /// Coroutine diễn hoạt quân cờ Hiệp Sĩ nhảy bước mượt mà qua từng điểm waypoint giữa hai ải,
    /// cập nhật vị trí vào GameManager và tùy chọn tự động vào chiến đấu sau khi tới nơi.
    /// </summary>
    /// <param name="fromStage">Chỉ số ải xuất phát.</param>
    /// <param name="toStage">Chỉ số ải đích.</param>
    /// <param name="autoEnterCombatAfterMove">True để tự động khởi chạy trận đấu ngay sau khi Hiệp Sĩ đến đích.</param>
    /// <returns>IEnumerator điều khiển tiến trình Coroutine.</returns>
    private IEnumerator MoveHeroAlongPathCoroutine(int fromStage, int toStage, bool autoEnterCombatAfterMove)
    {
        isHeroMoving = true;
        RefreshAllMapVisuals();

        // Lấy danh sách tọa độ điểm đi qua và độ lệch vị trí đứng của quân cờ so với tâm nút ải
        List<Vector2> waypoints = GetWaypointsBetweenStages(fromStage, toStage);
        Vector2 startOffset = GetHeroTokenPosition(fromStage) - GetStageNodePosition(fromStage);
        Vector2 endOffset = GetHeroTokenPosition(toStage) - GetStageNodePosition(toStage);

        float denom = Mathf.Max(1, waypoints.Count - 1);
        for (int i = 1; i < waypoints.Count; i++)
        {
            // Nội suy dần offset từ ải xuất phát sang ải đích qua từng chặng waypoint
            Vector2 startPos = heroTokenRect != null ? heroTokenRect.anchoredPosition : (waypoints[i - 1] + startOffset);
            Vector2 currentOffset = Vector2.Lerp(startOffset, endOffset, i / denom);
            Vector2 endPos = waypoints[i] + currentOffset;

            float duration = 0.22f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Đường cong SmoothStep kết hợp nhịp nhảy hình sin (hopY = 16px) tạo cảm giác bước đi
                float smoothT = t * t * (3f - 2f * t);

                float hopY = Mathf.Sin(t * Mathf.PI) * 16f;
                if (heroTokenRect != null)
                {
                    heroTokenRect.anchoredPosition = Vector2.Lerp(startPos, endPos, smoothT) + new Vector2(0f, hopY);
                }
                yield return null;
            }

            if (heroTokenRect != null)
            {
                heroTokenRect.anchoredPosition = endPos;
            }
        }

        // Chốt vị trí đích cuối cùng và đồng bộ về GameManager
        heroMapStage = toStage;
        if (heroTokenRect != null)
        {
            heroTokenRect.anchoredPosition = GetHeroTokenPosition(toStage);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.heroMapStageIndex = heroMapStage;
        }

        isHeroMoving = false;
        RefreshAllMapVisuals();

        // Nếu được yêu cầu vào trận ngay thì dừng nhẹ 0.25s rồi chuyển sang hiệu ứng vào chiến đấu
        if (autoEnterCombatAfterMove)
        {
            yield return new WaitForSeconds(0.25f);
            yield return StartCoroutine(LaunchCombatAfterBriefEffect());
        }
    }

    /// <summary>
    /// Coroutine tạo hiệu ứng phóng to-thu nhỏ nhanh trên quân cờ Hiệp Sĩ trong 0.28s rồi tải Scene chiến đấu.
    /// </summary>
    /// <returns>IEnumerator điều khiển tiến trình Coroutine.</returns>
    private IEnumerator LaunchCombatAfterBriefEffect()
    {
        isTransitioningScene = true;
        RefreshAllMapVisuals();

        // Hiệu ứng nảy phóng to 1.25x rồi trở về 1x trước khi chuyển cảnh
        if (heroTokenRect != null)
        {
            float d = 0.28f;
            float e = 0f;
            while (e < d)
            {
                e += Time.deltaTime;
                float s = 1f + Mathf.Sin((e / d) * Mathf.PI) * 0.25f;
                heroTokenRect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            heroTokenRect.localScale = Vector3.one;
        }

        // Lưu chỉ số ải mục tiêu và vị trí Hiệp Sĩ rồi tải CombatScene
        if (GameManager.Instance != null)
        {
            GameManager.Instance.currentStageIndex = currentTargetStage;
            GameManager.Instance.heroMapStageIndex = heroMapStage;
            GameManager.Instance.LoadCombatScene();
        }
        else
        {
            SceneManager.LoadScene(SceneNames.CombatScene);
        }
    }

    // =========================================================================
    // 5. HIỆU ỨNG ĐỘNG TRÊN BẢN ĐỒ & PHÍM TẮT ĐIỀU KHIỂN
    // =========================================================================

    /// <summary>
    /// Tạo hiệu ứng nhịp thở liên tục cho vòng hào quang Hiệp Sĩ, nút ải mục tiêu hiện tại
    /// và ánh sáng nhấp nháy trên nút Lò Rèn khi người chơi còn lượt rèn chưa dùng.
    /// </summary>
    private void AnimateHeroTokenAndTargetNodes()
    {
        float time = Time.time;

        // Nhịp sáng và phóng to/thu nhỏ nhẹ cho vòng hào quang dưới chân Hiệp Sĩ
        if (heroHaloImage != null)
        {
            float pulse = 0.28f + Mathf.Sin(time * 3.5f) * 0.14f;
            heroHaloImage.color = new Color(1f, 0.84f, 0.25f, pulse);
            float scale = 1f + Mathf.Sin(time * 3.5f) * 0.08f;
            heroHaloImage.rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        // Chỉ tạo nhịp thu phóng cho nút ải mục tiêu; các nút khác giữ nguyên tỷ lệ chuẩn
        int targetIdx = currentTargetStage - 1;
        for (int i = 0; i < stageNodeObjects.Count; i++)
        {
            if (stageNodeObjects[i] == null) continue;
            if (i == targetIdx)
            {
                float nodeScale = 1f + Mathf.Sin(time * 3.2f) * 0.045f;
                stageNodeObjects[i].transform.localScale = new Vector3(nodeScale, nodeScale, 1f);
            }
            else if (stageNodeObjects[i].transform.localScale != Vector3.one)
            {
                stageNodeObjects[i].transform.localScale = Vector3.one;
            }
        }

        // Nhấp nháy ánh vàng cam trên nút Mở Lò Rèn nếu người chơi còn lượt nâng cấp đang chờ
        if (openForgeGlowOutlineImg != null && GameManager.Instance != null && GameManager.Instance.pendingForgeUpgrades > 0)
        {
            float glow = 0.55f + Mathf.Sin(time * 4f) * 0.15f;
            openForgeGlowOutlineImg.color = new Color(glow, 0.32f, 0.06f, 1f);
        }
    }

    /// <summary>
    /// Xử lý các phím tắt điều khiển nhanh trên Bản Đồ Ải:
    /// ESC mở Cài đặt, Right/D di chuyển tới ải kế, F mở Lò Rèn, Enter/Space di chuyển hoặc vào chiến đấu.
    /// </summary>
    private void HandleKeyboardShortcuts()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (!SettingsModalUI.WasEscapeConsumedThisFrame && !SettingsModalUI.IsAnyModalOpen)
            {
                OnSettingsClicked();
            }
            return;
        }

        // Chặn phím tắt di chuyển/hành động khi có modal đang mở hoặc đang chuyển cảnh
        if (SettingsModalUI.IsAnyModalOpen) return;
        if (isHeroMoving || isTransitioningScene) return;

        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
        {
            if (heroMapStage < currentTargetStage)
            {
                OnMoveToNextStageClicked();
            }
        }
        else if (Input.GetKeyDown(KeyCode.F))
        {
            OnOpenForgeClicked();
        }
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
        {
            if (heroMapStage < currentTargetStage)
            {
                OnMoveToNextStageClicked();
            }
            else
            {
                OnEnterCombatClicked();
            }
        }
    }

    // =========================================================================
    // 6. UI HELPERS & KHỞI TẠO HỆ THỐNG CƠ BẢN
    // =========================================================================

    /// <summary>
    /// Tạo một Panel dạng thẻ/viên thuốc (Pill Panel) có nền màu, viền Outline và tắt raycastTarget.
    /// </summary>
    /// <param name="parent">Transform cha chứa Panel.</param>
    /// <param name="name">Tên GameObject của Panel.</param>
    /// <param name="anchoredPos">Vị trí neo (anchoredPosition).</param>
    /// <param name="size">Kích thước Panel (width, height).</param>
    /// <param name="bgColor">Màu nền Panel.</param>
    /// <param name="outlineColor">Màu viền Outline.</param>
    /// <returns>GameObject Panel vừa tạo.</returns>
    private GameObject CreatePillPanel(
        Transform parent,
        string name,
        Vector2 anchoredPos,
        Vector2 size,
        Color bgColor,
        Color outlineColor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image img = go.AddComponent<Image>();
        img.color = bgColor;
        img.raycastTarget = false;

        Outline ol = go.AddComponent<Outline>();
        ol.effectColor = outlineColor;
        ol.effectDistance = new Vector2(1.5f, -1.5f);
        return go;
    }

    /// <summary>
    /// Tạo một nút bấm mang phong cách Dark Fantasy gồm nền Image, viền Outline dày 2px, Button và nhãn TextMeshProUGUI bên trong.
    /// </summary>
    /// <param name="parent">Transform cha chứa nút.</param>
    /// <param name="name">Tên GameObject của nút.</param>
    /// <param name="caption">Chuỗi chữ hiển thị trên nút.</param>
    /// <param name="anchoredPos">Vị trí neo (anchoredPosition).</param>
    /// <param name="size">Kích thước nút (width, height).</param>
    /// <param name="bgColor">Màu nền nút.</param>
    /// <param name="outlineColor">Màu viền Outline của nút.</param>
    /// <param name="textColor">Màu chữ nhãn nút.</param>
    /// <param name="fontSize">Cỡ chữ của nhãn.</param>
    /// <returns>Component Button vừa tạo.</returns>
    private Button CreateStyledButton(
        Transform parent,
        string name,
        string caption,
        Vector2 anchoredPos,
        Vector2 size,
        Color bgColor,
        Color outlineColor,
        Color textColor,
        float fontSize)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image img = go.AddComponent<Image>();
        img.color = bgColor;

        Outline ol = go.AddComponent<Outline>();
        ol.effectColor = outlineColor;
        ol.effectDistance = new Vector2(2f, -2f);

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        CreateTMPChild(
            go.transform,
            "Label",
            caption,
            Vector2.zero,
            size - new Vector2(12f, 6f),
            fontSize,
            textColor);

        return btn;
    }

    /// <summary>
    /// Tạo đối tượng văn bản TextMeshProUGUI con tại vị trí và kích thước cho trước.
    /// </summary>
    /// <param name="parent">Transform cha chứa văn bản.</param>
    /// <param name="name">Tên GameObject của văn bản.</param>
    /// <param name="text">Nội dung chuỗi hiển thị.</param>
    /// <param name="anchoredPos">Vị trí neo (anchoredPosition).</param>
    /// <param name="size">Kích thước khung chữ (width, height).</param>
    /// <param name="fontSize">Cỡ chữ.</param>
    /// <param name="color">Màu chữ.</param>
    /// <param name="align">Cách căn lề văn bản (mặc định Center).</param>
    /// <returns>Component TextMeshProUGUI vừa tạo.</returns>
    private TextMeshProUGUI CreateTMPChild(
        Transform parent,
        string name,
        string text,
        Vector2 anchoredPos,
        Vector2 size,
        float fontSize,
        Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        TextMeshProUGUI tmp = UIBuilder.CreateTMP(parent, name, text, fontSize, color, align);
        RectTransform rt = tmp.rectTransform;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        return tmp;
    }

    /// <summary>
    /// Cập nhật nhanh nội dung nhãn chữ con TextMeshProUGUI bên trong một Button.
    /// </summary>
    /// <param name="btn">Button cần đổi chữ.</param>
    /// <param name="text">Nội dung chuỗi mới.</param>
    private void UpdateButtonText(Button btn, string text)
    {
        if (btn == null) return;
        TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>();
        SetTMPText(tmp, text);
    }

    /// <summary>
    /// Gán an toàn chuỗi văn bản cho TextMeshProUGUI nếu tham chiếu khác null.
    /// </summary>
    /// <param name="tmpComp">Component TextMeshProUGUI đích.</param>
    /// <param name="value">Chuỗi giá trị mới.</param>
    private static void SetTMPText(TextMeshProUGUI tmpComp, string value)
    {
        if (tmpComp != null) tmpComp.text = value;
    }

    /// <summary>
    /// Chuyển tiếp nhanh tới UIBuilder.FullFill để kéo giãn RectTransform phủ toàn bộ cha.
    /// </summary>
    /// <param name="rt">RectTransform cần kéo giãn toàn khung.</param>
    private static void FullFill(RectTransform rt) => UIBuilder.FullFill(rt);

    /// <summary>
    /// Đảm bảo Scene StageMap luôn có Camera chính (kèm AudioListener) và EventSystem (ưu tiên InputSystem mới, dự phòng StandaloneInputModule)
    /// để UI hoạt động đúng kể cả khi chạy độc lập Scene này.
    /// </summary>
    private static void EnsureCameraAndEventSystem()
    {
        // Tạo Main Camera trực giao nền tối nếu Scene chưa có Camera
        if (FindAnyObjectByType<Camera>() == null)
        {
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.03f, 0.06f, 1f);
            cam.orthographic = true;
            cam.depth = -1;
            camGo.AddComponent<AudioListener>();
        }

        // Tạo EventSystem nếu chưa tồn tại để tiếp nhận sự kiện click chuột/phím trên UI
        EventSystem es = FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject esGo = new GameObject("EventSystem");
            es = esGo.AddComponent<EventSystem>();
            // Ưu tiên nạp InputSystemUIInputModule bằng reflection nếu project dùng New Input System
            System.Type inputSysModule = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSysModule != null)
            {
                Component mod = esGo.AddComponent(inputSysModule);
                inputSysModule.GetMethod("AssignDefaultActions")?.Invoke(mod, null);
            }
            else
            {
                esGo.AddComponent<StandaloneInputModule>();
            }
        }
    }
}
