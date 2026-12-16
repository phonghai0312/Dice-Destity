using UnityEngine; // Thư viện lõi Unity: MonoBehaviour, GameObject, Transform, Color, Mathf.
using UnityEngine.UI; // Cung cấp các thành phần giao diện UI như Image, Button.

/// <summary>
/// Phần partial của SimpleCombatManager chuyên xử lý khởi tạo tài nguyên, nạp dữ liệu ải,
/// cấu hình vùng kéo thả (DropTarget), đăng ký/hủy sự kiện Observer cho BattleEntity,
/// thiết lập khay xúc xắc và các nút điều khiển chiến thuật.
/// </summary>
public partial class SimpleCombatManager
{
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
}
