using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// SimpleCombatManager — Điều phối toàn bộ vòng lặp chiến đấu & Giao diện Chiến thuật theo GDD:
/// - Máy trạng thái 5 pha (RoundStart -> PlayerRoll -> PlayerAction -> EnemyExecution -> RoundEnd)
/// - Hệ thống 3 viên xúc xắc 6 mặt từ GameManager.playerDiceBag + Strategy Pattern (IDiceAction)
/// - Hệ thống Hoạt ảnh Hành động Nhân vật riêng biệt cho từng loại Xúc xắc (Chém, Trọng kích, Hút máu,
///   Gồng hồi máu, Thanh tẩy, Dựng khiên, Bất khuất, Đâm độc, Giáng sấm choáng, Gồng cuồng nộ)
/// - Bố cục tổng quát 4 Phân khu (Top Header, Battlefield Arena với HUD dưới chân nhân vật,
///   Tactical Tooltip Bar, và Khay Xúc Xắc 3 cột cân đối).
/// </summary>
public partial class SimpleCombatManager : MonoBehaviour
{
    public enum CombatPhase
    {
        RoundStart,
        PlayerRoll,
        PlayerAction,
        EnemyExecution,
        RoundEnd,
        CombatOver
    }

    [Header("Entities")]
    public BattleEntity playerEntity;
    public BattleEntity enemyEntity;

    [Header("HP Bar Fill Images")]
    public Image playerHPFill;  // anchorMax.x = currentHP/maxHP
    public Image enemyHPFill;

    [Header("HP Label Text")]
    public Component playerHPLabel;   // TMPro
    public Component enemyHPLabel;

    [Header("Enemy Label")]
    public Component enemyNameLabel;
    public Image backgroundImage;
    public Image enemyPortraitImage;
    public Image playerPortraitImage;

    [Header("Dice Slots")]
    public List<GameObject> diceSlots = new List<GameObject>();

    [Header("Buttons")]
    public Button endTurnButton;
    public Button rerollButton;
    public Button undoButton;

    [Header("Dice Face Sprites (Assets/Art)")]
    public Sprite diceFaceAttackSprite;
    public Sprite diceFaceShieldSprite;
    public Sprite diceFacePoisonSprite;
    public Sprite diceFaceFireSprite;
    public Sprite diceFaceEnergySprite;
    public Sprite diceFaceHealSprite;
    public Sprite diceFaceLightningSprite;
    public Sprite diceFaceBlankSprite;

    [Header("Character Active Skills (Normal & Ultimate)")]
    public int normalSkillBaseCost = 2;
    public int normalSkillDamage = 5;
    public int ultimateSkillBaseCost = 6;
    public int ultimateSkillDamage = 14;
    public int ultimateSkillBurnStacks = 4;

    [Header("Runtime Combat State")]
    public CombatPhase currentPhase = CombatPhase.RoundStart;
    public int currentRound = 0;

    private int rerollsLeft = 1;
    private readonly CombatDiceTray tray = new CombatDiceTray();
    private readonly List<Color> slotBaseColors = new List<Color>();

    private EnemyData currentEnemyData;
    private EnemyIntentStep currentEnemyIntent;
    private int currentStage = 1;
    private CommandManager commandManager;

    private System.Type tmpType;
    private bool isAnimating = false;
    private bool combatEnded = false;

    // Runtime UI Elements
    private Component playerStatusLabel;
    private Component enemyStatusLabel;
    private Component enemyIntentLabel;
    private Image enemyIntentBgImage;
    private Outline enemyIntentOutline;
    private Component tooltipLabel;
    private GameObject tooltipPanel;
    private Component stageProgressLabel;
    private Component trayGuideLabel;
    private Image playerTargetRing;
    private Image enemyTargetRing;

    // Character Skill & Energy Bar UI Elements
    private CharacterSkillBarUI characterSkillBarUI;
    private Component energyStatusLabel;
    private Button normalSkillButton;
    private Button ultimateSkillButton;

