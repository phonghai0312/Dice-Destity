using static StageMapRoute;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// StageMapController — Điều phối màn hình Bản Đồ Ải (StageMap):
/// - Bố cục chuẩn Dark Fantasy: Thanh Header gọn gàng trên đỉnh, Bản Đồ 3 Ải với đường nối ở giữa,
///   và Thanh Điều Khiển đáy gồm Khung Thông Tin Ải bên trái & Cụm 3 Nút Hành Động bên phải.
/// - Cho phép di chuyển Hiệp Sĩ qua các ải, mở Xưởng Rèn Xúc Xắc và Tiến tới khiêu chiến ải kế tiếp.
/// </summary>
public partial class StageMapController : MonoBehaviour
{
    [Header("Map Visual Assets")]
    public Sprite mapBackgroundSprite;
    public Sprite heroTokenSprite;
    public Sprite goblinSprite;
    public Sprite orcSprite;
    public Sprite minotaurSprite;
    public Sprite forgeIconSprite;
    public Sprite attackIconSprite;
    public Sprite shieldIconSprite;

    private System.Type tmpType;
    private Canvas rootCanvas;

    // Trạng thái tiến trình trên Map
    private int currentTargetStage = 2;
    private int heroMapStage = 1;
    private int highestUnlockedStage = 2;
    private int selectedInspectStage = 2;
    private bool isHeroMoving = false;
    private bool isTransitioningScene = false;

    // Tham chiếu UI động
    private RectTransform heroTokenRect;
    private Image heroHaloImage;
    private Component hpStatusLabel;
    private Component forgeHeaderButtonLabel;
    private Component stageDetailTitleLabel;
    private Component stageProgressLabel;

    private Button moveNextStageButton;
    private Button enterCombatButton;
    private Button openForgeButton;
    private Image openForgeGlowOutlineImg;

    private readonly List<GameObject> stageNodeObjects = new List<GameObject>();
    private readonly List<Outline> stageNodeOutlines = new List<Outline>();
    private readonly List<Component> stageNodeStatusLabels = new List<Component>();
    private readonly List<Image> pathSegmentImages1To2 = new List<Image>();
    private readonly List<Image> pathSegmentImages2To3 = new List<Image>();

    private static Sprite cachedCircleSprite;

    private void Awake()
    {
        tmpType = System.Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");
        EnsureCircleSprite();
        EnsureCameraAndEventSystem();
    }

    private void Start()
    {
        GameManager gm = GameManager.ResolveInstance();
        SyncProgressionStateFromGameManager(gm);
        ResolveFallbackSpritesFromGameManager(gm);

        BuildOrRefreshMapSceneUI();
        RefreshAllMapVisuals();
    }

    private void Update()
    {
        AnimateHeroTokenAndTargetNodes();
        HandleKeyboardShortcuts();
    }

    // =========================================================================
    // 1. ĐỒNG BỘ DỮ LIỆU TIẾN TRÌNH TỪ GAMEMANAGER
    // =========================================================================

    private void SyncProgressionStateFromGameManager(GameManager gm)
    {
        if (gm != null)
        {
            gm.EnsureDiceBagInitialized();

            // Nếu người chơi mở trực tiếp scene StageMap trong Editor để test khi chưa đánh trận nào
            if (gm.lastClearedStageIndex == 0 && gm.currentStageIndex <= 1 && !gm.isRunVictory)
            {
                gm.lastClearedStageIndex = 1;
                gm.heroMapStageIndex = 1;
                gm.currentStageIndex = 2;
                gm.highestUnlockedStageIndex = 2;
                gm.pendingForgeUpgrades = Mathf.Max(1, gm.pendingForgeUpgrades);
            }

            int totalStages = gm.GetTotalStages();
            currentTargetStage = Mathf.Clamp(gm.currentStageIndex, 1, totalStages);
            highestUnlockedStage = Mathf.Clamp(Mathf.Max(gm.highestUnlockedStageIndex, currentTargetStage), 1, totalStages);
            heroMapStage = Mathf.Clamp(gm.heroMapStageIndex, 1, highestUnlockedStage);
            selectedInspectStage = currentTargetStage;
        }
        else
        {
            currentTargetStage = 2;
            highestUnlockedStage = 2;
            heroMapStage = 1;
            selectedInspectStage = 2;
        }
    }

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

    private void RefreshAllMapVisuals()
    {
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

        // 2. Cập nhật màu sắc Tuyến Đường (Road Segments)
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
                seg.color = new Color(0.45f, 0.38f, 0.58f, 0.45f);
        }

        foreach (Image seg in pathSegmentImages2To3)
        {
            if (seg == null) continue;
            if (heroMapStage >= 3 || isVictory)
                seg.color = new Color(0.25f, 0.95f, 0.58f, 0.92f);
            else if (stage2Cleared || highestUnlockedStage >= 3)
                seg.color = new Color(0.98f, 0.42f, 0.35f, 0.95f); // Đường mở khóa tới Boss (Đỏ cam)
            else
                seg.color = new Color(0.35f, 0.30f, 0.45f, 0.38f);
        }

        // 3. Cập nhật viền các Nút Ải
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
        UpdateStageDetailCard(selectedInspectStage, forgeCount);

        // 5. Cập nhật trạng thái 3 Nút Hành Động chính
        if (openForgeButton != null)
        {
            openForgeButton.interactable = !isHeroMoving && !isTransitioningScene;
            string forgeBtnText = forgeCount > 0
                ? $"RÈN XÚC XẮC NGAY (+{forgeCount} Lượt rèn mới)"
                : "RÈN XÚC XẮC (VÀO LÒ RÈN)";
            UpdateButtonText(openForgeButton, forgeBtnText);
        }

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

