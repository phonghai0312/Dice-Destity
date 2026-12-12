using UnityEngine; // Thư viện lõi của Unity (MonoBehaviour, GameObject, Transform, Sprite, Texture2D, Color, Time, Mathf, ...)
using UnityEngine.UI; // Thư viện hệ thống UI của Unity (Button, Image, Outline, ...)
using UnityEngine.EventSystems; // Thư viện xử lý sự kiện tương tác chuột/UI (EventTrigger, EventTriggerType.PointerEnter/Exit)
using TMPro; // Thư viện TextMeshPro dùng để hiển thị tiêu đề và mô tả kỹ năng sắc nét (TextMeshProUGUI)

/// <summary>
/// CharacterSkillBarUI — Quản lý giao diện 2 Kỹ Năng Nhân Vật (Skill Thường &amp; Skill Tối Thượng)
/// kèm icon minh họa hình ảnh tuyệt chiêu, đặt gọn gàng bên dưới dòng chữ "KHAY XÚC XẮC CHIẾN THUẬT"
/// trong lòng DiceTray.
/// </summary>
public class CharacterSkillBarUI : MonoBehaviour
{
    [Header("References")]
    /// <summary>Tham chiếu tới bộ điều phối chiến đấu để kiểm tra điều kiện và kích hoạt tung kỹ năng.</summary>
    public SimpleCombatManager combatManager;
    /// <summary>Tham chiếu tới thực thể Hiệp Sĩ để theo dõi Năng lượng, giảm tiêu hao và sự kiện thay đổi trạng thái.</summary>
    public BattleEntity playerEntity;

    [Header("Skill Icons")]
    /// <summary>Biểu tượng minh họa cho Kỹ năng Thường (Normal Skill).</summary>
    public Sprite normalSkillIconSprite;
    /// <summary>Biểu tượng minh họa cho Kỹ năng Tối thượng (Ultimate Skill).</summary>
    public Sprite ultimateSkillIconSprite;

    /// <summary>Nút bấm kích hoạt Kỹ năng Thường.</summary>
    private Button normalSkillBtn;
    /// <summary>Nhãn tiêu đề và chi phí Năng lượng của Kỹ năng Thường.</summary>
    private TextMeshProUGUI normalSkillTitleText;
    /// <summary>Nhãn mô tả sát thương hoặc cảnh báo thiếu Năng lượng của Kỹ năng Thường.</summary>
    private TextMeshProUGUI normalSkillDescText;
    /// <summary>Ảnh icon hiển thị ở giữa nút Kỹ năng Thường.</summary>
    private Image normalSkillIconImg;
    /// <summary>Viền phát sáng theo nhịp của nút Kỹ năng Thường khi sẵn sàng.</summary>
    private Outline normalSkillOutline;

    /// <summary>Nút bấm kích hoạt Kỹ năng Tối thượng.</summary>
    private Button ultimateSkillBtn;
    /// <summary>Nhãn tiêu đề và chi phí Năng lượng của Kỹ năng Tối thượng.</summary>
    private TextMeshProUGUI ultimateSkillTitleText;
    /// <summary>Nhãn mô tả sát thương + thiêu đốt hoặc cảnh báo thiếu Năng lượng của Kỹ năng Tối thượng.</summary>
    private TextMeshProUGUI ultimateSkillDescText;
    /// <summary>Ảnh icon hiển thị ở giữa nút Kỹ năng Tối thượng.</summary>
    private Image ultimateSkillIconImg;
    /// <summary>Viền phát sáng theo nhịp của nút Kỹ năng Tối thượng khi sẵn sàng.</summary>
    private Outline ultimateSkillOutline;

    /// <summary>Cờ đánh dấu cây UI thanh kỹ năng đã được khởi tạo hay chưa.</summary>
    private bool isInitialized = false;
    /// <summary>Lưu trạng thái sẵn sàng ở khung hình trước của Kỹ năng Thường để tối ưu việc cập nhật viền.</summary>
    private bool wasNormalReady = false;
    /// <summary>Lưu trạng thái sẵn sàng ở khung hình trước của Kỹ năng Tối thượng để tối ưu việc cập nhật viền.</summary>
    private bool wasUltReady = false;

