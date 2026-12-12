using UnityEngine; // Thư viện lõi của Unity (MonoBehaviour, GameObject, Transform, RectTransform, Color, Vector2, Debug, ...)
using UnityEngine.UI; // Thư viện hệ thống UI của Unity (Image, Button, Outline, ...)
using UnityEngine.SceneManagement; // Thư viện chuyển đổi scene fallback khi GameManager không khả dụng
using System.Collections.Generic; // Thư viện cung cấp List<T> quản lý các thẻ phần thưởng và tùy chọn mặt xúc xắc
using TMPro; // Thư viện TextMeshPro hiển thị các tiêu đề, mô tả, thông số và nhãn nút (TextMeshProUGUI)

/// <summary>
/// CombatResultModalUI — Hiển thị bảng tổng kết trận đấu (Chiến thắng Ải / Chinh phục Trùm cuối / Thất bại Permadeath)
/// - Thưởng 1 mặt xúc xắc mới (chọn 1 trong 3) khi vượt ải
/// - Tự động mở khóa 1 ô mặt trống mới trên xúc xắc
/// - Cho phép chuyển đến Lò Rèn để rèn đè hoặc quay về Bản đồ
/// </summary>
public class CombatResultModalUI : MonoBehaviour
{
    /// <summary>GameObject gốc của modal phủ toàn màn hình (chứa lớp nền tối backdrop).</summary>
    private GameObject modalRoot;
    /// <summary>RectTransform của hộp thoại chính ở giữa màn hình để thay đổi kích thước theo ngữ cảnh.</summary>
    private RectTransform dialogRt;
    /// <summary>Nhãn huy hiệu nhỏ trên đỉnh hộp thoại (ví dụ: Vượt qua ải / Chinh phục hầm ngục / Permadeath).</summary>
    private TextMeshProUGUI badgeTitleText;
    /// <summary>Tiêu đề lớn nổi bật thể hiện kết quả trận đấu.</summary>
    private TextMeshProUGUI mainHeaderText;
    /// <summary>Đoạn mô tả phụ giải thích kết quả hoặc hướng dẫn chọn phần thưởng.</summary>
    private TextMeshProUGUI subDescText;
    /// <summary>Văn bản thông báo số viên xúc xắc vừa mở khóa thêm ô mặt mới.</summary>
    private TextMeshProUGUI unlockBannerText;
    /// <summary>Khung banner xanh thông báo mở khóa ô mặt mới (ẩn khi thắng trùm cuối hoặc thất bại).</summary>
    private GameObject unlockBannerGo;
    /// <summary>Container chứa 3 thẻ chọn mặt xúc xắc phần thưởng.</summary>
    private GameObject rewardCardsContainer;
    /// <summary>Văn bản hiển thị thống kê máu còn lại, số hiệp, cấp kỹ năng hoặc mẹo chiến thuật.</summary>
    private TextMeshProUGUI statsBoxText;
    /// <summary>Hộp khung chứa phần thống kê tổng kết trận đấu.</summary>
    private GameObject statsBoxGo;
    /// <summary>Nút hành động chính bên trái (Về Bản Đồ / Chơi lại từ đầu).</summary>
    private Button primaryActionBtn;
    /// <summary>Nhãn chữ của nút hành động chính.</summary>
    private TextMeshProUGUI primaryActionText;
    /// <summary>Nút hành động phụ bên phải (Vào Lò Rèn / Về Menu chính).</summary>
    private Button secondaryActionBtn;
    /// <summary>Nhãn chữ của nút hành động phụ.</summary>
    private TextMeshProUGUI secondaryActionText;
    /// <summary>Viền nổi bao quanh hộp thoại chính (đổi màu vàng khi thắng, đỏ khi thua).</summary>
    private Outline dialogOutline;

    /// <summary>Danh sách GameObject của các thẻ phần thưởng đã sinh ra để dễ dọn dẹp và cập nhật trạng thái chọn.</summary>
    private readonly List<GameObject> spawnedRewardCardGos = new List<GameObject>();
    /// <summary>Danh sách tối đa 3 dữ liệu mặt xúc xắc được quay ngẫu nhiên làm phần thưởng vượt ải.</summary>
    private readonly List<DiceFaceData> rolledRewardOptions = new List<DiceFaceData>();
    /// <summary>Cờ xác nhận người chơi đã chọn một thẻ phần thưởng hay chưa.</summary>
    private bool hasPickedReward = false;
    /// <summary>Chỉ số (0..2) của thẻ phần thưởng đang được chọn (-1 nếu chưa chọn).</summary>
    private int selectedRewardIdx = -1;
    /// <summary>Cờ khóa tránh việc cộng mặt xúc xắc phần thưởng vào túi nhiều lần khi bấm chuyển scene.</summary>
    private bool rewardFinalized = false;