    /// <summary>Khi vào trận, nối các nhân vật với giao diện, nạp dữ liệu ải rồi bắt đầu hiệp đầu tiên.</summary>
    private void Start()
    {
        GameManager.ResolveInstance();// đảm báo truy cập đến tiến trình chơi
        EnsureDiceSpritesLoaded();//-> nạp hình ảnh xúc xắc
        tmpType = System.Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");//-> cập nhật chữ

        if (Camera.main != null && Camera.main.GetComponent<CameraShake>() == null)
        {
            Camera.main.gameObject.AddComponent<CameraShake>();
        }

        commandManager = FindAnyObjectByType<CommandManager>();
        if (commandManager == null)
        {
            GameObject cmdObj = new GameObject("CommandManager");
            commandManager = cmdObj.AddComponent<CommandManager>();
        }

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
            CharacterSpriteAnimator pAnim = playerPortraitImage.GetComponent<CharacterSpriteAnimator>();
            if (pAnim == null) pAnim = playerPortraitImage.gameObject.AddComponent<CharacterSpriteAnimator>();
            pAnim.RefreshOriginTransform();
        }
        if (enemyPortraitImage != null)
        {
            enemyPortraitImage.preserveAspect = true;
            CharacterSpriteAnimator eAnim = enemyPortraitImage.GetComponent<CharacterSpriteAnimator>();
            if (eAnim == null) eAnim = enemyPortraitImage.gameObject.AddComponent<CharacterSpriteAnimator>();
            eAnim.RefreshOriginTransform();
        }

        RegisterEntityEvents();
        LoadStageData();
        SetupDiceSlots();
        SetupActionButtons();