    /// <summary>
    /// Khởi tạo thanh kỹ năng nhân vật: nạp icon, dựng cây đối tượng UI (chỉ một lần),
    /// đăng ký lắng nghe sự kiện Năng lượng/Trạng thái của Hiệp Sĩ và cập nhật hiển thị ban đầu.
    /// </summary>
    /// <param name="manager">Tham chiếu tới <see cref="SimpleCombatManager"/> quản lý trận đấu.</param>
    /// <param name="player">Thực thể Hiệp Sĩ (<see cref="BattleEntity"/>).</param>
    /// <param name="parentCanvas">Transform của Canvas gốc chứa <c>DiceTray</c>.</param>
    public void Initialize(SimpleCombatManager manager, BattleEntity player, Transform parentCanvas)
    {
        combatManager = manager;
        playerEntity = player;

        // Nạp sprite biểu tượng kỹ năng (nếu chưa gán sẵn trong Inspector)
        LoadSkillIconSprites();

        // Chỉ dựng cây UI một lần duy nhất
        if (!isInitialized && parentCanvas != null)
        {
            BuildSkillBarHierarchy(parentCanvas);
            isInitialized = true;
        }

        // Đăng ký sự kiện từ playerEntity (gỡ trước khi thêm để tránh trùng lặp listener)
        if (playerEntity != null)
        {
            playerEntity.OnEnergyChanged -= OnPlayerEnergyChanged;
            playerEntity.OnEnergyChanged += OnPlayerEnergyChanged;
            playerEntity.OnStatusChanged -= RefreshSkillBarState;
            playerEntity.OnStatusChanged += RefreshSkillBarState;
        }

        // Đồng bộ trạng thái nút ngay khi khởi tạo xong
        RefreshSkillBarState();
    }

    /// <summary>
    /// Nạp tự động sprite icon cho Kỹ năng Thường và Kỹ năng Tối thượng từ đường dẫn asset trong Editor
    /// hoặc đọc trực tiếp từ tệp đĩa nếu chưa có sẵn.
    /// </summary>
    private void LoadSkillIconSprites()
    {
#if UNITY_EDITOR
        // Trong Unity Editor ưu tiên nạp trực tiếp qua AssetDatabase
        if (normalSkillIconSprite == null)
            normalSkillIconSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Skills/Skill_Normal_Slash.png");
        if (ultimateSkillIconSprite == null)
            ultimateSkillIconSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Skills/Skill_Ultimate_Cleave.png");
#endif
        // Fallback đọc ảnh từ đĩa nếu vẫn chưa có sprite
        if (normalSkillIconSprite == null)
            normalSkillIconSprite = LoadSpriteFromFile("Assets/Art/Skills/Skill_Normal_Slash.png");
        if (ultimateSkillIconSprite == null)
            ultimateSkillIconSprite = LoadSpriteFromFile("Assets/Art/Skills/Skill_Ultimate_Cleave.png");
    }

