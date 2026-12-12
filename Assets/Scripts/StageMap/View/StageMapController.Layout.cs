using static StageMapRoute; // Nhập tĩnh tọa độ các ải, điểm checkpoint và mảng waypoint đường nối từ StageMapRoute
using TMPro; // Thư viện TextMeshPro hiển thị văn bản UI (TextMeshProUGUI, TextAlignmentOptions)
using UnityEngine; // Thư viện lõi của Unity (Canvas, GameObject, Transform, RectTransform, Image, Sprite, Texture2D, Vector2, Color, Mathf, Quaternion, HideFlags)
using UnityEngine.UI; // Thư viện UI của Unity (CanvasScaler, GraphicRaycaster, Image, Button, Outline)
using UnityEngine.SceneManagement; // Thư viện chuyển đổi Scene của Unity (SceneManager)
using System.Collections.Generic; // Thư viện danh sách tổng quát (List)

/// <summary>
/// Phần dựng giao diện (View / Layout) của partial class StageMapController:
/// khởi tạo toàn bộ cây UI Bản Đồ Ải gồm nền bản đồ, tuyến đường nối, 3 nút ải, quân cờ Hiệp Sĩ,
/// thanh tiêu đề đỉnh, bảng điều khiển đáy, khung Gothic và hộp thoại vinh danh chiến thắng.
/// </summary>
public partial class StageMapController
{
    /// <summary>
    /// Tìm hoặc tạo mới Canvas 1920x1080, xóa nhánh StageMapRoot cũ (nếu có) và dựng mới toàn bộ 8 lớp giao diện của Bản Đồ Ải.
    /// </summary>
    private void BuildOrRefreshMapSceneUI()
    {
        // Tìm Canvas sẵn có; nếu chưa có thì khởi tạo Canvas ScreenSpaceOverlay tỷ lệ chuẩn 1920x1080
        rootCanvas = FindAnyObjectByType<Canvas>();
        if (rootCanvas == null)
        {
            GameObject cvGo = new GameObject("Canvas");
            rootCanvas = cvGo.AddComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler cs = cvGo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920f, 1080f);
            cs.matchWidthOrHeight = 0.5f;
            cvGo.AddComponent<GraphicRaycaster>();
        }

        // Hủy cây UI cũ trước khi dựng lại để tránh trùng lặp đối tượng
        Transform existingRoot = rootCanvas.transform.Find("StageMapRoot");
        if (existingRoot != null)
        {
            Destroy(existingRoot.gameObject);
        }

        // Làm rỗng các danh sách theo dõi UI động trước khi nạp lại
        stageNodeObjects.Clear();
        stageNodeOutlines.Clear();
        pathSegmentImages1To2.Clear();
        pathSegmentImages2To3.Clear();

        // Tạo nút gốc StageMapRoot phủ kín toàn màn hình
        GameObject mapRoot = new GameObject("StageMapRoot");
        mapRoot.transform.SetParent(rootCanvas.transform, false);
        RectTransform rootRt = mapRoot.AddComponent<RectTransform>();
        FullFill(rootRt);

        // 1. Hình nền Bản Đồ Thế Giới (World_Map_3Stages_Overworld)
        BuildMapBackground(mapRoot.transform);

        // 2. Tuyến đường nối các Ải & Điểm mốc chiến đấu trên bản đồ
        GameObject roadsLayer = new GameObject("RoadsLayer");
        roadsLayer.transform.SetParent(mapRoot.transform, false);
        FullFill(roadsLayer.AddComponent<RectTransform>());

        BuildRoadSegments(roadsLayer.transform, Path1To2Waypoints, pathSegmentImages1To2);
        BuildRoadSegments(roadsLayer.transform, Path2To3Waypoints, pathSegmentImages2To3);
        BuildCombatCheckpointMarker(roadsLayer.transform, CombatCheckpointPos);

        // 3. Các nút Ải (Ải 1, Ải 2, Ải 3) trên Map
        GameObject nodesLayer = new GameObject("NodesLayer");
        nodesLayer.transform.SetParent(mapRoot.transform, false);
        FullFill(nodesLayer.AddComponent<RectTransform>());

        BuildStageNode(nodesLayer.transform, 1, Stage1Pos, "ẢI 1: RỪNG NGUYỀN RỦA", goblinSprite, false);
        BuildStageNode(nodesLayer.transform, 2, Stage2Pos, "ẢI 2: THÁP HẮC ÁM", orcSprite, false);
        BuildStageNode(nodesLayer.transform, 3, Stage3Pos, "BOSS ẢI 3: PHÁO ĐÀI BOSS", minotaurSprite, true);

        // 4. Quân cờ Hiệp Sĩ (Hero Token) đứng trên Bản Đồ
        BuildHeroToken(mapRoot.transform);

        // 5. Thanh Header Đỉnh (Tiêu đề, Máu Hiệp Sĩ, Lượt Rèn, Bách Khoa, Cài Đặt, Menu)
        BuildTopHeaderBar(mapRoot.transform);