        StartCoroutine(BeginRoundCoroutine());
    }

    /// <summary>Mỗi khung hình, kiểm tra phím Z, 1 và 2 khi người chơi được phép hành động.</summary>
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
    // 5. MÁY TRẠNG THÁI 5 PHA (5-PHASE TURN STATE MACHINE)
    // =========================================================================

    /// <summary>Mở hiệp mới, chọn chiêu báo trước của quái rồi chờ gieo xong mới cho người chơi hành động. Nếu hiệp sĩ bị choáng, chuyển sang lượt quái.</summary>
    private IEnumerator BeginRoundCoroutine()
    {
        if (combatEnded) yield break;

        isAnimating = true;
        currentPhase = CombatPhase.RoundStart;
        currentRound++;

        if (playerEntity != null) playerEntity.ResetShieldForNewTurn();
        if (enemyEntity != null) enemyEntity.ResetShieldForNewTurn();

        if (commandManager != null) commandManager.ClearHistory();
        rerollsLeft = GameManager.Instance != null ? Mathf.Max(1, GameManager.Instance.maxRerollsPerTurn) : 1;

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

    /// <summary>Cho các ô cần gieo chạy hiệu ứng, lấy kết quả từ bộ xúc xắc của người chơi rồi hiển thị mặt vừa ra.</summary>
    private IEnumerator RollAllDiceCoroutine(bool onlySelectedOrUnused)
    {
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
            yield return new WaitForSeconds(0.05f);
        }

        foreach (int i in indicesToRoll)
        {
            if (i >= 0 && i < diceSlots.Count && diceSlots[i] != null)
            {
                diceSlots[i].transform.localRotation = Quaternion.identity;
            }
        }

        GameManager gm = GameManager.ResolveInstance();
        List<DiceInstance> bag = gm != null && gm.playerDiceBag != null && gm.playerDiceBag.Count > 0
            ? gm.playerDiceBag
            : DiceCatalog.CreateStarterDiceBag();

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

    /// <summary>Khi bấm kết thúc lượt, dùng lần lượt các viên đã chọn trước khi nhường lượt cho quái.</summary>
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
                        DropTarget.TargetType naturalTarget = face.TargetsEnemy()
                            ? DropTarget.TargetType.Enemy
                            : DropTarget.TargetType.Player;

                        isAnimating = false;
                        TryUseDiceFromDrag(slotIdx, naturalTarget);
                        isAnimating = true;
                        yield return new WaitForSeconds(0.45f);
                    }
                }
            }
        }

        if (combatEnded || !enemyEntity.IsAlive()) yield break;

        yield return StartCoroutine(ExecuteEnemyAndRoundEndCoroutine());
    }

    /// <summary>Đóng lịch sử Undo, cho quái hành động nếu còn tỉnh, rồi xử lý độc và thiêu đốt trước hiệp kế tiếp.</summary>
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

        if (enemyEntity.PoisonStacks > 0)
        {
            SpawnCustomFloatingText(enemyEntity.transform, $"ĐỘC -{enemyEntity.PoisonStacks}", new Color(0.68f, 0.32f, 0.95f));
        }
        if (enemyEntity.BurnStacks > 0)
        {
            SpawnCustomFloatingText(enemyEntity.transform, $"THIÊU ĐỐT -{enemyEntity.BurnStacks}", new Color(1f, 0.45f, 0.15f));
        }
        enemyEntity.ProcessRoundEndStatuses(false);

        if (combatEnded || !enemyEntity.IsAlive()) yield break;

        if (playerEntity.PoisonStacks > 0)
        {
            SpawnCustomFloatingText(playerEntity.transform, $"ĐỘC -{playerEntity.PoisonStacks}", new Color(0.68f, 0.32f, 0.95f));
        }
        if (playerEntity.BurnStacks > 0)
        {
            SpawnCustomFloatingText(playerEntity.transform, $"THIÊU ĐỐT -{playerEntity.BurnStacks}", new Color(1f, 0.45f, 0.15f));
        }
        playerEntity.ProcessRoundEndStatuses(false);

        if (combatEnded || !playerEntity.IsAlive()) yield break;

        yield return new WaitForSeconds(0.38f);

        // Chuyển sang hiệp kế tiếp
        StartCoroutine(BeginRoundCoroutine());
    }

    /// <summary>Phát hoạt ảnh tương ứng với chiêu đã dự báo và gọi xử lý tác dụng của chiêu.</summary>
    private IEnumerator PlayEnemyIntentAnimationAndExecute()
    {
        CharacterSpriteAnimator eAnim = enemyPortraitImage != null
            ? enemyPortraitImage.GetComponent<CharacterSpriteAnimator>()
            : null;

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

        EnemyIntentExecutor.Execute(currentEnemyIntent, enemyEntity, playerEntity, SpawnCustomFloatingText);
        yield return new WaitForSeconds(0.62f);
    }

    /// <summary>Cho thanh kỹ năng biết lúc nào người chơi có thể bấm dùng chiêu.</summary>
    public bool CanPlayerCastCharacterSkills()
    {
        return !isAnimating && !combatEnded && currentPhase == CombatPhase.PlayerAction;
    }

    /// <summary>Khi quái hết máu, khóa thao tác, ghi nhận kết quả ải và mở bảng chiến thắng.</summary>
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
        if (playerPortraitImage != null)
        {
            CharacterSpriteAnimator pAnim = playerPortraitImage.GetComponent<CharacterSpriteAnimator>();
            if (pAnim != null)
            {
                float waitGuard = 0f;
                while (pAnim.IsExecutingAction && waitGuard < 0.5f)
                {
                    waitGuard += Time.deltaTime;
                    yield return null;
                }
                pAnim.PlayHealPowerUp(isPurify: true);
            }
        }

        yield return new WaitForSeconds(0.75f);

        int clearedStage = currentStage;
        int remHP = playerEntity != null ? Mathf.Max(1, playerEntity.CurrentHP) : 70;
        int maxHP = playerEntity != null ? playerEntity.MaxHP : 70;
        string eName = currentEnemyData != null && !string.IsNullOrWhiteSpace(currentEnemyData.enemyName)
            ? currentEnemyData.enemyName
            : (clearedStage == 3 ? "Minotaur Boss" : (clearedStage == 2 ? "Armored Orc" : "Goblin Scout"));

        GameManager gm = GameManager.ResolveInstance();
        int unlockedSlot = -1;
        int unlockedDiceCount = gm != null ? gm.CompleteStage(clearedStage, remHP, out unlockedSlot) : 0;

        Canvas rootCanvas = FindAnyObjectByType<Canvas>();
        if (rootCanvas != null)
        {
            CombatResultModalUI modal = CombatResultModalUI.ShowOrCreate(rootCanvas.transform);
            if (modal != null)
            {
                modal.ShowVictory(clearedStage, currentRound, remHP, maxHP, eName, unlockedDiceCount, unlockedSlot);
                yield break;
            }
        }

        if (gm != null) gm.LoadStageMapScene();
        else UnityEngine.SceneManagement.SceneManager.LoadScene(GameScenes.StageMap);
    }

    /// <summary>Khi hiệp sĩ hết máu, dừng vòng đấu và hiển thị kết quả thua.</summary>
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

        Canvas rootCanvas = FindAnyObjectByType<Canvas>();
        if (rootCanvas != null)
        {
            CombatResultModalUI modal = CombatResultModalUI.ShowOrCreate(rootCanvas.transform);
            if (modal != null)
            {
                modal.ShowDefeat(currentStage, currentRound, eName);
                yield break;
            }
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.LoadMainMenu();
        }
    }
}