    /// <summary>
    /// Đọc tệp ảnh PNG/JPG từ ổ đĩa theo đường dẫn và chuyển đổi thành <see cref="Sprite"/> runtime.
    /// </summary>
    /// <param name="path">Đường dẫn tệp ảnh trên ổ đĩa.</param>
    /// <returns>Đối tượng <see cref="Sprite"/> vừa tạo, hoặc <c>null</c> nếu tệp không tồn tại hoặc lỗi đọc.</returns>
    private static Sprite LoadSpriteFromFile(string path)
    {
        if (!System.IO.File.Exists(path)) return null;
        try
        {
            // Đọc mảng byte ảnh và giải mã vào Texture2D tạm thời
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
    /// Gỡ bỏ toàn bộ sự kiện đã đăng ký với <see cref="playerEntity"/> khi đối tượng bị hủy để tránh rò rỉ bộ nhớ.
    /// </summary>
    private void OnDestroy()
    {
        if (playerEntity != null)
        {
            playerEntity.OnEnergyChanged -= OnPlayerEnergyChanged;
            playerEntity.OnStatusChanged -= RefreshSkillBarState;
        }
    }

    /// <summary>
    /// Cập nhật hiệu ứng viền phát sáng nhấp nháy (pulse) theo thời gian thực mỗi khung hình
    /// cho các nút kỹ năng đang đủ Năng lượng và có thể kích hoạt.
    /// </summary>
    private void Update()
    {
        if (!isInitialized || playerEntity == null || combatManager == null) return;

        // Xác định khả năng tung kỹ năng và chi phí thực tế sau khi trừ giảm giá (nếu có)
        bool canAct = combatManager.CanPlayerCastCharacterSkills();
        int curEnergy = playerEntity.CurrentEnergy;
        int normCost = playerEntity.GetEffectiveSkillCost(combatManager.normalSkillBaseCost);
        int ultCost = playerEntity.GetEffectiveSkillCost(combatManager.ultimateSkillBaseCost);

        bool normalReady = canAct && curEnergy >= normCost;
        bool ultReady = canAct && curEnergy >= ultCost;

        // Thoát sớm nếu cả 2 kỹ năng đều không sẵn sàng ở khung hiện tại lẫn khung trước đó
        if (!normalReady && !ultReady && !wasNormalReady && !wasUltReady)
            return;

        // Tính độ trong suốt nhấp nháy hình sin trong khoảng [0.30, 1.00]
        float pulse = 0.65f + Mathf.Sin(Time.time * 4.5f) * 0.35f;

        // Cập nhật màu viền sáng/tối cho Kỹ năng Thường
        if (normalSkillOutline != null && (normalReady || wasNormalReady))
        {
            normalSkillOutline.effectColor = normalReady
                ? new Color(0.35f, 0.85f, 1f, pulse)
                : new Color(0.22f, 0.35f, 0.52f, 0.45f);
        }

        // Cập nhật màu viền sáng/tối cho Kỹ năng Tối thượng
        if (ultimateSkillOutline != null && (ultReady || wasUltReady))
        {
            ultimateSkillOutline.effectColor = ultReady
                ? new Color(1f, 0.62f, 0.15f, pulse)
                : new Color(0.45f, 0.22f, 0.18f, 0.45f);
        }

        wasNormalReady = normalReady;
        wasUltReady = ultReady;
    }

    /// <summary>
    /// Hàm callback khi sự kiện <c>OnEnergyChanged</c> của Hiệp Sĩ được phát ra; lập tức làm mới giao diện thanh kỹ năng.
    /// </summary>
    /// <param name="current">Lượng Năng lượng hiện tại.</param>
    /// <param name="max">Lượng Năng lượng tối đa.</param>
    private void OnPlayerEnergyChanged(int current, int max)
    {
        RefreshSkillBarState();
    }

    /// <summary>
    /// Dựng toàn bộ cây đối tượng UI cho cụm 2 nút kỹ năng (<c>SkillButtonsGroup</c>) đặt bên trong <c>DiceTray</c>,
    /// gắn sự kiện click tung chiêu và sự kiện hover hiển thị tooltip.
    /// </summary>
    /// <param name="parentCanvas">Transform của Canvas gốc chứa <c>DiceTray</c>.</param>
    private void BuildSkillBarHierarchy(Transform parentCanvas)
    {
        // Dọn dẹp root cũ nếu có
        Transform oldRoot = parentCanvas.Find("CharacterSkillBarRoot");
        if (oldRoot != null) Destroy(oldRoot.gameObject);

        // Đặt 2 ô kỹ năng trực tiếp bên trong DiceTray dưới nhãn DiceTrayLabel
        Transform diceTrayTr = parentCanvas.Find("DiceTray");
        Transform containerParent = diceTrayTr != null ? diceTrayTr : parentCanvas;

        // Xóa nhóm nút kỹ năng cũ để tránh trùng lặp khi khởi tạo lại
        Transform existingGroup = containerParent.Find("SkillButtonsGroup");
        if (existingGroup != null) Destroy(existingGroup.gameObject);

        GameObject skillGroup = new GameObject("SkillButtonsGroup", typeof(RectTransform));
        skillGroup.transform.SetParent(containerParent, false);
        RectTransform groupRt = skillGroup.GetComponent<RectTransform>();
        groupRt.anchorMin = new Vector2(0f, 1f);
        groupRt.anchorMax = new Vector2(0f, 1f);
        groupRt.pivot = new Vector2(0f, 1f);
        groupRt.anchoredPosition = new Vector2(40f, -54f);
        groupRt.sizeDelta = new Vector2(400f, 142f);

        // 1. Nút Kỹ năng Thường (Normal Skill)
        normalSkillBtn = CreateSkillButtonWidget(
            skillGroup.transform,
            "NormalSkillButton",
            new Vector2(0f, 0f),
            new Vector2(195f, 142f),
            new Color(0.10f, 0.16f, 0.28f, 0.95f),
            new Color(0.35f, 0.78f, 1f, 0.9f),
            normalSkillIconSprite,
            out normalSkillTitleText,
            out normalSkillIconImg,
            out normalSkillDescText,
            out normalSkillOutline);

        normalSkillBtn.onClick.AddListener(() =>
        {
            if (combatManager != null) combatManager.TryCastNormalSkill();
        });

        AddSkillHoverTooltip(normalSkillBtn.gameObject, isUltimate: false);

        // 2. Nút Kỹ năng Tối thượng (Ultimate Skill)
        ultimateSkillBtn = CreateSkillButtonWidget(
            skillGroup.transform,
            "UltimateSkillButton",
            new Vector2(205f, 0f),
            new Vector2(195f, 142f),
            new Color(0.28f, 0.12f, 0.10f, 0.95f),
            new Color(1f, 0.58f, 0.18f, 0.92f),
            ultimateSkillIconSprite,
            out ultimateSkillTitleText,
            out ultimateSkillIconImg,
            out ultimateSkillDescText,
            out ultimateSkillOutline);

        ultimateSkillBtn.onClick.AddListener(() =>
        {
            if (combatManager != null) combatManager.TryCastUltimateSkill();
        });

        AddSkillHoverTooltip(ultimateSkillBtn.gameObject, isUltimate: true);
    }

    /// <summary>
    /// Tạo một widget nút kỹ năng hoàn chỉnh gồm khung nền, viền <see cref="Outline"/>,
    /// nhãn tiêu đề ở trên, icon tuyệt chiêu ở giữa và nhãn mô tả ở dưới.
    /// </summary>
    /// <param name="parent">Transform cha chứa nút kỹ năng.</param>
    /// <param name="name">Tên GameObject của nút.</param>
    /// <param name="anchoredPos">Vị trí neo trong container.</param>
    /// <param name="size">Kích thước rộng x cao của nút.</param>
    /// <param name="bgColor">Màu nền nút.</param>
    /// <param name="outlineColor">Màu viền ban đầu của nút.</param>
    /// <param name="iconSprite">Sprite biểu tượng kỹ năng hiển thị ở giữa.</param>
    /// <param name="titleTmp">Trả ra thành phần chữ tiêu đề kỹ năng.</param>
    /// <param name="iconImg">Trả ra thành phần ảnh icon kỹ năng.</param>
    /// <param name="descTmp">Trả ra thành phần chữ mô tả hiệu ứng kỹ năng.</param>
    /// <param name="outlineComp">Trả ra thành phần viền <see cref="Outline"/> để tạo hiệu ứng nhấp nháy.</param>
    /// <returns>Thành phần <see cref="Button"/> của nút kỹ năng vừa khởi tạo.</returns>
    private Button CreateSkillButtonWidget(
        Transform parent,
        string name,
        Vector2 anchoredPos,
        Vector2 size,
        Color bgColor,
        Color outlineColor,
        Sprite iconSprite,
        out TextMeshProUGUI titleTmp,
        out Image iconImg,
        out TextMeshProUGUI descTmp,
        out Outline outlineComp)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        img.color = bgColor;

        outlineComp = go.GetComponent<Outline>();
        outlineComp.effectColor = outlineColor;
        outlineComp.effectDistance = new Vector2(1.6f, -1.6f);

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;

        // 1. Tiêu đề kỹ năng + Cost ở phía trên
        GameObject titleGo = new GameObject("TitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGo.transform.SetParent(go.transform, false);
        RectTransform titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 1f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -5f);
        titleRt.sizeDelta = new Vector2(-10f, 34f);

        titleTmp = titleGo.GetComponent<TextMeshProUGUI>();
        titleTmp.fontSize = 12f;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = Color.white;
        titleTmp.raycastTarget = false;

        // 2. Icon hình ảnh tuyệt chiêu ở giữa
        GameObject iconGo = new GameObject("SkillIcon", typeof(RectTransform), typeof(Image), typeof(Outline));
        iconGo.transform.SetParent(go.transform, false);
        RectTransform iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.5f, 0.5f);
        iconRt.anchorMax = new Vector2(0.5f, 0.5f);
        iconRt.pivot = new Vector2(0.5f, 0.5f);
        iconRt.anchoredPosition = new Vector2(0f, -2f);
        iconRt.sizeDelta = new Vector2(56f, 56f);

        iconImg = iconGo.GetComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        Outline iconOl = iconGo.GetComponent<Outline>();
        iconOl.effectColor = new Color(0.1f, 0.12f, 0.18f, 0.95f);
        iconOl.effectDistance = new Vector2(1.2f, -1.2f);

        // 3. Mô tả sát thương / hiệu ứng ở phía dưới
        GameObject descGo = new GameObject("DescText", typeof(RectTransform), typeof(TextMeshProUGUI));
        descGo.transform.SetParent(go.transform, false);
        RectTransform descRt = descGo.GetComponent<RectTransform>();
        descRt.anchorMin = new Vector2(0f, 0f);
        descRt.anchorMax = new Vector2(1f, 0f);
        descRt.pivot = new Vector2(0.5f, 0f);
        descRt.anchoredPosition = new Vector2(0f, 5f);
        descRt.sizeDelta = new Vector2(-10f, 32f);

        descTmp = descGo.GetComponent<TextMeshProUGUI>();
        descTmp.fontSize = 11f;
        descTmp.alignment = TextAlignmentOptions.Center;
        descTmp.color = new Color(0.9f, 0.93f, 0.98f, 1f);
        descTmp.raycastTarget = false;

        return btn;
    }

