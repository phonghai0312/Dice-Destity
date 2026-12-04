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
    private void Start()
    {
        GameManager.ResolveInstance();
        EnsureDiceSpritesLoaded();
        tmpType = System.Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro");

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

    private void LoadStageData()
    {
        GameManager gm = GameManager.ResolveInstance();
        if (gm != null)
        {
            gm.EnsureDiceBagInitialized();
            currentStage = Mathf.Max(1, gm.currentStageIndex);

            normalSkillBaseCost = GameManager.Instance.normalSkillBaseCost;
            normalSkillDamage = GameManager.Instance.GetNormalSkillDamage();
            ultimateSkillBaseCost = GameManager.Instance.ultimateSkillBaseCost;
            ultimateSkillDamage = GameManager.Instance.GetUltimateSkillDamage();
            ultimateSkillBurnStacks = GameManager.Instance.GetUltimateSkillBurnStacks();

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
            enemyEntity.maxHP = canonicalEnemyHP;
            enemyEntity.Initialize(currentEnemyData);
            enemyEntity.SetHP(canonicalEnemyHP, canonicalEnemyHP);
            if (startingShield > enemyEntity.CurrentShield)
            {
                enemyEntity.AddShield(startingShield - enemyEntity.CurrentShield);
            }
        }

        if (enemyNameLabel != null)
        {
            SetTMPText(enemyNameLabel, $"{displayEnemyName.ToUpper()} (ẢI {currentStage}/3)");
        }

        // Khởi tạo chỉ số Hiệp Sĩ (giữ lượng HP hiện tại xuyên suốt hành trình)
        if (playerEntity != null)
        {
            int maxHP = GameManager.Instance != null ? GameManager.Instance.playerMaxHP : 70;
            int curHP = GameManager.Instance != null && GameManager.Instance.playerCurrentHP > 0
                ? GameManager.Instance.playerCurrentHP
                : maxHP;

            playerEntity.maxHP = maxHP;
            playerEntity.Initialize(null);
            playerEntity.SetHP(Mathf.Clamp(curHP, 1, maxHP), maxHP);
        }

        UpdateStageProgressUI();
        AudioManager.ResolveInstance().PlayCombatBgmForStage(currentStage, gm != null ? gm.GetTotalStages() : 3);
    }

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

    private void EnsureDropTargetOnObject(GameObject targetObj, DropTarget.TargetType type)
    {
        if (targetObj == null) return;
        DropTarget dt = targetObj.GetComponent<DropTarget>();
        if (dt == null) dt = targetObj.AddComponent<DropTarget>();
        dt.targetType = type;
        dt.combatManager = this;
    }

    private void RegisterEntityEvents()
    {
        if (playerEntity != null)
        {
            playerEntity.OnHPChanged += (current, max) =>
            {
                UpdateHPBar(playerHPFill, current, max);
                UpdateHPLabel(playerHPLabel, current, max);
                RefreshEntityStatusDisplay(playerEntity, playerStatusLabel);
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.playerCurrentHP = current;
                }
                if (current <= 0 && !combatEnded)
                {
                    StartCoroutine(HandlePlayerDefeated());
                }
            };

            playerEntity.OnDamageTaken += (dmg) =>
            {
                SpawnFloatingText(playerEntity.transform, dmg, false);
                if (playerPortraitImage != null)
                {
                    CharacterSpriteAnimator pAnim = playerPortraitImage.GetComponent<CharacterSpriteAnimator>();
                    if (pAnim != null) pAnim.PlayTakeDamage();
                }
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.22f, 9f);
            };

            playerEntity.OnHealed += (healAmount) =>
            {
                SpawnCustomFloatingText(playerEntity.transform, $"+{healAmount} HP", new Color(0.25f, 0.98f, 0.5f));
            };

            playerEntity.OnShieldChanged += (shield) =>
            {
                RefreshEntityStatusDisplay(playerEntity, playerStatusLabel);
            };

            playerEntity.OnEnergyChanged += (curEnergy, maxEnergy) =>
            {
                UpdateCharacterSkillsUI();
                RefreshEntityStatusDisplay(playerEntity, playerStatusLabel);
            };

            playerEntity.OnStatusChanged += () =>
            {
                RefreshEntityStatusDisplay(playerEntity, playerStatusLabel);
                UpdateCharacterSkillsUI();
            };
        }

        if (enemyEntity != null)
        {
            enemyEntity.OnHPChanged += (current, max) =>
            {
                UpdateHPBar(enemyHPFill, current, max);
                UpdateHPLabel(enemyHPLabel, current, max);
                RefreshEntityStatusDisplay(enemyEntity, enemyStatusLabel);
                if (current <= 0 && !combatEnded)
                {
                    StartCoroutine(HandleEnemyDefeated());
                }
            };

            enemyEntity.OnDamageTaken += (dmg) =>
            {
                SpawnFloatingText(enemyEntity.transform, dmg, false);
                if (enemyPortraitImage != null)
                {
                    CharacterSpriteAnimator eAnim = enemyPortraitImage.GetComponent<CharacterSpriteAnimator>();
                    if (eAnim != null) eAnim.PlayTakeDamage();
                }
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.22f, 9f);
            };

            enemyEntity.OnHealed += (healAmount) =>
            {
                SpawnCustomFloatingText(enemyEntity.transform, $"+{healAmount} HP", new Color(0.25f, 0.98f, 0.5f));
            };

            enemyEntity.OnShieldChanged += (shield) =>
            {
                RefreshEntityStatusDisplay(enemyEntity, enemyStatusLabel);
            };

            enemyEntity.OnStatusChanged += () =>
            {
                RefreshEntityStatusDisplay(enemyEntity, enemyStatusLabel);
                UpdateEnemyIntentUI();
            };
        }
    }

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

            Image img = slotObj.GetComponent<Image>();
            slotBaseColors.Add(img != null ? img.color : Color.white);

            DraggableDice drag = slotObj.GetComponent<DraggableDice>();
            if (drag == null) drag = slotObj.AddComponent<DraggableDice>();
            drag.combatManager = this;
            drag.slotIndex = i;

            int capturedIndex = i;
            Button btn = slotObj.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnDiceSlotLeftClicked(capturedIndex));
            }
        }
    }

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

        ExecuteCurrentEnemyIntent();
        yield return new WaitForSeconds(0.62f);
    }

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

    public bool CanPlayerCastCharacterSkills()
    {
        return !isAnimating && !combatEnded && currentPhase == CombatPhase.PlayerAction;
    }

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
        else UnityEngine.SceneManagement.SceneManager.LoadScene("StageMap");
    }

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
