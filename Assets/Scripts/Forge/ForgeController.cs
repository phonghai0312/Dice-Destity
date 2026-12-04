using static ForgeCardStyle;
using static ForgeWidgets;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;
using TMPro;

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
    public static ForgeController Instance { get; private set; }

    [Header("Legacy Compatibility Fields (Editor scripts)")]
    public Transform rewardsContainer;
    public Transform currentDiceContainer;
    public Button nextStageButton;
    public DiceFaceData[] allPossibleFaces;

    public void OnNextStageClicked()
    {
        GameManager gm = GameManager.ResolveInstance();
        if (gm != null) gm.LoadStageMapScene();
        else SceneManager.LoadScene("StageMap");
    }

    [Header("Sprite Icons (Assets/Art)")]
    public Sprite diceFaceAttackSprite;
    public Sprite diceFaceShieldSprite;
    public Sprite diceFacePoisonSprite;
    public Sprite diceFaceFireSprite;
    public Sprite diceFaceEnergySprite;
    public Sprite diceFaceHealSprite;
    public Sprite diceFaceLightningSprite;
    public Sprite diceFaceBlankSprite;

    private int selectedDiceIndex = 0;       // 0=Viên 1, 1=Viên 2, 2=Viên 3
    private int selectedPoolIndexA = -1;     // Mặt thứ nhất được chọn trong Pool
    private int selectedPoolIndexB = -1;     // Mặt thứ hai được chọn trong Pool (để kết hợp)

    // UI Root references
    private GameObject forgeRootGo;
    private Canvas rootCanvas;
    private TextMeshProUGUI statusToastText;
    private Coroutine statusToastCoroutine;

    // Left Panel (Pool)
    private TextMeshProUGUI poolCountText;
    private Transform poolGridContent;
    private readonly List<GameObject> spawnedPoolCardGos = new List<GameObject>();

    // Action Bar (Kết Hợp Cường Hóa)
    private GameObject combineActionBarGo;
    private TextMeshProUGUI combineGuideText;
    private Button combineExecuteBtn;
    private TextMeshProUGUI combineExecuteBtnText;

    // Right Panel (Dice)
    private readonly List<Button> diceTabButtons = new List<Button>();
    private readonly List<TextMeshProUGUI> diceTabLabels = new List<TextMeshProUGUI>();
    private TextMeshProUGUI dieSummaryTitleText;
    private TextMeshProUGUI dieSummaryRuleText;
    private Transform dieSlotsContainer;
    private readonly List<GameObject> spawnedDieSlotGos = new List<GameObject>();

    // Skill Bar
    private GameObject skillBarGo;
    private Button upgradeNormalSkillBtn;
    private TextMeshProUGUI upgradeNormalSkillText;
    private Button upgradeUltimateSkillBtn;
    private TextMeshProUGUI upgradeUltimateSkillText;
    private TextMeshProUGUI pendingUpgradesBadgeText;

    // Confirmation Modal (Hộp thoại xác nhận Cường Hóa)
    private GameObject confirmModalGo;
    private TextMeshProUGUI confirmModalBodyText;
    private Button confirmModalYesBtn;
    private Button confirmModalNoBtn;

    public Canvas RootCanvas => rootCanvas;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        GameManager gm = GameManager.ResolveInstance();
        if (gm != null)
        {
            gm.EnsureDiceBagInitialized();
        }

        StartCoroutine(InitLayoutRoutine());
    }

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

    private IEnumerator InitLayoutRoutine()
    {
        yield return null;

        HideLegacyUIElements();
        BuildNewForgeLayout();
        RefreshAllUI();
        ShowToast("Nhấp 1 mặt trong Túi rồi nhấp Ô Xúc Xắc để Gán • Nhấp 2 mặt giống nhau để hiện nút Kết Hợp Cường Hóa.");
    }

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

        // CASE 2: Bấm lại chính mặt thứ nhất -> Bỏ chọn
        if (selectedPoolIndexA == clickedIdx)
        {
            selectedPoolIndexA = -1;
            selectedPoolIndexB = -1;
            RefreshLeftPoolUI();
            RefreshCombineActionBar();
            ShowToast("Đã hủy chọn mặt xúc xắc.");
            return;
        }

        // CASE 3: Bấm lại chính mặt thứ hai -> Bỏ chọn mặt thứ hai
        if (selectedPoolIndexB == clickedIdx)
        {
            selectedPoolIndexB = -1;
            RefreshLeftPoolUI();
            RefreshCombineActionBar();
            ShowToast($"Đã hủy chọn mặt thứ hai. Vẫn đang chọn <b>{pool[selectedPoolIndexA].faceName} Cấp {pool[selectedPoolIndexA].level}</b>.");
            return;
        }

        // CASE 4: Đã có mặt thứ nhất, bấm mặt khác -> Kiểm tra có trùng loại và cấp để kết hợp không
        DiceFaceData faceA = pool[selectedPoolIndexA];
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

    public void OnDieSlotClicked(int dieIdx, int slotIdx)
    {
        GameManager gm = GameManager.ResolveInstance();
        if (gm == null) return;

        // Nếu đã có mặt được chọn trong Pool -> Thực hiện gán!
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

        // Nếu chưa chọn mặt nào trong Pool -> Hiển thị thông tin ô
        if (dieIdx >= 0 && dieIdx < gm.playerDiceBag.Count)
        {
            DiceInstance die = gm.playerDiceBag[dieIdx];
            if (die.IsSlotLocked(slotIdx))
            {
                ShowToast("[KHÓA] Ô này đang bị khóa! Vượt thêm Ải trên Bản Đồ để mở khóa.");
            }
            else if (die.faces[slotIdx] != null && die.faces[slotIdx].skillKind != DiceSkillKind.Blank)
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
    private void OnCombineExecuteButtonClicked()
    {
        GameManager gm = GameManager.ResolveInstance();
        List<DiceFaceData> pool = gm != null ? gm.playerFacePool : null;
        if (pool == null || selectedPoolIndexA < 0 || selectedPoolIndexB < 0) return;

        DiceFaceData faceA = pool[selectedPoolIndexA];
        DiceFaceData faceB = pool[selectedPoolIndexB];
        if (faceA == null || faceB == null || !faceA.CanMergeWith(faceB))
        {
            ShowToast("[CHÚ Ý] Chỉ có thể kết hợp 2 mặt CÙNG LOẠI và CÙNG CẤP!");
            return;
        }

        DiceFaceData previewUpgraded = DiceFaceData.CreateUpgradedFace(faceA, faceB);

        // Hiển thị hộp thoại hỏi người chơi
        if (confirmModalGo != null && confirmModalBodyText != null)
        {
            confirmModalBodyText.text =
                $"<b>Bạn có muốn cường hoá mặt xúc xắc này không?</b>\n\n" +
                $"Gộp 2 mặt: <b>{faceA.faceName} Cấp {faceA.level}</b>\n" +
                $"---> Tạo thành: <b><color=#fbbf24>{previewUpgraded.faceName} Cấp {previewUpgraded.level}</color></b> (+{previewUpgraded.valueV})\n\n" +
                $"<i>(Lưu ý: Tất cả các mặt '{faceA.faceName} Cấp {faceA.level}' đang gắn trên cả 3 viên xúc xắc sẽ <b>tự động thay thế thành mặt Cấp {previewUpgraded.level}</b> mới này!)</i>";

            confirmModalGo.SetActive(true);
        }
    }

    private void OnConfirmMergeYesClicked()
    {
        GameManager gm = GameManager.ResolveInstance();
        if (gm == null) return;

        bool merged = gm.MergeFacesInPoolAndUpgradeDice(selectedPoolIndexA, selectedPoolIndexB, out DiceFaceData upgradedFace, out int autoUpgradedCount);

        if (confirmModalGo != null)
        {
            confirmModalGo.SetActive(false);
        }

        if (merged && upgradedFace != null)
        {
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
    public void HandleCardDrop(ForgeDraggableCard source, ForgeDraggableCard target)
    {
        if (source == null || target == null) return;
        GameManager gm = GameManager.ResolveInstance();
        if (gm == null) return;

        // Kéo thẻ trong Pool thả vào Ô Xúc Xắc
        if (source.location == ForgeDraggableCard.CardLocation.Pool && target.location == ForgeDraggableCard.CardLocation.DieSlot)
        {
            bool success = gm.EquipFaceFromPoolToDie(source.poolIndex, target.dieIndex, target.slotIndex, out string errorMsg);
            if (success)
            {
                source.dropSuccessful = true;
                ShowToast($"[GÁN THÀNH CÔNG] Đã gán mặt vào Ô #{target.slotIndex + 1}! Mặt trong Pool vẫn được giữ nguyên.");
                RefreshRightDiceUI();
            }
            else
            {
                ShowToast($"[KHÔNG THỂ GÁN] {errorMsg}");
            }
            return;
        }

        // Kéo thẻ trong Pool thả vào thẻ khác trong Pool để Cường Hóa
        if (source.location == ForgeDraggableCard.CardLocation.Pool && target.location == ForgeDraggableCard.CardLocation.Pool)
        {
            if (source.poolIndex != target.poolIndex)
            {
                selectedPoolIndexA = source.poolIndex;
                selectedPoolIndexB = target.poolIndex;
                RefreshLeftPoolUI();
                RefreshCombineActionBar();
                OnCombineExecuteButtonClicked();
            }
        }
    }

    public void ShowToast(string message)
    {
        if (statusToastText == null) return;
        statusToastText.text = message;

        if (statusToastCoroutine != null)
        {
            StopCoroutine(statusToastCoroutine);
        }
        statusToastCoroutine = StartCoroutine(ToastFadeRoutine());
    }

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
                return diceFaceHealSprite;
            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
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