    /// <summary>
    /// Gắn bộ lắng nghe sự kiện di chuột (<see cref="EventTrigger"/>) lên nút kỹ năng
    /// để hiển thị mô tả chi tiết lên banner tooltip khi trỏ chuột vào và ẩn khi rời chuột ra.
    /// </summary>
    /// <param name="buttonObj">GameObject của nút kỹ năng.</param>
    /// <param name="isUltimate"><c>true</c> nếu là Kỹ năng Tối thượng, <c>false</c> nếu là Kỹ năng Thường.</param>
    private void AddSkillHoverTooltip(GameObject buttonObj, bool isUltimate)
    {
        EventTrigger trigger = buttonObj.GetComponent<EventTrigger>();
        if (trigger == null) trigger = buttonObj.AddComponent<EventTrigger>();

        // Khi con trỏ đi vào nút: hiển thị mô tả cấp độ, chi phí NL và sát thương/hiệu ứng
        EventTrigger.Entry enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enterEntry.callback.AddListener((_) =>
        {
            if (combatManager == null || playerEntity == null) return;
            if (isUltimate)
            {
                int cost = playerEntity.GetEffectiveSkillCost(combatManager.ultimateSkillBaseCost);
                int lvl = GameManager.Instance != null ? GameManager.Instance.ultimateSkillLevel : 1;
                combatManager.ShowCustomBannerTooltip(
                    $"<b>KỸ NĂNG TỐI THƯỢNG (Lv.{lvl})</b> [{cost} NL]: Gây <b>{combatManager.ultimateSkillDamage} Sát thương</b> lớn và áp <b>+{combatManager.ultimateSkillBurnStacks} tầng Thiêu đốt</b> lên đối thủ.");
            }
            else
            {
                int cost = playerEntity.GetEffectiveSkillCost(combatManager.normalSkillBaseCost);
                int lvl = GameManager.Instance != null ? GameManager.Instance.normalSkillLevel : 1;
                combatManager.ShowCustomBannerTooltip(
                    $"<b>KỸ NĂNG THƯỜNG (Lv.{lvl})</b> [{cost} NL]: Tiêu hao {cost} Năng lượng để gây ngay <b>{combatManager.normalSkillDamage} Sát thương</b> lên đối thủ.");
            }
        });
        trigger.triggers.Add(enterEntry);

        // Khi con trỏ rời khỏi nút: ẩn thanh tooltip
        EventTrigger.Entry exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exitEntry.callback.AddListener((_) =>
        {
            if (combatManager != null) combatManager.HideTooltip();
        });
        trigger.triggers.Add(exitEntry);
    }