    /// <summary>
    /// Tìm một <see cref="CombatResultModalUI"/> đã có trên <paramref name="parentCanvas"/>,
    /// hoặc tạo mới hoàn chỉnh toàn bộ hệ thống phân cấp UI nếu chưa tồn tại.
    /// </summary>
    /// <param name="parentCanvas">Transform của Canvas gốc chứa modal tổng kết.</param>
    /// <returns>Instance <see cref="CombatResultModalUI"/> sẵn sàng sử dụng, hoặc <c>null</c> nếu <paramref name="parentCanvas"/> là null.</returns>
    public static CombatResultModalUI ShowOrCreate(Transform parentCanvas)
    {
        if (parentCanvas == null) return null;

        // Tái sử dụng modal nếu đã từng được khởi tạo trước đó trong Canvas
        CombatResultModalUI existing = parentCanvas.GetComponentInChildren<CombatResultModalUI>(true);
        if (existing != null)
        {
            return existing;
        }

        // Tạo GameObject phủ toàn màn hình (stretch) và đưa lên lớp hiển thị trên cùng
        GameObject go = new GameObject("CombatResultModalUI", typeof(RectTransform));
        go.transform.SetParent(parentCanvas, false);
        go.transform.SetAsLastSibling();

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        CombatResultModalUI ui = go.AddComponent<CombatResultModalUI>();
        ui.BuildModalHierarchy();
        return ui;
    }

    /// <summary>
    /// Khởi tạo toàn bộ cấu trúc phân cấp UI cho hộp thoại tổng kết trận đấu:
    /// lớp phủ tối, khung hộp thoại, huy hiệu đỉnh, tiêu đề, mô tả, banner mở khóa,
    /// container 3 thẻ thưởng, hộp thống kê và 2 nút điều hướng.
    /// </summary>
    private void BuildModalHierarchy()
    {
        modalRoot = gameObject;

        // Lớp nền tối bán trong suốt che phủ sàn đấu phía sau
        Image backdrop = modalRoot.AddComponent<Image>();
        backdrop.color = new Color(0.02f, 0.02f, 0.05f, 0.88f);

        // Hộp thoại chính đặt chính giữa màn hình
        GameObject dialog = new GameObject("ResultDialogBox", typeof(RectTransform), typeof(Image), typeof(Outline));
        dialog.transform.SetParent(modalRoot.transform, false);
        dialogRt = dialog.GetComponent<RectTransform>();
        dialogRt.anchorMin = new Vector2(0.5f, 0.5f);
        dialogRt.anchorMax = new Vector2(0.5f, 0.5f);
        dialogRt.sizeDelta = new Vector2(860f, 620f);
        dialogRt.anchoredPosition = Vector2.zero;

        Image dImg = dialog.GetComponent<Image>();
        dImg.color = new Color(0.08f, 0.07f, 0.13f, 0.98f);

        dialogOutline = dialog.GetComponent<Outline>();
        dialogOutline.effectColor = new Color(0.95f, 0.78f, 0.25f, 0.95f);
        dialogOutline.effectDistance = new Vector2(2.5f, -2.5f);

        // Badge trên đỉnh
        GameObject badgeGo = new GameObject("TopBadge", typeof(RectTransform), typeof(Image), typeof(Outline));
        badgeGo.transform.SetParent(dialog.transform, false);
        RectTransform bRt = badgeGo.GetComponent<RectTransform>();
        bRt.anchoredPosition = new Vector2(0f, 275f);
        bRt.sizeDelta = new Vector2(460f, 34f);
        badgeGo.GetComponent<Image>().color = new Color(0.14f, 0.12f, 0.22f, 0.96f);
        Outline bOl = badgeGo.GetComponent<Outline>();
        bOl.effectColor = new Color(0.85f, 0.68f, 0.25f, 0.8f);
        bOl.effectDistance = new Vector2(1.2f, -1.2f);

        badgeTitleText = CreateTMP(badgeGo.transform, "BadgeLabel", Vector2.zero, new Vector2(440f, 30f), 14f, new Color(1f, 0.88f, 0.45f, 1f));

        // Tiêu đề lớn
        mainHeaderText = CreateTMP(dialog.transform, "MainHeader", new Vector2(0f, 226f), new Vector2(760f, 44f), 30f, new Color(1f, 0.86f, 0.28f, 1f));
        mainHeaderText.fontStyle = FontStyles.Bold;

        // Mô tả kẻ địch bị hạ
        subDescText = CreateTMP(dialog.transform, "SubDesc", new Vector2(0f, 180f), new Vector2(740f, 40f), 15.5f, new Color(0.88f, 0.92f, 0.96f, 1f));

        // Banner thông báo mở khóa ô mặt mới
        unlockBannerGo = new GameObject("UnlockBanner", typeof(RectTransform), typeof(Image), typeof(Outline));
        unlockBannerGo.transform.SetParent(dialog.transform, false);
        RectTransform ubRt = unlockBannerGo.GetComponent<RectTransform>();
        ubRt.anchoredPosition = new Vector2(0f, 134f);
        ubRt.sizeDelta = new Vector2(760f, 36f);
        unlockBannerGo.GetComponent<Image>().color = new Color(0.12f, 0.26f, 0.18f, 0.95f);
        Outline ubOl = unlockBannerGo.GetComponent<Outline>();
        ubOl.effectColor = new Color(0.35f, 0.95f, 0.55f, 0.85f);
        ubOl.effectDistance = new Vector2(1.2f, -1.2f);
        unlockBannerText = CreateTMP(unlockBannerGo.transform, "UnlockLabel", Vector2.zero, new Vector2(740f, 32f), 14.5f, new Color(0.45f, 1f, 0.65f, 1f));
        unlockBannerText.fontStyle = FontStyles.Bold;

        // Container 3 thẻ phần thưởng (Chọn 1 trong 3)
        rewardCardsContainer = new GameObject("RewardCardsContainer", typeof(RectTransform));
        rewardCardsContainer.transform.SetParent(dialog.transform, false);
        RectTransform rcRt = rewardCardsContainer.GetComponent<RectTransform>();
        rcRt.anchoredPosition = new Vector2(0f, 2f);
        rcRt.sizeDelta = new Vector2(780f, 200f);

        // Hộp thống kê chiến trận (dùng khi Đánh bại hoặc Thất bại)
        statsBoxGo = new GameObject("StatsSummaryBox", typeof(RectTransform), typeof(Image), typeof(Outline));
        statsBoxGo.transform.SetParent(dialog.transform, false);
        RectTransform sbRt = statsBoxGo.GetComponent<RectTransform>();
        sbRt.anchoredPosition = new Vector2(0f, -145f);
        sbRt.sizeDelta = new Vector2(760f, 58f);
        statsBoxGo.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.09f, 0.95f);
        Outline sbOl = statsBoxGo.GetComponent<Outline>();
        sbOl.effectColor = new Color(0.45f, 0.38f, 0.62f, 0.7f);
        sbOl.effectDistance = new Vector2(1.2f, -1.2f);
        statsBoxText = CreateTMP(statsBoxGo.transform, "StatsText", Vector2.zero, new Vector2(740f, 50f), 14f, new Color(0.92f, 0.95f, 1f, 1f));