    private void UpdateStageDetailCard(int stageNum, int forgeCount)
    {
        string title;
        switch (stageNum)
        {
            case 1:
                title = "ẢI 1: CỬA RỪNG NGUYÊN RỦA - GOBLIN SCOUT";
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
        SetTMPText(stageProgressLabel, $"Số ải: 3    Ải đã qua: {cleared}");
    }

    // =========================================================================
    // 4. XỬ LÝ DI CHUYỂN HIỆP SĨ TRÊN MAP & CHUYỂN SCENE
    // =========================================================================

    public void OnStageNodeClicked(int clickedStage)
    {
        if (isHeroMoving || isTransitioningScene) return;

        selectedInspectStage = clickedStage;

        // Nếu click vào ải chưa mở khóa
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
            SceneManager.LoadScene("TheForge");
        }
    }

    public void OnSettingsClicked()
    {
        if (isTransitioningScene) return;
        AudioManager.ResolveInstance().PlayButtonClick();
        SettingsModalUI.ToggleOrCreate(
            rootCanvas != null ? rootCanvas.transform : null,
            SettingsModalUI.SettingsContext.StageMap);
    }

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
            SceneManager.LoadScene("MainMenu");
        }
    }

    private IEnumerator MoveHeroAlongPathCoroutine(int fromStage, int toStage, bool autoEnterCombatAfterMove)
    {
        isHeroMoving = true;
        RefreshAllMapVisuals();

        List<Vector2> waypoints = GetWaypointsBetweenStages(fromStage, toStage);
        Vector2 startOffset = GetHeroTokenPosition(fromStage) - GetStageNodePosition(fromStage);
        Vector2 endOffset = GetHeroTokenPosition(toStage) - GetStageNodePosition(toStage);

        for (int i = 1; i < waypoints.Count; i++)
        {
            Vector2 startPos = heroTokenRect != null ? heroTokenRect.anchoredPosition : (waypoints[i - 1] + startOffset);
            Vector2 currentOffset = Vector2.Lerp(startOffset, endOffset, i / (float)waypoints.Count);
            Vector2 endPos = waypoints[i] + currentOffset;

            float duration = 0.22f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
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

        if (autoEnterCombatAfterMove)
        {
            yield return new WaitForSeconds(0.25f);
            yield return StartCoroutine(LaunchCombatAfterBriefEffect());
        }
    }

    private IEnumerator LaunchCombatAfterBriefEffect()
    {
        isTransitioningScene = true;
        RefreshAllMapVisuals();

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

        if (GameManager.Instance != null)
        {
            GameManager.Instance.currentStageIndex = currentTargetStage;
            GameManager.Instance.heroMapStageIndex = heroMapStage;
            GameManager.Instance.LoadCombatScene();
        }
        else
        {
            SceneManager.LoadScene("CombatScene");
        }
    }

    // =========================================================================
    // 5. HIỆU ỨNG ĐỘNG TRÊN BẢN ĐỒ & PHÍM TẮT ĐIỀU KHIỂN
    // =========================================================================

    private void AnimateHeroTokenAndTargetNodes()
    {
        float time = Time.time;

        if (heroHaloImage != null)
        {
            float pulse = 0.28f + Mathf.Sin(time * 3.5f) * 0.14f;
            heroHaloImage.color = new Color(1f, 0.84f, 0.25f, pulse);
            float scale = 1f + Mathf.Sin(time * 3.5f) * 0.08f;
            heroHaloImage.rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        int targetIdx = currentTargetStage - 1;
        if (targetIdx >= 0 && targetIdx < stageNodeObjects.Count && stageNodeObjects[targetIdx] != null)
        {
            float nodeScale = 1f + Mathf.Sin(time * 3.2f) * 0.045f;
            stageNodeObjects[targetIdx].transform.localScale = new Vector3(nodeScale, nodeScale, 1f);
        }

        if (openForgeGlowOutlineImg != null && GameManager.Instance != null && GameManager.Instance.pendingForgeUpgrades > 0)
        {
            float glow = 0.55f + Mathf.Sin(time * 4f) * 0.15f;
            openForgeGlowOutlineImg.color = new Color(glow, 0.32f, 0.06f, 1f);
        }
    }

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

    private Component CreateTMPChild(
        Transform parent,
        string name,
        string text,
        Vector2 anchoredPos,
        Vector2 size,
        float fontSize,
        Color color,
        int align = 514)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        if (tmpType == null) return null;
        Component tmp = go.AddComponent(tmpType);
        SetTMPText(tmp, text);
        tmpType.GetProperty("fontSize")?.SetValue(tmp, fontSize);
        tmpType.GetProperty("color")?.SetValue(tmp, color);
        tmpType.GetProperty("alignment")?.SetValue(tmp, align);
        tmpType.GetProperty("raycastTarget")?.SetValue(tmp, false);
        return tmp;
    }

    private void UpdateButtonText(Button btn, string text)
    {
        if (btn == null || tmpType == null) return;
        Component tmp = btn.GetComponentInChildren(tmpType);
        SetTMPText(tmp, text);
    }

    private void SetTMPText(Component tmpComp, string value)
    {
        if (tmpComp == null || tmpType == null) return;
        tmpType.GetProperty("text")?.SetValue(tmpComp, value);
    }

    private static void FullFill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
    }

    private static void EnsureCircleSprite()
    {
        if (cachedCircleSprite != null) return;
        int sz = 64;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x / (float)(sz - 1)) * 2f - 1f;
                float ny = (y / (float)(sz - 1)) * 2f - 1f;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float alpha = Mathf.Clamp01((1f - dist) * 12f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f));
    }

    private static void EnsureCameraAndEventSystem()
    {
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

        EventSystem es = FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject esGo = new GameObject("EventSystem");
            es = esGo.AddComponent<EventSystem>();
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