    /// <summary>
    /// Làm mới toàn bộ trạng thái hiển thị của cả 2 nút kỹ năng: khả năng bấm (<c>interactable</c>),
    /// cấp độ, chi phí Năng lượng (kèm thẻ giảm giá nếu có), mô tả sát thương và độ sáng của icon.
    /// </summary>
    public void RefreshSkillBarState()
    {
        if (!isInitialized) return;

        // Đọc Năng lượng hiện tại và mức giảm chi phí kỹ năng kế tiếp (nếu có)
        int curEnergy = playerEntity != null ? playerEntity.CurrentEnergy : 0;
        int discount = playerEntity != null ? playerEntity.NextSkillCostReduction : 0;

        if (combatManager == null) return;

        // Tính chi phí Năng lượng thực tế cho từng kỹ năng
        int normalCost = playerEntity != null
            ? playerEntity.GetEffectiveSkillCost(combatManager.normalSkillBaseCost)
            : combatManager.normalSkillBaseCost;
        int ultCost = playerEntity != null
            ? playerEntity.GetEffectiveSkillCost(combatManager.ultimateSkillBaseCost)
            : combatManager.ultimateSkillBaseCost;

        // Lấy cấp độ kỹ năng hiện tại từ GameManager (mặc định cấp 1)
        int normLvl = GameManager.Instance != null ? GameManager.Instance.normalSkillLevel : 1;
        int ultLvl = GameManager.Instance != null ? GameManager.Instance.ultimateSkillLevel : 1;

        bool canAct = combatManager.CanPlayerCastCharacterSkills();

        // Cập nhật giao diện nút Kỹ năng Thường
        if (normalSkillBtn != null)
        {
            bool canAffordNormal = canAct && curEnergy >= normalCost;
            normalSkillBtn.interactable = canAffordNormal;

            if (normalSkillTitleText != null)
            {
                string costTag = discount > 0
                    ? $"<color=#7dd3fc>[{normalCost} NL]</color> <color=#fde047>(-{discount})</color>"
                    : $"<color=#7dd3fc>[{normalCost} NL]</color>";
                normalSkillTitleText.text = $"<b>SKILL THƯỜNG Lv.{normLvl}</b>\n{costTag}";
            }

            if (normalSkillDescText != null)
            {
                normalSkillDescText.text = canAffordNormal
                    ? $"<color=#e2e8f0>Gây <b>{combatManager.normalSkillDamage} Sát thương</b></color>"
                    : $"<color=#94a3b8>(Chưa đủ {normalCost} NL)</color>";
            }

            if (normalSkillIconImg != null)
            {
                normalSkillIconImg.color = canAffordNormal ? Color.white : new Color(0.5f, 0.5f, 0.55f, 0.65f);
            }
        }

        // Cập nhật giao diện nút Kỹ năng Tối thượng
        if (ultimateSkillBtn != null)
        {
            bool canAffordUlt = canAct && curEnergy >= ultCost;
            ultimateSkillBtn.interactable = canAffordUlt;

            if (ultimateSkillTitleText != null)
            {
                string costTag = discount > 0
                    ? $"<color=#fca5a5>[{ultCost} NL]</color> <color=#fde047>(-{discount})</color>"
                    : $"<color=#fca5a5>[{ultCost} NL]</color>";
                ultimateSkillTitleText.text = $"<b>TỐI THƯỢNG Lv.{ultLvl}</b>\n{costTag}";
            }

            if (ultimateSkillDescText != null)
            {
                ultimateSkillDescText.text = canAffordUlt
                    ? $"<color=#fef08a><b>{combatManager.ultimateSkillDamage} ST</b> + <b>{combatManager.ultimateSkillBurnStacks} Cháy</b></color>"
                    : $"<color=#94a3b8>(Chưa đủ {ultCost} NL)</color>";
            }

            if (ultimateSkillIconImg != null)
            {
                ultimateSkillIconImg.color = canAffordUlt ? Color.white : new Color(0.5f, 0.5f, 0.55f, 0.65f);
            }
        }
    }
}