        // 6. Bảng Điều Khiển Đáy (Khung thông tin Ải bên trái + Cụm 3 nút hành động bên phải)
        BuildBottomControlPanel(mapRoot.transform);

        // 7. Khung viền kim loại Gothic bao quanh màn hình
        BuildScreenGothicFrame(mapRoot.transform);

        // 8. Nếu đã chiến thắng toàn bộ 3 ải thì hiển thị hộp thoại Vinh Danh Chiến Thắng
        if (GameManager.Instance != null && GameManager.Instance.isRunVictory)
        {
            BuildRunVictoryBanner(mapRoot.transform);
        }
    }

    /// <summary>
    /// Dựng lớp ảnh nền bản đồ thế giới và lớp phủ tối mờ dịu mắt (vignette) để làm nổi bật các nút ải.
    /// </summary>
    /// <param name="parent">Transform gốc StageMapRoot.</param>
    private void BuildMapBackground(Transform parent)
    {
        EnsureMapBackgroundSprite();

        GameObject bgGo = new GameObject("MapBackground");
        bgGo.transform.SetParent(parent, false);
        FullFill(bgGo.AddComponent<RectTransform>());

        Image bgImg = bgGo.AddComponent<Image>();
        if (mapBackgroundSprite != null)
        {
            bgImg.sprite = mapBackgroundSprite;
            bgImg.color = Color.white;
        }
        else
        {
            // Màu nền tím đen dự phòng nếu không tải được ảnh nền
            bgImg.color = new Color(0.08f, 0.06f, 0.12f, 1f);
        }
        bgImg.raycastTarget = false;

        // Lớp phủ làm dịu nhẹ để các Nút Ải & Đường đi nổi bật rõ ràng
        GameObject vignetteGo = new GameObject("MapAtmosphereOverlay");
        vignetteGo.transform.SetParent(parent, false);
        FullFill(vignetteGo.AddComponent<RectTransform>());
        Image vigImg = vignetteGo.AddComponent<Image>();
        vigImg.color = new Color(0.03f, 0.02f, 0.06f, 0.18f);
        vigImg.raycastTarget = false;
    }

    /// <summary>
    /// Đảm bảo mapBackgroundSprite có dữ liệu bằng cách nạp tự động từ AssetDatabase (trong Editor) hoặc đọc trực tiếp file ảnh từ ổ đĩa.
    /// </summary>
    private void EnsureMapBackgroundSprite()
    {
#if UNITY_EDITOR
        if (mapBackgroundSprite == null)
            mapBackgroundSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Backgrounds/Maps/World_Map_3Stages_Overworld.png");
        if (mapBackgroundSprite == null)
            mapBackgroundSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Backgrounds/Maps/World_Map_Overworld.png");
#endif
        if (mapBackgroundSprite == null)
            mapBackgroundSprite = LoadSpriteFromFile("Assets/Art/Backgrounds/Maps/World_Map_3Stages_Overworld.png");
        if (mapBackgroundSprite == null)
            mapBackgroundSprite = LoadSpriteFromFile("Assets/Art/Backgrounds/Maps/World_Map_Overworld.png");
    }

    /// <summary>
    /// Đọc file ảnh PNG/JPG trực tiếp từ đường dẫn đĩa và chuyển đổi thành đối tượng Sprite runtime.
    /// </summary>
    /// <param name="path">Đường dẫn tệp ảnh cần nạp.</param>
    /// <returns>Sprite tạo từ file nếu thành công; ngược lại trả về null.</returns>
    private static Sprite LoadSpriteFromFile(string path)
    {
        if (!System.IO.File.Exists(path)) return null;
        try
        {
            byte[] bytes = System.IO.File.ReadAllBytes(path);
            Texture2D tex = new Texture2D(2, 2);
            if (tex.LoadImage(bytes))
            {
                tex.hideFlags = HideFlags.HideAndDontSave;
                Sprite s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                s.hideFlags = HideFlags.HideAndDontSave;
                return s;
            }
            Destroy(tex);
        }
        catch { }
        return null;
    }

    /// <summary>
    /// Vẽ các chấm tròn đá cổ ngữ nối giữa từng cặp điểm waypoint liên tiếp và lưu tham chiếu Image vào danh sách để đổi màu theo tiến độ.
    /// </summary>
    /// <param name="parent">Transform lớp RoadsLayer.</param>
    /// <param name="waypoints">Mảng tọa độ các điểm gấp khúc của tuyến đường.</param>
    /// <param name="segmentList">Danh sách lưu các Image chấm đường để cập nhật màu động.</param>
    private void BuildRoadSegments(Transform parent, Vector2[] waypoints, List<Image> segmentList)
    {
        if (waypoints == null || waypoints.Length < 2) return;

        for (int i = 0; i < waypoints.Length - 1; i++)
        {
            Vector2 a = waypoints[i];
            Vector2 b = waypoints[i + 1];
            Vector2 diff = b - a;
            float dist = diff.magnitude;
            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

            // Vẽ các chấm đá cổ ngữ màu vàng hổ phách sáng cách nhau khoảng 34px dọc theo đường đi
            int steps = Mathf.Max(2, Mathf.RoundToInt(dist / 34f));
            for (int s = 1; s < steps; s++)
            {
                float t = s / (float)steps;
                Vector2 dotPos = Vector2.Lerp(a, b, t);

                GameObject dotGo = new GameObject($"RoadStep_{i}_{s}");
                dotGo.transform.SetParent(parent, false);
                RectTransform dotRt = dotGo.AddComponent<RectTransform>();
                dotRt.anchoredPosition = dotPos;
                dotRt.sizeDelta = new Vector2(16f, 16f);
                dotRt.localRotation = Quaternion.Euler(0f, 0f, angle);

                Image dotImg = dotGo.AddComponent<Image>();
                dotImg.sprite = ProceduralUISprites.GetSharpCircleSprite();
                dotImg.color = new Color(0.98f, 0.74f, 0.25f, 0.95f);
                dotImg.raycastTarget = false;

                Outline ol = dotGo.AddComponent<Outline>();
                ol.effectColor = new Color(0.08f, 0.05f, 0.02f, 0.95f);
                ol.effectDistance = new Vector2(1.5f, -1.5f);

                segmentList.Add(dotImg);
            }
        }
    }

    /// <summary>
    /// Tạo biểu tượng điểm mốc giao tranh (song kiếm kèm mũi tên chỉ xuống) tại vị trí chỉ định trên tuyến đường.
    /// </summary>
    /// <param name="parent">Transform lớp RoadsLayer.</param>
    /// <param name="pos">Tọa độ neo của điểm mốc chiến đấu.</param>
    private void BuildCombatCheckpointMarker(Transform parent, Vector2 pos)
    {
        GameObject cpGo = new GameObject("CombatCheckpointMarker");
        cpGo.transform.SetParent(parent, false);
        RectTransform rt = cpGo.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(46f, 46f);

        Image bg = cpGo.AddComponent<Image>();
        bg.sprite = ProceduralUISprites.GetSharpCircleSprite();
        bg.color = new Color(0.18f, 0.12f, 0.06f, 0.98f);
        bg.raycastTarget = false;

        Outline ol = cpGo.AddComponent<Outline>();
        ol.effectColor = new Color(0.98f, 0.78f, 0.28f, 1f);
        ol.effectDistance = new Vector2(2f, -2f);

        CreateTMPChild(cpGo.transform, "CrossedSwords", "⚔", Vector2.zero, new Vector2(40f, 40f), 22f, new Color(1f, 0.88f, 0.45f, 1f));

        // Mũi tên nhỏ chỉ xuống ngay bên dưới vòng tròn mốc
        CreateTMPChild(cpGo.transform, "DownArrow", "▼", new Vector2(0f, -28f), new Vector2(24f, 20f), 13f, new Color(1f, 0.82f, 0.25f, 0.95f));
    }

    /// <summary>
    /// Xây dựng một Nút Ải (Stage Node) tương tác trên bản đồ gồm vòng tròn viền màu, ảnh chân dung kẻ địch,
    /// huy hiệu Boss (nếu là ải 3) và bảng tên ải bên dưới.
    /// </summary>
    /// <param name="parent">Transform lớp NodesLayer.</param>
    /// <param name="stageNumber">Chỉ số ải (1, 2 hoặc 3).</param>
    /// <param name="pos">Tọa độ đặt nút ải trên bản đồ.</param>
    /// <param name="stageTitle">Chuỗi tên ải hiển thị trên bảng tên bên dưới.</param>
    /// <param name="enemyPortrait">Sprite chân dung kẻ địch của ải.</param>
    /// <param name="isBoss">True nếu là ải Boss cuối (kích thước lớn hơn và có huy hiệu đỏ trên đỉnh).</param>
    private void BuildStageNode(
        Transform parent,
        int stageNumber,
        Vector2 pos,
        string stageTitle,
        Sprite enemyPortrait,
        bool isBoss)
    {
        GameObject nodeGo = new GameObject($"StageNode_{stageNumber}");
        nodeGo.transform.SetParent(parent, false);
        RectTransform rt = nodeGo.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        // Nút Boss lớn hơn (146x146) so với ải thường (124x124)
        Vector2 nodeSize = isBoss ? new Vector2(146f, 146f) : new Vector2(124f, 124f);
        rt.sizeDelta = nodeSize;

        Image outerRing = nodeGo.AddComponent<Image>();
        outerRing.sprite = ProceduralUISprites.GetSharpCircleSprite();
        Color nodeRingColor = stageNumber == 1
            ? new Color(0.25f, 0.95f, 0.55f, 1f) // Ải 1: Viền Xanh Ngọc Emerald
            : (stageNumber == 2
                ? new Color(1f, 0.82f, 0.25f, 1f)  // Ải 2: Viền Vàng Hổ Phách
                : new Color(0.95f, 0.22f, 0.22f, 1f)); // Ải 3: Viền Đỏ Huyết Boss

        outerRing.color = new Color(0.08f, 0.07f, 0.12f, 0.96f);

        Outline nodeOl = nodeGo.AddComponent<Outline>();
        nodeOl.effectColor = nodeRingColor;
        nodeOl.effectDistance = new Vector2(3.5f, -3.5f);

        // Ghi nhận chỉ số ải vào biến cục bộ để gán vào sự kiện click
        int capturedStage = stageNumber;
        Button btn = nodeGo.AddComponent<Button>();
        btn.targetGraphic = outerRing;
        btn.onClick.AddListener(() => OnStageNodeClicked(capturedStage));

        // Khung chân dung Quái Vật bên trong Node
        GameObject innerGo = new GameObject("PortraitFrame");
        innerGo.transform.SetParent(nodeGo.transform, false);
        RectTransform innerRt = innerGo.AddComponent<RectTransform>();
        innerRt.anchoredPosition = Vector2.zero;
        innerRt.sizeDelta = isBoss ? new Vector2(108f, 108f) : new Vector2(90f, 90f);

        Image portraitImg = innerGo.AddComponent<Image>();
        if (enemyPortrait != null)
        {
            portraitImg.sprite = enemyPortrait;
            portraitImg.preserveAspect = true;
            portraitImg.color = Color.white;
        }
        else
        {
            portraitImg.sprite = ProceduralUISprites.GetSharpCircleSprite();
            portraitImg.color = new Color(0.45f, 0.12f, 0.15f, 1f);
        }
        portraitImg.raycastTarget = false;

        // Nếu là Boss Ải 3: Huy hiệu đỏ ở trên đỉnh
        if (isBoss)
        {
            GameObject bossBadge = CreatePillPanel(
                nodeGo.transform,
                "BossTopBadge",
                new Vector2(0f, 86f),
                new Vector2(130f, 28f),
                new Color(0.68f, 0.12f, 0.14f, 0.96f),
                new Color(1f, 0.35f, 0.35f, 0.95f));

            CreateTMPChild(
                bossBadge.transform,
                "BossBadgeText",
                "BOSS ẢI 3",
                Vector2.zero,
                new Vector2(120f, 26f),
                13.5f,
                new Color(1f, 0.94f, 0.88f, 1f));
        }

        // Bảng tên Ải dưới chân Node
        float plateWidth = isBoss ? 260f : (stageNumber == 1 ? 230f : 210f);
        float plateY = isBoss ? -88f : -78f;
        GameObject titlePlate = CreatePillPanel(
            nodeGo.transform,
            "StageTitlePlate",
            new Vector2(0f, plateY),
            new Vector2(plateWidth, 34f),
            new Color(0.08f, 0.07f, 0.10f, 0.96f),
            new Color(0.65f, 0.50f, 0.25f, 0.85f));

        CreateTMPChild(
            titlePlate.transform,
            "StageNameText",
            stageTitle,
            Vector2.zero,
            new Vector2(plateWidth - 10f, 30f),
            13.5f,
            new Color(0.96f, 0.90f, 0.78f, 1f));

        stageNodeObjects.Add(nodeGo);
        stageNodeOutlines.Add(nodeOl);
    }

    /// <summary>
    /// Xây dựng quân cờ Hiệp Sĩ (HeroMapToken) gồm vòng hào quang vàng, khung tròn viền vàng,
    /// ảnh đại diện Hiệp Sĩ và nhãn "HIỆP SĨ" phía trên.
    /// </summary>
    /// <param name="parent">Transform gốc StageMapRoot.</param>
    private void BuildHeroToken(Transform parent)
    {
        GameObject heroGo = new GameObject("HeroMapToken");
        heroGo.transform.SetParent(parent, false);
        heroTokenRect = heroGo.AddComponent<RectTransform>();
        heroTokenRect.anchoredPosition = GetHeroTokenPosition(heroMapStage);
        heroTokenRect.sizeDelta = new Vector2(96f, 96f);

        // Vòng hào quang vàng dưới chân Hiệp Sĩ
        GameObject haloGo = new GameObject("HeroHalo");
        haloGo.transform.SetParent(heroGo.transform, false);
        RectTransform haloRt = haloGo.AddComponent<RectTransform>();
        haloRt.anchoredPosition = Vector2.zero;
        haloRt.sizeDelta = new Vector2(108f, 108f);
        heroHaloImage = haloGo.AddComponent<Image>();
        heroHaloImage.sprite = ProceduralUISprites.GetSharpCircleSprite();
        heroHaloImage.color = new Color(1f, 0.85f, 0.25f, 0.35f);
        heroHaloImage.raycastTarget = false;

        // Khung tròn đại diện Hiệp Sĩ
        GameObject tokenBgGo = new GameObject("TokenCircle");
        tokenBgGo.transform.SetParent(heroGo.transform, false);
        RectTransform tokenBgRt = tokenBgGo.AddComponent<RectTransform>();
        tokenBgRt.anchoredPosition = Vector2.zero;
        tokenBgRt.sizeDelta = new Vector2(88f, 88f);

        Image tokenBgImg = tokenBgGo.AddComponent<Image>();
        tokenBgImg.sprite = ProceduralUISprites.GetSharpCircleSprite();
        tokenBgImg.color = new Color(0.10f, 0.18f, 0.32f, 0.98f);
        tokenBgImg.raycastTarget = false;

        Outline tokenOl = tokenBgGo.AddComponent<Outline>();
        tokenOl.effectColor = new Color(1f, 0.88f, 0.28f, 1f);
        tokenOl.effectDistance = new Vector2(2.5f, -2.5f);

        // Hình Hiệp Sĩ
        GameObject sprGo = new GameObject("HeroSprite");
        sprGo.transform.SetParent(tokenBgGo.transform, false);
        RectTransform sprRt = sprGo.AddComponent<RectTransform>();
        sprRt.anchoredPosition = new Vector2(0f, 2f);
        sprRt.sizeDelta = new Vector2(74f, 74f);

        Image sprImg = sprGo.AddComponent<Image>();
        if (heroTokenSprite != null)
        {
            sprImg.sprite = heroTokenSprite;
            sprImg.preserveAspect = true;
            sprImg.color = Color.white;
        }
        else
        {
            sprImg.sprite = ProceduralUISprites.GetSharpCircleSprite();
            sprImg.color = new Color(0.3f, 0.75f, 1f, 1f);
        }
        sprImg.raycastTarget = false;

        // Nhãn "HIỆP SĨ" trên đầu quân cờ
        GameObject tagGo = CreatePillPanel(
            heroGo.transform,
            "HeroTokenTag",
            new Vector2(0f, 56f),
            new Vector2(104f, 24f),
            new Color(0.08f, 0.07f, 0.10f, 0.96f),
            new Color(1f, 0.84f, 0.25f, 0.95f));

        CreateTMPChild(
            tagGo.transform,
            "HeroTagText",
            "HIỆP SĨ",
            Vector2.zero,
            new Vector2(96f, 22f),
            12f,
            new Color(1f, 0.92f, 0.55f, 1f));
    }

    /// <summary>
    /// Xây dựng Thanh Tiêu Đề Đỉnh (TopHeaderBar) chứa tên bản đồ bên trái và cụm trạng thái/nút nhanh bên phải
    /// (HP Hiệp Sĩ, Lượt Rèn, Bách Khoa, Cài Đặt [ESC], Menu Chính).
    /// </summary>
    /// <param name="parent">Transform gốc StageMapRoot.</param>
    private void BuildTopHeaderBar(Transform parent)
    {
        GameObject topBar = new GameObject("TopHeaderBar");
        topBar.transform.SetParent(parent, false);
        RectTransform rt = topBar.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, 54f);

        Image barImg = topBar.AddComponent<Image>();
        barImg.color = new Color(0.05f, 0.05f, 0.08f, 0.96f);

        Outline barOl = topBar.AddComponent<Outline>();
        barOl.effectColor = new Color(0.45f, 0.38f, 0.28f, 0.75f);
        barOl.effectDistance = new Vector2(0f, -1.5f);

        // Điểm nhấn Gothic ở giữa đáy Header
        CreateTMPChild(
            topBar.transform,
            "HeaderGothicNotch",
            "◆",
            new Vector2(0f, -54f),
            new Vector2(24f, 20f),
            13f,
            new Color(0.65f, 0.52f, 0.30f, 0.9f));

        // Tiêu đề Bản Đồ bên trái
        CreateTMPChild(
            topBar.transform,
            "MapMainTitle",
            "BẢN ĐỒ HÀNH TRÌNH — VÙNG ĐẤT NGUYỀN RỦA",
            new Vector2(-610f, -27f),
            new Vector2(640f, 32f),
            18f,
            new Color(0.92f, 0.88f, 0.78f, 1f),
            align: TextAlignmentOptions.MidlineLeft);

        // --- CỤM ĐIỀU KHIỂN BÊN PHẢI ---
        // 1. Nút Menu Chính ở góc ngoài cùng bên phải
        Button menuBtn = CreateStyledButton(
            topBar.transform,
            "MainMenuButton",
            "MENU CHÍNH",
            new Vector2(870f, -27f),
            new Vector2(128f, 36f),
            new Color(0.14f, 0.10f, 0.14f, 0.96f),
            new Color(0.68f, 0.45f, 0.32f, 0.85f),
            new Color(0.94f, 0.88f, 0.80f, 1f),
            13.5f);
        menuBtn.onClick.AddListener(OnMainMenuClicked);

        // 2. Nút Cài Đặt [ESC] (mở trực tiếp SettingsModalUI ngay trên Bản Đồ)
        Button settingsBtn = CreateStyledButton(
            topBar.transform,
            "MapSettingsButton",
            "  CÀI ĐẶT [ESC]",
            new Vector2(716f, -27f),
            new Vector2(160f, 36f),
            new Color(0.18f, 0.14f, 0.28f, 0.96f),
            new Color(0.92f, 0.74f, 0.28f, 0.92f),
            new Color(0.98f, 0.92f, 0.78f, 1f),
            13.5f);
        SettingsModalUI.AttachGearIconToButton(settingsBtn, new Color(0.98f, 0.82f, 0.34f, 1f), 16f, 13f);
        settingsBtn.onClick.AddListener(OnSettingsClicked);

        // 3. Nút Bách Khoa
        Button codexBtn = CreateStyledButton(
            topBar.transform,
            "MapCodexButton",
            "BÁCH KHOA",
            new Vector2(556f, -27f),
            new Vector2(140f, 36f),
            new Color(0.10f, 0.16f, 0.28f, 0.96f),
            new Color(0.42f, 0.76f, 0.98f, 0.85f),
            new Color(0.92f, 0.92f, 0.96f, 1f),
            13.5f);
        codexBtn.onClick.AddListener(() =>
        {
            AudioManager.ResolveInstance().PlayButtonClick();
            if (rootCanvas != null) DiceCodexModalUI.ToggleOrCreate(rootCanvas.transform);
        });

        // 4. Nút Lượt Rèn
        Button forgeHeaderBtn = CreateStyledButton(
            topBar.transform,
            "HeaderForgeButton",
            "⚔ LƯỢT RÈN",
            new Vector2(408f, -27f),
            new Vector2(136f, 36f),
            new Color(0.24f, 0.16f, 0.06f, 0.98f),
            new Color(0.85f, 0.65f, 0.25f, 0.9f),
            new Color(1f, 0.90f, 0.55f, 1f),
            13.5f);
        forgeHeaderBtn.onClick.AddListener(OnOpenForgeClicked);
        forgeHeaderButtonLabel = forgeHeaderBtn.GetComponentInChildren<TextMeshProUGUI>();

        // 5. Huy hiệu Máu Hiệp Sĩ (Xanh lá)
        GameObject hpBox = CreatePillPanel(
            topBar.transform,
            "HeroHPHeaderBox",
            new Vector2(228f, -27f),
            new Vector2(204f, 36f),
            new Color(0.08f, 0.24f, 0.14f, 0.96f),
            new Color(0.25f, 0.85f, 0.45f, 0.85f));

        hpStatusLabel = CreateTMPChild(
            hpBox.transform,
            "HPStatusText",
            "♥ HP HIỆP SĨ: 70/70",
            Vector2.zero,
            new Vector2(196f, 32f),
            14f,
            new Color(0.65f, 1f, 0.75f, 1f));
    }

    /// <summary>
    /// Xây dựng Thanh Điều Khiển Đáy (BottomControlBar) gồm Cột Trái (Thẻ thông tin ải &amp; 3 biểu tượng đặc trưng)
    /// và Cột Phải (Cụm 3 nút hành động: Rèn Xúc Xắc, Di Chuyển Đến Ải, Tiến Tới &amp; Đánh Ải).
    /// </summary>
    /// <param name="parent">Transform gốc StageMapRoot.</param>
    private void BuildBottomControlPanel(Transform parent)
    {
        GameObject bottomBar = new GameObject("BottomControlBar");
        bottomBar.transform.SetParent(parent, false);
        RectTransform rt = bottomBar.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, 170f);

        Image barImg = bottomBar.AddComponent<Image>();
        barImg.color = new Color(0.05f, 0.05f, 0.08f, 0.97f);

        Outline barOl = bottomBar.AddComponent<Outline>();
        barOl.effectColor = new Color(0.45f, 0.38f, 0.28f, 0.75f);
        barOl.effectDistance = new Vector2(0f, 1.5f);

        // Điểm nhấn Gothic ở giữa đỉnh Bottom Bar
        CreateTMPChild(
            bottomBar.transform,
            "BottomGothicNotch",
            "◆",
            new Vector2(0f, 170f),
            new Vector2(24f, 20f),
            13f,
            new Color(0.65f, 0.52f, 0.30f, 0.9f));

        // =====================================================================
        // CỘT TRÁI: HỘP THÔNG TIN ẢI (StageInfoCard)
        // =====================================================================
        GameObject infoCard = CreatePillPanel(
            bottomBar.transform,
            "StageInfoCard",
            new Vector2(-397f, 85f),
            new Vector2(1070f, 140f),
            new Color(0.08f, 0.07f, 0.11f, 0.96f),
            new Color(0.42f, 0.35f, 0.25f, 0.85f));

        // Dòng 1: Tên Ải & Tên Quái
        stageDetailTitleLabel = CreateTMPChild(
            infoCard.transform,
            "StageDetailTitle",
            "ẢI 1: CỬA RỪNG NGUYỀN RỦA - GOBLIN SCOUT",
            new Vector2(-10f, 38f),
            new Vector2(1000f, 30f),
            18.5f,
            new Color(0.96f, 0.92f, 0.84f, 1f),
            align: TextAlignmentOptions.MidlineLeft);

        // Dòng 2: Tổng số ải và số ải đã qua
        stageProgressLabel = CreateTMPChild(
            infoCard.transform,
            "StageProgressText",
            "Số ải: 3    Ải đã qua: 1",
            new Vector2(-10f, 6f),
            new Vector2(1000f, 26f),
            15f,
            new Color(0.85f, 0.85f, 0.88f, 0.95f),
            align: TextAlignmentOptions.MidlineLeft);

        // Dòng 3: Nhãn và 3 biểu tượng đặc trưng [⚔] [🛡] [🔨]
        CreateTMPChild(
            infoCard.transform,
            "TraitsLabel",
            "đặc trưng:",
            new Vector2(-460f, -32f),
            new Vector2(100f, 26f),
            14.5f,
            new Color(0.75f, 0.75f, 0.80f, 0.9f),
            align: TextAlignmentOptions.MidlineLeft);

        // Badge 1: Sword (Sát thương)
        GameObject b1 = CreatePillPanel(
            infoCard.transform,
            "TraitBadge_Attack",
            new Vector2(-385f, -32f),
            new Vector2(34f, 30f),
            new Color(0.32f, 0.08f, 0.10f, 0.98f),
            new Color(0.92f, 0.28f, 0.28f, 0.9f));
        CreateTMPChild(b1.transform, "Ico", "⚔", Vector2.zero, new Vector2(30f, 26f), 15f, new Color(1f, 0.75f, 0.75f, 1f));

        // Badge 2: Shield (Giáp ảo)
        GameObject b2 = CreatePillPanel(
            infoCard.transform,
            "TraitBadge_Shield",
            new Vector2(-342f, -32f),
            new Vector2(34f, 30f),
            new Color(0.08f, 0.18f, 0.35f, 0.98f),
            new Color(0.28f, 0.68f, 0.92f, 0.9f));
        CreateTMPChild(b2.transform, "Ico", "🛡", Vector2.zero, new Vector2(30f, 26f), 15f, new Color(0.75f, 0.90f, 1f, 1f));

        // Badge 3: Forge (Lò rèn)
        GameObject b3 = CreatePillPanel(
            infoCard.transform,
            "TraitBadge_Forge",
            new Vector2(-299f, -32f),
            new Vector2(34f, 30f),
            new Color(0.30f, 0.18f, 0.06f, 0.98f),
            new Color(0.95f, 0.72f, 0.22f, 0.9f));
        CreateTMPChild(b3.transform, "Ico", "🔨", Vector2.zero, new Vector2(30f, 26f), 15f, new Color(1f, 0.88f, 0.55f, 1f));

        // =====================================================================
        // CỘT PHẢI: CỤM NÚT HÀNH ĐỘNG
        // =====================================================================
        GameObject actionCluster = new GameObject("ActionButtonsCluster");
        actionCluster.transform.SetParent(bottomBar.transform, false);
        RectTransform acRt = actionCluster.AddComponent<RectTransform>();
        acRt.anchoredPosition = new Vector2(552f, 85f);
        acRt.sizeDelta = new Vector2(760f, 140f);

        // 1. Nút Rèn Xúc Xắc Ngay (nút rộng phía trên)
        openForgeButton = CreateStyledButton(
            actionCluster.transform,
            "OpenForgeButton",
            "RÈN XÚC XẮC NGAY (+1 Lượt rèn mới)",
            new Vector2(0f, 36f),
            new Vector2(760f, 54f),
            new Color(0.65f, 0.40f, 0.08f, 1f),
            new Color(1f, 0.85f, 0.30f, 1f),
            new Color(1f, 0.96f, 0.85f, 1f),
            16.5f);
        openForgeButton.onClick.AddListener(OnOpenForgeClicked);
        openForgeGlowOutlineImg = openForgeButton.GetComponent<Image>();

        // 2. Nút Di Chuyển Đến Ải (nút xanh bên dưới-trái)
        moveNextStageButton = CreateStyledButton(
            actionCluster.transform,
            "MoveNextStageButton",
            $"DI CHUYỂN ĐẾN ẢI {currentTargetStage}",
            new Vector2(-195f, -32f),
            new Vector2(365f, 52f),
            new Color(0.12f, 0.32f, 0.55f, 1f),
            new Color(0.35f, 0.75f, 1f, 0.95f),
            Color.white,
            15.5f);
        moveNextStageButton.onClick.AddListener(OnMoveToNextStageClicked);

        // 3. Nút Tiến Tới & Đánh Ải (nút đỏ bên dưới-phải)
        enterCombatButton = CreateStyledButton(
            actionCluster.transform,
            "EnterCombatButton",
            $"TIẾN TỚI & ĐÁNH ẢI {currentTargetStage}",
            new Vector2(195f, -32f),
            new Vector2(365f, 52f),
            new Color(0.62f, 0.14f, 0.12f, 1f),
            new Color(0.95f, 0.58f, 0.22f, 1f),
            Color.white,
            16f);
        enterCombatButton.onClick.AddListener(OnEnterCombatClicked);

        // Hiệu ứng ngọn lửa nhỏ trang trí trên nút đỏ
        CreateTMPChild(
            enterCombatButton.transform,
            "FlameSparkle",
            "🔥",
            new Vector2(0f, 22f),
            new Vector2(30f, 20f),
            12f,
            new Color(1f, 0.85f, 0.4f, 0.85f));
    }

    /// <summary>
    /// Tạo các huy hiệu trang trí Gothic (⚜) tại chính giữa mép trên và mép dưới khung màn hình.
    /// </summary>
    /// <param name="parent">Transform gốc StageMapRoot.</param>
    private void BuildScreenGothicFrame(Transform parent)
    {
        GameObject frameGo = new GameObject("ScreenGothicFrame");
        frameGo.transform.SetParent(parent, false);
        FullFill(frameGo.AddComponent<RectTransform>());

        CreateTMPChild(frameGo.transform, "TopCrest", "⚜", new Vector2(0f, 532f), new Vector2(30f, 24f), 14f, new Color(0.65f, 0.52f, 0.32f, 0.9f));
        CreateTMPChild(frameGo.transform, "BottomCrest", "⚜", new Vector2(0f, -532f), new Vector2(30f, 24f), 14f, new Color(0.65f, 0.52f, 0.32f, 0.9f));
    }

    /// <summary>
    /// Xây dựng hộp thoại Vinh Danh Chiến Thắng phủ toàn màn hình khi người chơi đã chinh phục xong cả 3 ải,
    /// kèm hai lựa chọn: Chơi lại từ đầu (New Run) hoặc Đóng để tiếp tục xem bản đồ &amp; Lò Rèn.
    /// </summary>
    /// <param name="parent">Transform gốc StageMapRoot.</param>
    private void BuildRunVictoryBanner(Transform parent)
    {
        GameObject modalGo = new GameObject("VictoryMapModal");
        modalGo.transform.SetParent(parent, false);
        FullFill(modalGo.AddComponent<RectTransform>());

        Image backdrop = modalGo.AddComponent<Image>();
        backdrop.color = new Color(0.02f, 0.01f, 0.04f, 0.78f);

        // Hộp thoại chính chứa nội dung chúc mừng
        GameObject box = CreatePillPanel(
            modalGo.transform,
            "VictoryDialogBox",
            Vector2.zero,
            new Vector2(720f, 360f),
            new Color(0.09f, 0.07f, 0.14f, 0.98f),
            new Color(1f, 0.82f, 0.25f, 1f));

        CreateTMPChild(
            box.transform,
            "WinTitle",
            "🏆 CHIẾN THẮNG HOÀN TOÀN!",
            new Vector2(0f, 110f),
            new Vector2(660f, 50f),
            34f,
            new Color(1f, 0.86f, 0.28f, 1f));

        CreateTMPChild(
            box.transform,
            "WinDesc",
            "Hiệp Sĩ đã đánh bại Minotaur Boss và chinh phục toàn bộ 3 Ải của Vùng Đất Nguyền Rủa!\r\nBạn có thể ghé Xưởng Rèn Huyền Thoại hoặc bắt đầu một Hành Trình Mới.",
            new Vector2(0f, 25f),
            new Vector2(640f, 80f),
            18f,
            new Color(0.92f, 0.94f, 0.98f, 1f));

        // Nút Chơi Lại Từ Đầu (New Run)
        Button newRunBtn = CreateStyledButton(
            box.transform,
            "VictoryNewRunButton",
            "🔄 CHƠI LẠI TỪ ĐẦU (NEW RUN)",
            new Vector2(-170f, -95f),
            new Vector2(300f, 56f),
            new Color(0.62f, 0.14f, 0.14f, 1f),
            new Color(1f, 0.82f, 0.28f, 0.95f),
            Color.white,
            16f);
        newRunBtn.onClick.AddListener(() =>
        {
            if (GameManager.Instance != null) GameManager.Instance.StartNewRun();
            else SceneManager.LoadScene(SceneNames.CombatScene);
        });

        // Nút đóng hộp thoại để tiếp tục tham quan Bản Đồ và Lò Rèn
        Button closeModalBtn = CreateStyledButton(
            box.transform,
            "VictoryInspectMapButton",
            "🗺 XEM BẢN ĐỒ & XƯỞNG RÈN",
            new Vector2(170f, -95f),
            new Vector2(300f, 56f),
            new Color(0.16f, 0.24f, 0.42f, 1f),
            new Color(0.45f, 0.82f, 1f, 0.9f),
            Color.white,
            16f);
        closeModalBtn.onClick.AddListener(() => modalGo.SetActive(false));
    }
}
