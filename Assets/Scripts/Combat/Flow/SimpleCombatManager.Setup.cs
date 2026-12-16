using UnityEngine;
using UnityEngine.UI;

public partial class SimpleCombatManager
{
    /// <summary>Khi chạy trong Editor, tìm ảnh cho các mặt xúc xắc còn thiếu sprite trong Inspector.</summary>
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

    // =========================================================================
    // 2. KHỞI TẠO DỮ LIỆU MÀN CHƠI & UI ĐỘNG
    // =========================================================================

    /// <summary>Đọc ải hiện tại để đặt chỉ số cho hiệp sĩ và quái, rồi cập nhật hình ảnh tương ứng.</summary>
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

    /// <summary>Chuẩn bị vùng nhận xúc xắc trên hiệp sĩ và quái để người chơi có thể kéo thả.</summary>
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

    /// <summary>Gắn hoặc lấy DropTarget trên đối tượng, rồi chỉ định phe và bộ điều phối trận cho nó.</summary>
    private void EnsureDropTargetOnObject(GameObject targetObj, DropTarget.TargetType type)
    {
        if (targetObj == null) return;
        DropTarget dt = targetObj.GetComponent<DropTarget>();
        if (dt == null) dt = targetObj.AddComponent<DropTarget>();
        dt.targetType = type;
        dt.combatManager = this;
    }

    /// <summary>Đăng ký một lần khi vào trận: khi HP đổi, cập nhật HUD và kiểm tra thắng hoặc thua.</summary>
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

    /// <summary>Khởi tạo khay và nối mỗi ô trên màn hình với đúng chỉ số viên xúc xắc.</summary>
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

    /// <summary>Gắn thao tác cho các nút để người chơi có thể gieo lại, Undo hoặc kết thúc lượt.</summary>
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
}