        // Nút hành động chính (Bên trái)
        primaryActionBtn = CreateActionButton(
            dialog.transform,
            "PrimaryButton",
            new Vector2(-190f, -240f),
            new Vector2(340f, 52f),
            new Color(0.14f, 0.38f, 0.24f, 0.98f),
            new Color(0.35f, 0.92f, 0.58f, 0.95f),
            out primaryActionText);

        // Nút hành động phụ (Bên phải)
        secondaryActionBtn = CreateActionButton(
            dialog.transform,
            "SecondaryButton",
            new Vector2(190f, -240f),
            new Vector2(340f, 52f),
            new Color(0.48f, 0.28f, 0.06f, 0.98f),
            new Color(1f, 0.82f, 0.25f, 0.95f),
            out secondaryActionText);

        // Ẩn modal cho đến khi được gọi ShowVictory hoặc ShowDefeat
        modalRoot.SetActive(false);
    }

    /// <summary>
    /// Hiển thị bảng tổng kết Chiến Thắng: tự động phân nhánh giữa Chiến thắng Trùm cuối (hoàn tất toàn bộ hành trình)
    /// và Vượt ải thường (hiển thị banner mở khóa ô, sinh 3 thẻ phần thưởng để chọn và chuyển sang Bản đồ/Lò Rèn).
    /// </summary>
    /// <param name="clearedStage">Chỉ số ải vừa vượt qua (1-based).</param>
    /// <param name="totalRounds">Tổng số hiệp đã trải qua trong trận đấu.</param>
    /// <param name="remainingHP">Lượng máu còn lại của Hiệp Sĩ.</param>
    /// <param name="maxHP">Lượng máu tối đa của Hiệp Sĩ.</param>
    /// <param name="enemyName">Tên kẻ địch vừa bị tiêu diệt.</param>
    /// <param name="unlockedDiceCount">Số lượng viên xúc xắc vừa được mở khóa thêm ô mặt.</param>
    /// <param name="unlockedSlot">Chỉ số ô mặt vừa mở khóa (0-based, hoặc âm nếu không áp dụng).</param>
    public void ShowVictory(int clearedStage, int totalRounds, int remainingHP, int maxHP, string enemyName, int unlockedDiceCount, int unlockedSlot)
    {
        transform.SetAsLastSibling();
        modalRoot.SetActive(true);

        // Xác định tổng số ải để kiểm tra xem đây có phải chiến thắng Trùm cuối không
        GameManager gm = GameManager.ResolveInstance();
        int totalStages = gm != null ? gm.GetTotalStages() : 3;
        bool isFinalBossVictory = clearedStage >= totalStages;

        if (dialogOutline != null)
        {
            dialogOutline.effectColor = new Color(1f, 0.84f, 0.25f, 1f);
        }

        hasPickedReward = false;
        selectedRewardIdx = -1;

        if (isFinalBossVictory)
        {
            // Nhánh chiến thắng Trùm cuối: ẩn thẻ thưởng & banner mở khóa, hiển thị tổng kết hành trình
            if (dialogRt != null) dialogRt.sizeDelta = new Vector2(820f, 600f);
            if (unlockBannerGo != null) unlockBannerGo.SetActive(false);
            if (rewardCardsContainer != null) rewardCardsContainer.SetActive(false);
            if (statsBoxGo != null)
            {
                statsBoxGo.SetActive(true);
                RectTransform sbRt = statsBoxGo.GetComponent<RectTransform>();
                if (sbRt != null) sbRt.anchoredPosition = new Vector2(0f, -20f);
            }

            badgeTitleText.text = "CHINH PHỤC HẦM NGỤC • HOÀN TẤT HÀNH TRÌNH";
            mainHeaderText.text = "CHIẾN THẮNG HUYỀN THOẠI!";
            mainHeaderText.color = new Color(1f, 0.88f, 0.28f, 1f);
            subDescText.text = $"Hiệp Sĩ đã tiêu diệt trùm cuối <b>{enemyName}</b> và phá giải lời nguyền của toàn bộ {totalStages} Ải!";

            int normLvl = gm != null ? gm.normalSkillLevel : 1;
            int ultLvl = gm != null ? gm.ultimateSkillLevel : 1;
            statsBoxText.text =
                $"Máu Hiệp Sĩ: <b><color=#4ade80>{remainingHP} / {maxHP} HP</color></b>   •   Số hiệp chiến đấu: <b>{totalRounds} Hiệp</b>\n" +
                $"Kỹ năng Thường: <b>Lv.{normLvl}</b>   •   Kỹ năng Tối thượng: <b>Lv.{ultLvl}</b>";

            // Nút trái: Bắt đầu lượt chơi mới (New Run)
            primaryActionBtn.interactable = true;
            primaryActionBtn.onClick.RemoveAllListeners();
            primaryActionText.text = "CHƠI LẠI TỪ ĐẦU (NEW RUN)";
            primaryActionBtn.onClick.AddListener(() =>
            {
                if (gm != null) gm.StartNewRun();
                else SceneManager.LoadScene(SceneNames.CombatScene);
            });

            // Nút phải: Quay về Menu chính
            secondaryActionBtn.interactable = true;
            secondaryActionBtn.onClick.RemoveAllListeners();
            secondaryActionText.text = "VỀ MENU CHÍNH";
            secondaryActionBtn.onClick.AddListener(() =>
            {
                if (gm != null) gm.LoadMainMenu();
                else SceneManager.LoadScene(SceneNames.MainMenu);
            });
        }
        else
        {
            // Vượt ải thường (Ải 1 hoặc Ải 2)
            if (dialogRt != null) dialogRt.sizeDelta = new Vector2(860f, 620f);

            // 1. Hiển thị thông báo mở khóa ô mặt xúc xắc mới
            if (unlockBannerGo != null)
            {
                unlockBannerGo.SetActive(true);
                if (unlockedDiceCount > 0)
                {
                    string slotLabel = unlockedSlot >= 0 ? $" (Ô #{unlockedSlot + 1})" : "";
                    unlockBannerText.text = $"[MỞ KHÓA] <b>CẢ {unlockedDiceCount} VIÊN XÚC XẮC ĐỀU MỞ KHÓA +1 MẶT MỚI{slotLabel}!</b> Sẵn sàng dán mặt tại Lò Rèn!";
                }
                else
                {
                    unlockBannerText.text = "[HOÀN TẤT] Tất cả các ô trên cả 3 viên xúc xắc đều đã mở khóa hoàn toàn!";
                }
            }

            badgeTitleText.text = $"VƯỢT QUA ẢI {clearedStage} / {totalStages} • PHẦN THƯỞNG CHIẾN THẮNG";
            mainHeaderText.text = "🎉 CHIẾN THẮNG TRẬN ĐẤU!";
            mainHeaderText.color = new Color(0.35f, 0.96f, 0.62f, 1f);
            subDescText.text = $"Kẻ địch <b>{enemyName}</b> đã bị hạ! <b>Hãy chọn 1 trong 3 Mặt Xúc Xắc</b> dưới đây để thêm vào Túi dự trữ:";

            if (statsBoxGo != null)
            {
                statsBoxGo.SetActive(true);
                RectTransform sbRt = statsBoxGo.GetComponent<RectTransform>();
                if (sbRt != null) sbRt.anchoredPosition = new Vector2(0f, -145f);
                statsBoxText.text = $"Máu: <b><color=#4ade80>{remainingHP}/{maxHP}</color></b> • Hiệp: <b>{totalRounds}</b> • Mẹo: Vào <b>Lò Rèn</b> để rèn đè hoặc ghép đôi cường hóa mặt!";
            }

            // 2. Sinh 3 phần thưởng ngẫu nhiên theo bậc ải
            if (rewardCardsContainer != null)
            {
                rewardCardsContainer.SetActive(true);
                BuildRewardCardsUI(clearedStage);
            }

            // 3. Nút điều hướng: Chốt phần thưởng trước khi chuyển sang Bản đồ hoặc Lò Rèn
            primaryActionBtn.onClick.RemoveAllListeners();
            primaryActionBtn.onClick.AddListener(() =>
            {
                FinalizeRewardSelection();
                GameManager activeGm = GameManager.ResolveInstance();
                if (activeGm != null) activeGm.LoadStageMapScene();
                else SceneManager.LoadScene(SceneNames.StageMap);
            });

            secondaryActionBtn.onClick.RemoveAllListeners();
            secondaryActionBtn.onClick.AddListener(() =>
            {
                FinalizeRewardSelection();
                GameManager activeGm = GameManager.ResolveInstance();
                if (activeGm != null) activeGm.LoadForgeScene();
                else SceneManager.LoadScene(SceneNames.TheForge);
            });

            // Tự động chọn sẵn Thẻ đầu tiên (card 0) để người chơi có thể bấm Tiếp Tục ngay,
            // hoặc thoải mái bấm chọn thẻ 1, 2 để đổi bất cứ lúc nào:
            if (rolledRewardOptions != null && rolledRewardOptions.Count > 0)
            {
                OnRewardCardClicked(0);
            }
            else
            {
                primaryActionBtn.interactable = true;
                secondaryActionBtn.interactable = true;
                SetActionButtonsHighlighted(true);
            }
        }
    }

    /// <summary>
    /// Xóa các thẻ phần thưởng cũ, quay ngẫu nhiên 3 mặt xúc xắc theo cấp ải từ <see cref="DiceCatalog"/>
    /// và dựng giao diện chi tiết cho từng thẻ (độ hiếm, cấp độ, tên, chỉ số, mô tả và nút chọn).
    /// </summary>
    /// <param name="clearedStage">Chỉ số ải vừa vượt qua dùng để xác định nhóm phần thưởng phù hợp.</param>
    private void BuildRewardCardsUI(int clearedStage)
    {
        // Xóa các card cũ
        foreach (GameObject c in spawnedRewardCardGos)
        {
            if (c != null) Destroy(c);
        }
        spawnedRewardCardGos.Clear();
        rolledRewardOptions.Clear();
        selectedRewardIdx = -1;
        hasPickedReward = false;
        rewardFinalized = false;

        // Quay 3 mặt xúc xắc ngẫu nhiên từ danh mục phần thưởng theo ải
        List<DiceFaceData> options = DiceCatalog.RollStageRewardOptions(clearedStage, 3);
        if (options == null || options.Count == 0) return;
        rolledRewardOptions.AddRange(options);

        // Tọa độ X trải đều 3 thẻ từ trái sang phải
        float[] xPositions = new float[] { -255f, 0f, 255f };

        for (int i = 0; i < rolledRewardOptions.Count && i < 3; i++)
        {
            int cardIndex = i;
            DiceFaceData face = rolledRewardOptions[i];

            GameObject cardGo = new GameObject($"RewardCard_{i}", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
            cardGo.transform.SetParent(rewardCardsContainer.transform, false);
            spawnedRewardCardGos.Add(cardGo);

            RectTransform cRt = cardGo.GetComponent<RectTransform>();
            cRt.anchoredPosition = new Vector2(xPositions[i], 0f);
            cRt.sizeDelta = new Vector2(235f, 185f);

            Color rarityBorderColor = GetRarityColor(face.rarity);
            Image cImg = cardGo.GetComponent<Image>();
            cImg.color = new Color(0.11f, 0.10f, 0.18f, 0.98f);

            Outline cOl = cardGo.GetComponent<Outline>();
            cOl.effectColor = rarityBorderColor;
            cOl.effectDistance = new Vector2(2f, -2f);

            // Level & Rarity Badge
            GameObject topBadge = new GameObject("TopBadge", typeof(RectTransform), typeof(Image));
            topBadge.transform.SetParent(cardGo.transform, false);
            RectTransform tbRt = topBadge.GetComponent<RectTransform>();
            tbRt.anchoredPosition = new Vector2(0f, 72f);
            tbRt.sizeDelta = new Vector2(215f, 24f);
            Image tbImg = topBadge.GetComponent<Image>();
            tbImg.color = new Color(0.18f, 0.16f, 0.28f, 0.9f);
            tbImg.raycastTarget = false;
            string rarityName = face.rarity == DiceFaceRarity.Epic ? "SỬ THI" : (face.rarity == DiceFaceRarity.Rare ? "HIẾM" : "THƯỜNG");
            TextMeshProUGUI tbText = CreateTMP(topBadge.transform, "BadgeText", Vector2.zero, new Vector2(205f, 22f), 12f, rarityBorderColor);
            tbText.text = $"{rarityName} • CẤP {face.level}";
            tbText.fontStyle = FontStyles.Bold;

            // Face Name
            TextMeshProUGUI nameTmp = CreateTMP(cardGo.transform, "Name", new Vector2(0f, 40f), new Vector2(215f, 28f), 16f, Color.white);
            nameTmp.text = face.faceName;
            nameTmp.fontStyle = FontStyles.Bold;

            // Stat Display (e.g., +5 ST)
            string statString = GetStatDisplayString(face);
            Color statColor = GetFaceTypeColor(face.type);
            TextMeshProUGUI statTmp = CreateTMP(cardGo.transform, "Stat", new Vector2(0f, 10f), new Vector2(215f, 26f), 17f, statColor);
            statTmp.text = statString;
            statTmp.fontStyle = FontStyles.Bold;

            // Description / Tooltip
            TextMeshProUGUI descTmp = CreateTMP(cardGo.transform, "Desc", new Vector2(0f, -26f), new Vector2(215f, 36f), 12f, new Color(0.82f, 0.85f, 0.90f, 1f));
            descTmp.text = GetSkillDescription(face.GetResolvedSkillKind(), face.valueV);

            // Button label at bottom of card
            GameObject btnLabelGo = new GameObject("BtnLabel", typeof(RectTransform), typeof(Image), typeof(Button));
            btnLabelGo.transform.SetParent(cardGo.transform, false);
            RectTransform blRt = btnLabelGo.GetComponent<RectTransform>();
            blRt.anchoredPosition = new Vector2(0f, -66f);
            blRt.sizeDelta = new Vector2(200f, 28f);
            Image blImg = btnLabelGo.GetComponent<Image>();
            blImg.color = new Color(0.18f, 0.35f, 0.22f, 0.95f);
            blImg.raycastTarget = true;

            Button blBtn = btnLabelGo.GetComponent<Button>();
            blBtn.targetGraphic = blImg;
            blBtn.onClick.AddListener(() =>
            {
                OnRewardCardClicked(cardIndex);
            });

            TextMeshProUGUI blText = CreateTMP(btnLabelGo.transform, "Text", Vector2.zero, new Vector2(190f, 24f), 13f, Color.white);
            blText.text = "CHỌN MẶT NÀY";
            blText.fontStyle = FontStyles.Bold;

            // Click Handler: Hỗ trợ nhấp chọn và đổi lại thoải mái nếu chọn nhầm
            Button cardBtn = cardGo.GetComponent<Button>();
            cardBtn.targetGraphic = cImg;
            cardBtn.onClick.AddListener(() =>
            {
                OnRewardCardClicked(cardIndex);
            });
        }
    }

    /// <summary>
    /// Cho phép người chơi nhấp chọn bất kỳ thẻ nào trong 3 thẻ và có thể nhấp lại thẻ khác để đổi nếu chọn nhầm.
    /// Thẻ được chọn sẽ sáng viền vàng nổi bật, 2 thẻ còn lại vẫn tương tác được.
    /// </summary>
    /// <param name="cardIndex">Chỉ số của thẻ phần thưởng vừa được người chơi nhấp chọn.</param>
    private void OnRewardCardClicked(int cardIndex)
    {
        if (rewardFinalized) return;
        selectedRewardIdx = cardIndex;
        hasPickedReward = true;

        // Cập nhật giao diện 3 thẻ
        for (int i = 0; i < spawnedRewardCardGos.Count; i++)
        {
            GameObject cGo = spawnedRewardCardGos[i];
            if (cGo == null) continue;

            Outline cOl = cGo.GetComponent<Outline>();
            Image cImg = cGo.GetComponent<Image>();
            Transform btnLabel = cGo.transform.Find("BtnLabel");
            DiceFaceData face = (i < rolledRewardOptions.Count) ? rolledRewardOptions[i] : null;
            Color rarityBorderColor = face != null ? GetRarityColor(face.rarity) : Color.white;

            if (i == cardIndex)
            {
                // Thẻ đang được chọn: Viền vàng nổi bật, nền hổ phách, hiển thị ĐÃ CHỌN
                if (cOl != null)
                {
                    cOl.effectColor = new Color(1f, 0.88f, 0.25f, 1f);
                    cOl.effectDistance = new Vector2(3f, -3f);
                }
                if (cImg != null) cImg.color = new Color(0.18f, 0.16f, 0.08f, 1f);
                cGo.transform.localScale = new Vector3(1.04f, 1.04f, 1f);

                if (btnLabel != null)
                {
                    btnLabel.GetComponent<Image>().color = new Color(0.16f, 0.58f, 0.28f, 1f);
                    TextMeshProUGUI t = btnLabel.GetComponentInChildren<TextMeshProUGUI>();
                    if (t != null)
                    {
                        t.text = "[ ĐÃ CHỌN ] (Nhấp đổi nếu muốn)";
                        t.color = Color.white;
                    }
                }
            }
            else
            {
                // Thẻ còn lại: Vẫn giữ màu sắc chuẩn, sẵn sàng để bấm đổi nếu muốn
                if (cOl != null)
                {
                    cOl.effectColor = rarityBorderColor;
                    cOl.effectDistance = new Vector2(2f, -2f);
                }
                if (cImg != null) cImg.color = new Color(0.11f, 0.10f, 0.18f, 0.98f);
                cGo.transform.localScale = Vector3.one;

                if (btnLabel != null)
                {
                    btnLabel.GetComponent<Image>().color = new Color(0.18f, 0.24f, 0.35f, 0.95f);
                    TextMeshProUGUI t = btnLabel.GetComponentInChildren<TextMeshProUGUI>();
                    if (t != null)
                    {
                        t.text = "CHỌN MẶT NÀY";
                        t.color = new Color(0.85f, 0.92f, 1f, 1f);
                    }
                }
            }

            // ĐẢM BẢO CẢ 3 THẺ ĐỀU CÓ THỂ NHẤP TIẾP ĐỂ ĐỔI NẾU CHỌN NHẦM
            Button cBtn = cGo.GetComponent<Button>();
            if (cBtn != null) cBtn.interactable = true;
        }

        // Kích hoạt các nút hành động xác nhận
        primaryActionBtn.interactable = true;
        primaryActionText.text = "XÁC NHẬN & VỀ BẢN ĐỒ";
        secondaryActionBtn.interactable = true;
        secondaryActionText.text = "XÁC NHẬN & VÀO LÒ RÈN";
        SetActionButtonsHighlighted(true);
    }

    /// <summary>
    /// Chính thức thêm mặt xúc xắc đã chọn vào Pool dự trữ của GameManager khi người chơi bấm nút điều hướng.
    /// Đảm bảo chỉ thực thi một lần duy nhất thông qua cờ <c>rewardFinalized</c>.
    /// </summary>
    private void FinalizeRewardSelection()
    {
        if (rewardFinalized) return;
        rewardFinalized = true;

        if (hasPickedReward && rolledRewardOptions != null && rolledRewardOptions.Count > 0)
        {
            // Kiểm tra an toàn chỉ số thẻ đã chọn, fallback về 0 nếu ngoài phạm vi
            int idxToPick = (selectedRewardIdx >= 0 && selectedRewardIdx < rolledRewardOptions.Count)
                ? selectedRewardIdx
                : 0;
            DiceFaceData chosenFace = rolledRewardOptions[idxToPick];
            GameManager activeGm = GameManager.ResolveInstance();
            if (activeGm != null && chosenFace != null)
            {
                // Nhân bản dữ liệu mặt xúc xắc rồi lưu vào túi dự trữ
                activeGm.AddFaceToPool(chosenFace.Clone());
                Debug.Log($"[CombatResult] Đã xác nhận chọn mặt '{chosenFace.faceName}' Lv.{chosenFace.level} vào Pool dự trữ.");
            }
        }
    }

    /// <summary>
    /// Điều chỉnh màu nền của 2 nút hành động chính/phụ giữa trạng thái nổi bật (sẵn sàng bấm) và mờ (vô hiệu hóa).
    /// </summary>
    /// <param name="active"><c>true</c> để hiển thị màu sáng nổi bật, <c>false</c> để làm mờ.</param>
    private void SetActionButtonsHighlighted(bool active)
    {
        if (primaryActionBtn != null)
        {
            Image img = primaryActionBtn.GetComponent<Image>();
            if (img != null) img.color = active ? new Color(0.14f, 0.38f, 0.24f, 1f) : new Color(0.14f, 0.14f, 0.14f, 0.5f);
        }

        if (secondaryActionBtn != null)
        {
            Image img = secondaryActionBtn.GetComponent<Image>();
            if (img != null) img.color = active ? new Color(0.52f, 0.32f, 0.08f, 1f) : new Color(0.2f, 0.2f, 0.2f, 0.5f);
        }
    }

    /// <summary>
    /// Hiển thị bảng tổng kết Thất Bại (theo quy tắc Permadeath của dòng Roguelike),
    /// cung cấp thống kê ải dừng chân, mẹo chiến thuật và 2 tùy chọn Thử lại từ Ải 1 hoặc Về Menu chính.
    /// </summary>
    /// <param name="failedStage">Chỉ số ải mà Hiệp Sĩ bị đánh bại.</param>
    /// <param name="totalRounds">Số hiệp đã cầm cự được trong trận đấu.</param>
    /// <param name="enemyName">Tên kẻ địch đã hạ gục Hiệp Sĩ.</param>
    public void ShowDefeat(int failedStage, int totalRounds, string enemyName)
    {
        transform.SetAsLastSibling();
        modalRoot.SetActive(true);

        // Thu gọn hộp thoại, ẩn các thành phần phần thưởng và đặt hộp thống kê vào giữa
        if (dialogRt != null) dialogRt.sizeDelta = new Vector2(820f, 600f);
        if (unlockBannerGo != null) unlockBannerGo.SetActive(false);
        if (rewardCardsContainer != null) rewardCardsContainer.SetActive(false);
        if (statsBoxGo != null)
        {
            statsBoxGo.SetActive(true);
            RectTransform sbRt = statsBoxGo.GetComponent<RectTransform>();
            if (sbRt != null) sbRt.anchoredPosition = new Vector2(0f, -20f);
        }

        // Chuyển viền hộp thoại sang màu đỏ cảnh báo thất bại
        if (dialogOutline != null)
        {
            dialogOutline.effectColor = new Color(0.95f, 0.25f, 0.25f, 1f);
        }

        badgeTitleText.text = $"THẤT BẠI TẠI ẢI {failedStage} • QUY TẮC PERMADEATH";
        mainHeaderText.text = "HIỆP SĨ ĐÃ NGÃ XUỐNG";
        mainHeaderText.color = new Color(0.98f, 0.35f, 0.35f, 1f);
        subDescText.text = $"Hiệp Sĩ đã gục ngã trước <b>{enemyName}</b>. Theo luật <b>Permadeath</b> của dòng game Roguelike, hành trình này đã khép lại.";

        statsBoxText.text =
            $"📍 Dừng chân tại: <b>Ải {failedStage}/3 ({enemyName})</b>   •   ⏱ Số hiệp cầm cự: <b>{totalRounds} Hiệp</b>\n" +
            "<i>Mẹo: Tích lũy các mặt Năng lượng (NL) và Giáp ảo để tung Kỹ năng Tối thượng gây Thiêu đốt xuyên giáp!</i>";

        // Nút trái: Khởi động lại hành trình mới từ Ải 1
        primaryActionBtn.interactable = true;
        primaryActionBtn.onClick.RemoveAllListeners();
        primaryActionText.text = "THỬ LẠI TỪ ẢI 1 (NEW RUN)";
        primaryActionBtn.onClick.AddListener(() =>
        {
            GameManager gm = GameManager.ResolveInstance();
            if (gm != null) gm.StartNewRun();
            else SceneManager.LoadScene(SceneNames.CombatScene);
        });

        // Nút phải: Quay về Menu chính
        secondaryActionBtn.interactable = true;
        secondaryActionBtn.onClick.RemoveAllListeners();
        secondaryActionText.text = "VỀ MENU CHÍNH";
        secondaryActionBtn.onClick.AddListener(() =>
        {
            GameManager gm = GameManager.ResolveInstance();
            if (gm != null) gm.LoadMainMenu();
            else SceneManager.LoadScene(SceneNames.MainMenu);
        });

        SetActionButtonsHighlighted(true);
    }

    /// <summary>
    /// Lấy màu viền đại diện theo độ hiếm của mặt xúc xắc thông qua <see cref="DiceFaceVisualStyle"/>.
    /// </summary>
    /// <param name="rarity">Độ hiếm mặt xúc xắc.</param>
    /// <returns>Màu sắc tương ứng với độ hiếm.</returns>
    private static Color GetRarityColor(DiceFaceRarity rarity) => DiceFaceVisualStyle.GetRarityColor(rarity);

    /// <summary>
    /// Lấy màu chữ đại diện theo nhóm loại mặt xúc xắc thông qua <see cref="DiceFaceVisualStyle"/>.
    /// </summary>
    /// <param name="type">Loại mặt xúc xắc.</param>
    /// <returns>Màu sắc tương ứng với loại mặt.</returns>
    private static Color GetFaceTypeColor(DiceFaceType type) => DiceFaceVisualStyle.GetFaceTypeColor(type);

    /// <summary>
    /// Định dạng chuỗi hiển thị chỉ số chính của mặt xúc xắc (ví dụ: +5 ST, +4 Giáp) thông qua <see cref="DiceFaceVisualStyle"/>.
    /// </summary>
    /// <param name="face">Dữ liệu mặt xúc xắc.</param>
    /// <returns>Chuỗi chỉ số đã định dạng.</returns>
    private static string GetStatDisplayString(DiceFaceData face) => DiceFaceVisualStyle.GetStatDisplayString(face);

    /// <summary>
    /// Lấy mô tả ngắn gọn của kỹ năng mặt xúc xắc kèm giá trị hiệu lực thông qua <see cref="DiceFaceVisualStyle"/>.
    /// </summary>
    /// <param name="kind">Loại kỹ năng của mặt xúc xắc.</param>
    /// <param name="val">Giá trị hiệu lực cơ bản.</param>
    /// <returns>Chuỗi mô tả hiệu ứng kỹ năng.</returns>
    private static string GetSkillDescription(DiceSkillKind kind, int val) => DiceFaceVisualStyle.GetSkillDescription(kind, val);

    /// <summary>
    /// Hàm tiện ích tạo nhanh một đối tượng <see cref="TextMeshProUGUI"/> căn giữa với vị trí và kích thước chỉ định.
    /// </summary>
    /// <param name="parent">Transform cha.</param>
    /// <param name="name">Tên GameObject của nhãn.</param>
    /// <param name="pos">Vị trí neo (<c>anchoredPosition</c>).</param>
    /// <param name="size">Kích thước khung chữ (<c>sizeDelta</c>).</param>
    /// <param name="fontSize">Cỡ chữ.</param>
    /// <param name="color">Màu chữ.</param>
    /// <returns>Thành phần <see cref="TextMeshProUGUI"/> vừa tạo.</returns>
    private static TextMeshProUGUI CreateTMP(Transform parent, string name, Vector2 pos, Vector2 size, float fontSize, Color color)
    {
        TextMeshProUGUI tmp = UIBuilder.CreateTMP(parent, name, string.Empty, fontSize, color, TextAlignmentOptions.Center);
        RectTransform rt = tmp.rectTransform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return tmp;
    }

    /// <summary>
    /// Hàm tiện ích tạo nhanh một nút hành động có nền, viền và nhãn chữ trắng cỡ 15.5 thông qua <see cref="UIBuilder"/>.
    /// </summary>
    /// <param name="parent">Transform cha.</param>
    /// <param name="name">Tên GameObject của nút.</param>
    /// <param name="pos">Vị trí neo.</param>
    /// <param name="size">Kích thước nút.</param>
    /// <param name="bgColor">Màu nền nút.</param>
    /// <param name="outlineColor">Màu viền nút.</param>
    /// <param name="labelTmp">Trả ra nhãn chữ bên trong nút để cập nhật văn bản động.</param>
    /// <returns>Thành phần <see cref="Button"/> vừa tạo.</returns>
    private static Button CreateActionButton(
        Transform parent,
        string name,
        Vector2 pos,
        Vector2 size,
        Color bgColor,
        Color outlineColor,
        out TextMeshProUGUI labelTmp)
    {
        return UIBuilder.CreateButton(parent, name, string.Empty, pos, size, bgColor, outlineColor, Color.white, 15.5f, null, out labelTmp);
    }
}
