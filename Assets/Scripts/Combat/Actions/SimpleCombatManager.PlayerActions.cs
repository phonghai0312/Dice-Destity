using UnityEngine; // Thư viện lõi Unity: Color, Transform, Coroutine.
using UnityEngine.UI; // Thư viện UI của Unity (đồng bộ namespace với các tệp partial khác của SimpleCombatManager).
using System.Collections; // Cung cấp IEnumerator cho các Coroutine kỹ năng tối thượng và Re-roll.
using System.Collections.Generic; // Thư viện tập hợp tổng quát (đồng bộ namespace với phần chính của SimpleCombatManager).

/// <summary>
/// Phần partial của SimpleCombatManager chuyên xử lý toàn bộ hành động của Người chơi trong pha PlayerAction:
/// tương tác ô xúc xắc (kéo thả, click chọn, dùng nhanh), thực thi Strategy kỹ năng xúc xắc,
/// phát hoạt ảnh &amp; chữ bay phản hồi, thi triển 2 Kỹ năng nhân vật (Thường &amp; Tối thượng), Hoàn tác (Undo) và Gieo lại (Re-roll).
/// </summary>
public partial class SimpleCombatManager
{
    /// <summary>
    /// Kiểm tra xem người chơi hiện có thể tương tác (click/kéo thả) với ô xúc xắc chỉ định hay không.
    /// </summary>
    /// <param name="slotIndex">Chỉ số ô xúc xắc trên khay.</param>
    /// <returns>True nếu đang ở pha PlayerAction, không đang animation, ô hợp lệ, chưa dùng và có dữ liệu mặt.</returns>
    public bool CanInteractWithDiceSlot(int slotIndex)
    {
        if (isAnimating || combatEnded || currentPhase != CombatPhase.PlayerAction) return false;
        if (slotIndex < 0 || slotIndex >= diceSlots.Count) return false;
        if (tray.IsUsed(slotIndex)) return false;
        if (tray.FaceAt(slotIndex) == null) return false;
        return true;
    }

    /// <summary>
    /// Kiểm tra ô xúc xắc chỉ định có đang hiển thị mặt Trống (Blank / Bị khóa) hay không.
    /// </summary>
    /// <param name="slotIndex">Chỉ số ô xúc xắc cần kiểm tra.</param>
    /// <returns>True nếu mặt xúc xắc tại ô là DiceSkillKind.Blank.</returns>
    public bool IsBlankDiceSlot(int slotIndex)
    {
        if (slotIndex < 0 || tray.FaceAt(slotIndex) == null) return false;
        return tray.FaceAt(slotIndex).GetResolvedSkillKind() == DiceSkillKind.Blank;
    }

    /// <summary>
    /// Thông báo cho người chơi khi cố gắng kéo hoặc kích hoạt một mặt xúc xắc Trống (bị khóa).
    /// </summary>
    /// <param name="slotIndex">Chỉ số ô mặt trống vừa bị chặn.</param>
    public void NotifyBlankDiceBlocked(int slotIndex)
    {
        SetTooltipMessage("Mặt <b>TRỐNG (Bị khoá)</b> — Không thể dùng! Hãy chọn để <b>RE-ROLL</b> hoặc <b>END TURN</b>.");
        AudioManager.ResolveInstance().PlayButtonClick();
    }

    /// <summary>
    /// Bật/tắt vòng sáng chỉ định mục tiêu dưới chân Hiệp Sĩ hoặc Quái Vật khi người chơi đang kéo xúc xắc,
    /// đồng thời cập nhật dòng gợi ý hướng dẫn thả vào đúng bên.
    /// </summary>
    /// <param name="slotIndex">Chỉ số ô xúc xắc đang được kéo.</param>
    /// <param name="isDragging">True khi bắt đầu kéo; False khi thả chuột.</param>
    public void OnDiceDragStateChanged(int slotIndex, bool isDragging)
    {
        // Luôn ẩn cả hai vòng mục tiêu trước khi quyết định bật vòng nào
        if (playerTargetRing != null) playerTargetRing.color = new Color(0.25f, 0.85f, 1f, 0f);
        if (enemyTargetRing != null) enemyTargetRing.color = new Color(1f, 0.35f, 0.25f, 0f);

        if (!isDragging || slotIndex < 0 || tray.FaceAt(slotIndex) == null)
        {
            return;
        }

        DiceFaceData face = tray.FaceAt(slotIndex);
        if (face.TargetsEnemy())
        {
            if (enemyTargetRing != null)
            {
                enemyTargetRing.color = new Color(1f, 0.32f, 0.22f, 0.78f);
            }
            SetTooltipMessage($"Thả [{face.faceName}] vào <b>QUÁI VẬT</b> ở bên phải để tung đòn!");
        }
        else
        {
            if (playerTargetRing != null)
            {
                playerTargetRing.color = new Color(0.25f, 0.92f, 0.65f, 0.78f);
            }
            SetTooltipMessage($"Thả [{face.faceName}] vào <b>HIỆP SĨ</b> ở bên trái để kích hoạt hỗ trợ!");
        }
    }

    /// <summary>
    /// Xử lý sự kiện Click chuột trái vào ô xúc xắc: bật/tắt trạng thái chọn (dùng cho Re-roll hoặc tự kích hoạt khi End Turn),
    /// làm mới hình ảnh ô xúc xắc, hiện Tooltip và cập nhật nút điều khiển.
    /// </summary>
    /// <param name="slotIndex">Chỉ số ô xúc xắc vừa click.</param>
    private void OnDiceSlotLeftClicked(int slotIndex)
    {
        if (!CanInteractWithDiceSlot(slotIndex)) return;

        tray.ToggleSelection(slotIndex);
        RefreshDiceSlotVisuals();
        ShowDiceTooltip(slotIndex);
        UpdateControlButtonsUI();
    }

    /// <summary>
    /// Kích hoạt dùng ngay viên xúc xắc lên mục tiêu tự nhiên của nó (được gọi khi Click phải hoặc Double-Click).
    /// </summary>
    /// <param name="slotIndex">Chỉ số ô xúc xắc muốn dùng ngay.</param>
    public void UseDiceSlotImmediately(int slotIndex)
    {
        if (!CanInteractWithDiceSlot(slotIndex)) return;

        DiceFaceData face = tray.FaceAt(slotIndex);
        if (face.GetResolvedSkillKind() == DiceSkillKind.Blank)
        {
            NotifyBlankDiceBlocked(slotIndex);
            return;
        }

        // Tự động xác định mục tiêu đúng (Quái Vật cho đòn công, Hiệp Sĩ cho kỹ năng hỗ trợ)
        DropTarget.TargetType naturalTarget = face.TargetsEnemy()
            ? DropTarget.TargetType.Enemy
            : DropTarget.TargetType.Player;

        TryUseDiceFromDrag(slotIndex, naturalTarget);
    }

    /// <summary>
    /// Thử sử dụng một viên xúc xắc sau thao tác kéo thả lên một mục tiêu cụ thể.
    /// Kiểm tra mặt trống và xác thực mục tiêu thả có khớp loại kỹ năng (công hay hỗ trợ) trước khi thực thi.
    /// </summary>
    /// <param name="slotIndex">Chỉ số ô xúc xắc được thả.</param>
    /// <param name="dropTargetType">Mục tiêu mà người chơi thả vào (Player hoặc Enemy).</param>
    /// <returns>True nếu xúc xắc được kích hoạt thành công; False nếu sai mục tiêu hoặc không hợp lệ.</returns>
    public bool TryUseDiceFromDrag(int slotIndex, DropTarget.TargetType dropTargetType)
    {
        if (!CanInteractWithDiceSlot(slotIndex)) return false;
        DiceFaceData face = tray.FaceAt(slotIndex);
        if (face == null) return false;
        if (face.GetResolvedSkillKind() == DiceSkillKind.Blank)
        {
            NotifyBlankDiceBlocked(slotIndex);
            return false;
        }

        // Đối chiếu mục tiêu thực tế với mục tiêu yêu cầu của mặt xúc xắc
        DropTarget.TargetType expectedTarget = face.TargetsEnemy()
            ? DropTarget.TargetType.Enemy
            : DropTarget.TargetType.Player;
        if (dropTargetType != expectedTarget)
        {
            string hint = expectedTarget == DropTarget.TargetType.Enemy
                ? $"Mặt <b>[{face.faceName}]</b> chỉ dùng lên <b>QUÁI VẬT</b> ở bên phải!"
                : $"Mặt <b>[{face.faceName}]</b> chỉ dùng lên <b>HIỆP SĨ</b> ở bên trái!";
            SetTooltipMessage(hint);
            return false;
        }

        return TryExecuteDiceSlotInternal(slotIndex, bypassAnimatingGuard: false);
    }

    /// <summary>
    /// Hàm lõi thực thi một ô xúc xắc thông qua Strategy Pattern (IDiceAction):
    /// chụp Snapshot trước khi đánh, kiểm tra điều kiện CanExecute, chạy Execute,
    /// ghi bản ghi lệnh vào CommandManager để hỗ trợ Undo, phát hoạt ảnh + chữ bay và đánh dấu ô đã dùng.
    /// </summary>
    /// <param name="slotIndex">Chỉ số ô xúc xắc cần thực thi.</param>
    /// <param name="bypassAnimatingGuard">True khi được gọi từ chuỗi tự động kích hoạt trong End Turn (đang đặt isAnimating = true).</param>
    /// <returns>True nếu thực thi thành công.</returns>
    private bool TryExecuteDiceSlotInternal(int slotIndex, bool bypassAnimatingGuard)
    {
        if (!bypassAnimatingGuard && !CanInteractWithDiceSlot(slotIndex)) return false;
        if (bypassAnimatingGuard && (combatEnded || slotIndex < 0 || slotIndex >= diceSlots.Count || tray.IsUsed(slotIndex))) return false;
        if (playerEntity == null || enemyEntity == null) return false;

        DiceFaceData face = tray.FaceAt(slotIndex);
        if (face == null) return false;
        if (face.GetResolvedSkillKind() == DiceSkillKind.Blank)
        {
            NotifyBlankDiceBlocked(slotIndex);
            return false;
        }

        BattleEntity resolvedTarget = face.TargetsEnemy() ? enemyEntity : playerEntity;

        // Chụp Snapshot trước khi thực thi kỹ năng để phục vụ Undo
        EntityStateSnapshot playerSnapBefore = playerEntity.CaptureSnapshot();
        EntityStateSnapshot enemySnapBefore = enemyEntity.CaptureSnapshot();
        int extraConsumedSlot = -1;

        // Tra cứu Strategy tương ứng với loại mặt xúc xắc và dựng ngữ cảnh thực thi (DiceActionContext)
        IDiceAction strategy = DiceActionRegistry.GetStrategy(face);
        DiceActionContext ctx = new DiceActionContext(
            playerEntity,
            resolvedTarget,
            face,
            () => tray.TryConsumeUnusedBlockSlot(slotIndex, out extraConsumedSlot));

        if (!strategy.CanExecute(ctx, out string failReason))
        {
            if (!string.IsNullOrEmpty(failReason))
            {
                SetTooltipMessage(failReason);
            }
            return false;
        }

        // Thực thi hiệu ứng logic của kỹ năng xúc xắc
        strategy.Execute(ctx);

        // Ghi nhận vào CommandManager để hỗ trợ Undo
        if (commandManager != null)
        {
            commandManager.RecordDiceAction(new CombatCommandRecord
            {
                description = $"{face.faceName} ({face.valueV})",
                primaryDiceSlotIndex = slotIndex,
                extraConsumedSlotIndex = extraConsumedSlot,
                playerBefore = playerSnapBefore,
                enemyBefore = enemySnapBefore
            });
        }

        // Kích hoạt Hoạt ảnh Hành động Nhân vật tương ứng với từng mặt Xúc xắc!
        TriggerPlayerCharacterActionAnimation(face);
        SpawnSkillFeedbackFloatingText(face, resolvedTarget);

        // Đánh dấu viên xúc xắc đã dùng
        tray.Consume(slotIndex);
        RefreshDiceSlotVisuals();
        UpdateControlButtonsUI();

        return true;
    }

    /// <summary>
    /// Điều phối hoạt ảnh hành động và âm thanh của Hiệp Sĩ theo đúng bản chất kỹ năng xúc xắc vừa sử dụng:
    /// - Strike / HeavySlash: Lao tới chém kiếm (HeavySlash có vệt chém chữ X khổng lồ và rung màn hình)
    /// - Vampiric: Chém huyết kiếm &amp; gồng hấp thụ máu
    /// - Regenerate / Purify / Energy: Gồng tụ khí hồi máu / thanh tẩy / tụ năng lượng kèm vòng hào quang dâng lên
    /// - Block / IronWall: Dậm chân thế thủ &amp; dựng lá chắn quang học trước ngực
    /// - PoisonSting: Lao đâm mũi độc &amp; nổ độc tím trên mục tiêu
    /// - ShockStun: Giương vũ khí phóng tia sét vàng gây choáng
    /// - Ignite: Chém lửa thiêu đốt
    /// - Blank: Nghiêng người trượt đà
    /// </summary>
    /// <param name="face">Dữ liệu mặt xúc xắc vừa được kích hoạt.</param>
    private void TriggerPlayerCharacterActionAnimation(DiceFaceData face)
    {
        if (face == null || playerAnimator == null) return;
        CharacterSpriteAnimator pAnim = playerAnimator;

        // Lấy Transform hiển thị của Quái Vật làm điểm lao tới cho các đòn tấn công
        Transform enemyVisualTr = enemyPortraitImage != null
            ? enemyPortraitImage.transform
            : (enemyEntity != null ? enemyEntity.transform : null);

        AudioManager am = AudioManager.ResolveInstance();
        DiceSkillKind kind = face.GetResolvedSkillKind();
        switch (kind)
        {
            case DiceSkillKind.Strike:
                am.PlayAttack();
                pAnim.PlaySlashAttack(enemyVisualTr, isHeavySlash: false);
                break;

            case DiceSkillKind.HeavySlash:
                am.PlayAttack();
                pAnim.PlaySlashAttack(enemyVisualTr, isHeavySlash: true);
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.28f, 14f);
                break;

            case DiceSkillKind.Vampiric:
                am.PlayAttack();
                pAnim.PlayVampiricAttack(enemyVisualTr);
                break;

            case DiceSkillKind.Block:
                am.PlayShield();
                pAnim.PlayGuardBrace(isIronWall: false);
                break;

            case DiceSkillKind.IronWall:
                am.PlayShield();
                pAnim.PlayGuardBrace(isIronWall: true);
                break;

            case DiceSkillKind.Regenerate:
                am.PlayHeal();
                pAnim.PlayHealPowerUp(isPurify: false);
                break;

            case DiceSkillKind.Purify:
                am.PlayHeal();
                pAnim.PlayHealPowerUp(isPurify: true);
                break;

            case DiceSkillKind.PoisonSting:
                am.PlayPoison();
                pAnim.PlayPoisonStrike(enemyVisualTr);
                break;

            case DiceSkillKind.ShockStun:
                am.PlayLightning();
                pAnim.PlayShockStunStrike(enemyVisualTr);
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.24f, 11f);
                break;

            case DiceSkillKind.Ignite:
                am.PlayFire();
                pAnim.PlaySlashAttack(enemyVisualTr, isHeavySlash: true);
                break;

            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
            case DiceSkillKind.Overcharge:
                am.PlayHeal();
                pAnim.PlayHealPowerUp(isPurify: true);
                break;

            case DiceSkillKind.Blank:
                am.PlayButtonClick();
                pAnim.PlayMissFumble();
                break;
        }
    }

    // ─── HỆ THỐNG 2 KỸ NĂNG NHÂN VẬT (SKILL THƯỜNG & SKILL TỐI THƯỢNG) ─────────

    /// <summary>
    /// Kỹ năng Thường: Tiêu hao Năng lượng thấp (mặc định 2 Energy, có tính giảm giá Overcharge),
    /// gây sát thương tức thì lên đối thủ, ghi lịch sử Undo và phát hoạt ảnh chém kiếm.
    /// </summary>
    public void TryCastNormalSkill()
    {
        if (isAnimating || combatEnded || currentPhase != CombatPhase.PlayerAction) return;
        if (playerEntity == null || enemyEntity == null || !enemyEntity.IsAlive()) return;

        // Kiểm tra chi phí Năng lượng thực tế sau khi trừ giảm giá (nếu có)
        int cost = playerEntity.GetEffectiveSkillCost(normalSkillBaseCost);
        if (playerEntity.CurrentEnergy < cost)
        {
            SetTooltipMessage($"Không đủ Năng lượng để dùng Kỹ năng Thường! (Cần {cost} NL, hiện có {playerEntity.CurrentEnergy} NL)");
            return;
        }

        // Chụp Snapshot trước khi trừ Năng lượng và gây sát thương để hỗ trợ Undo
        EntityStateSnapshot playerSnapBefore = playerEntity.CaptureSnapshot();
        EntityStateSnapshot enemySnapBefore = enemyEntity.CaptureSnapshot();

        if (!playerEntity.TrySpendEnergyForSkill(normalSkillBaseCost)) return;

        int finalDmg = playerEntity.CalculateOutgoingDamage(normalSkillDamage);
        enemyEntity.TakeDamage(finalDmg);
        AudioManager.ResolveInstance().PlayAttack();

        // Lưu hành động vào CommandManager (slotIndex = -1 vì không tiêu thụ viên xúc xắc nào)
        if (commandManager != null)
        {
            commandManager.RecordDiceAction(new CombatCommandRecord
            {
                description = $"Skill Thường (-{cost} NL, {finalDmg} Sát thương)",
                primaryDiceSlotIndex = -1,
                extraConsumedSlotIndex = -1,
                playerBefore = playerSnapBefore,
                enemyBefore = enemySnapBefore
            });
        }

        if (playerAnimator != null)
        {
            Transform enemyVisualTr = enemyPortraitImage != null ? enemyPortraitImage.transform : enemyEntity.transform;
            playerAnimator.PlaySlashAttack(enemyVisualTr, isHeavySlash: false);
        }

        SpawnCustomFloatingText(playerEntity.transform, $"SKILL THƯỜNG! (-{cost} NL)", new Color(0.45f, 0.88f, 1f));
        UpdateControlButtonsUI();
    }

    /// <summary>
    /// Kỹ năng Tối thượng (Ultimate): Tiêu hao Năng lượng lớn (mặc định 6 Energy),
    /// khởi chạy chuỗi hoạt ảnh Lướt Sấm Sét (CastUltimateSkillSequence) gây sát thương lớn và áp Thiêu đốt lên đối thủ.
    /// </summary>
    public void TryCastUltimateSkill()
    {
        if (isAnimating || combatEnded || currentPhase != CombatPhase.PlayerAction) return;
        if (playerEntity == null || enemyEntity == null || !enemyEntity.IsAlive()) return;

        int cost = playerEntity.GetEffectiveSkillCost(ultimateSkillBaseCost);
        if (playerEntity.CurrentEnergy < cost)
        {
            SetTooltipMessage($"Không đủ Năng lượng để tung Kỹ năng Tối thượng! (Cần {cost} NL, hiện có {playerEntity.CurrentEnergy} NL)");
            return;
        }

        // Chụp Snapshot trước khi trừ Năng lượng để có thể hoàn tác sau khi kết thúc chuỗi hoạt ảnh
        EntityStateSnapshot playerSnapBefore = playerEntity.CaptureSnapshot();
        EntityStateSnapshot enemySnapBefore = enemyEntity.CaptureSnapshot();

        if (!playerEntity.TrySpendEnergyForSkill(ultimateSkillBaseCost)) return;

        StartCoroutine(CastUltimateSkillSequence(cost, playerSnapBefore, enemySnapBefore));
    }

    /// <summary>
    /// Coroutine điều phối chuỗi hoạt ảnh, âm thanh và thời điểm va chạm cho Kỹ năng Tối thượng:
    /// khóa input, phát âm thanh Ultimate, chạy PlayUltimateThunderDash và áp dụng sát thương + Thiêu đốt
    /// đúng thời điểm callback va chạm (kèm cơ chế bảo vệ đảm bảo sát thương luôn được áp dụng đúng 1 lần).
    /// </summary>
    /// <param name="cost">Lượng Năng lượng thực tế đã tiêu hao.</param>
    /// <param name="playerSnapBefore">Snapshot trạng thái Hiệp Sĩ trước khi tung chiêu.</param>
    /// <param name="enemySnapBefore">Snapshot trạng thái Quái Vật trước khi tung chiêu.</param>
    /// <returns>IEnumerator cho Unity Coroutine.</returns>
    private IEnumerator CastUltimateSkillSequence(
        int cost,
        EntityStateSnapshot playerSnapBefore,
        EntityStateSnapshot enemySnapBefore)
    {
        isAnimating = true;
        UpdateControlButtonsUI();

        float ultAudioDuration = AudioManager.ResolveInstance().PlayUltimateSkill();
        SpawnCustomFloatingText(playerEntity.transform, $"⚡ TỐI THƯỢNG! (-{cost} NL)", new Color(1f, 0.86f, 0.16f));

        CharacterSpriteAnimator pAnim = playerAnimator;
        Transform enemyVisualTr = enemyPortraitImage != null
            ? enemyPortraitImage.transform
            : enemyEntity.transform;

        // Cờ chống gọi trùng callback va chạm và delegate áp dụng sát thương + Thiêu đốt + ghi Undo
        bool impactResolved = false;
        System.Action applyUltimateImpact = () =>
        {
            if (impactResolved) return;
            impactResolved = true;
            if (playerEntity == null || enemyEntity == null) return;

            int finalDmg = playerEntity.CalculateOutgoingDamage(ultimateSkillDamage);
            enemyEntity.TakeDamage(finalDmg);
            if (enemyEntity.IsAlive())
            {
                enemyEntity.AddBurn(ultimateSkillBurnStacks);
                SpawnCustomFloatingText(enemyEntity.transform, $"+{ultimateSkillBurnStacks} THIÊU ĐỐT!", new Color(1f, 0.50f, 0.12f));
            }

            if (commandManager != null)
            {
                commandManager.RecordDiceAction(new CombatCommandRecord
                {
                    description = $"Skill Tối Thượng (-{cost} NL, {finalDmg} Sát thương + {ultimateSkillBurnStacks} Thiêu đốt)",
                    primaryDiceSlotIndex = -1,
                    extraConsumedSlotIndex = -1,
                    playerBefore = playerSnapBefore,
                    enemyBefore = enemySnapBefore
                });
            }

            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.40f, 19f);
            // Nếu âm thanh Ultimate ngắn (< 1.2s), bổ sung thêm hiệu ứng tiếng Sét + Lửa tại thời điểm va chạm
            if (ultAudioDuration < 1.2f)
            {
                AudioManager am = AudioManager.ResolveInstance();
                am.PlayLightning();
                am.PlayFire();
            }
        };

        // Chạy hoạt ảnh lướt sấm sét và chờ cho tới khi hoạt ảnh hoàn tất
        if (pAnim != null)
        {
            pAnim.PlayUltimateThunderDash(enemyVisualTr, ultAudioDuration, applyUltimateImpact);
            while (pAnim != null && pAnim.IsExecutingAction)
            {
                yield return null;
            }
        }

        // Bảo vệ dự phòng: nếu không có animator hoặc animator dừng sớm trước callback thì vẫn áp dụng sát thương
        if (!impactResolved)
        {
            applyUltimateImpact();
        }

        if (!combatEnded)
        {
            isAnimating = false;
            UpdateControlButtonsUI();
        }
    }

    /// <summary>
    /// Sinh chữ bay (Floating Text) thông báo tên hoặc hiệu ứng kỹ năng xúc xắc vừa kích hoạt.
    /// </summary>
    /// <param name="face">Dữ liệu mặt xúc xắc vừa sử dụng.</param>
    /// <param name="target">Thực thể mục tiêu của kỹ năng.</param>
    private void SpawnSkillFeedbackFloatingText(DiceFaceData face, BattleEntity target)
    {
        if (face == null || target == null) return;
        DiceSkillKind kind = face.GetResolvedSkillKind();

        switch (kind)
        {
            case DiceSkillKind.Strike:
                SpawnCustomFloatingText(playerEntity.transform, "CHÉM!", new Color(1f, 0.88f, 0.45f));
                break;
            case DiceSkillKind.HeavySlash:
                SpawnCustomFloatingText(playerEntity.transform, "TRỌNG KÍCH!", new Color(1f, 0.45f, 0.2f));
                break;
            case DiceSkillKind.Vampiric:
                SpawnCustomFloatingText(playerEntity.transform, "HÚT HUYẾT!", new Color(1f, 0.3f, 0.55f));
                break;
            case DiceSkillKind.Block:
                SpawnCustomFloatingText(playerEntity.transform, $"DỰNG KHIÊN +{face.valueV}", new Color(0.35f, 0.82f, 1f));
                break;
            case DiceSkillKind.IronWall:
                SpawnCustomFloatingText(playerEntity.transform, $"BẤT KHUẤT +{face.valueV}", new Color(1f, 0.85f, 0.35f));
                break;
            case DiceSkillKind.Regenerate:
                SpawnCustomFloatingText(playerEntity.transform, "HỒI PHỤC!", new Color(0.35f, 0.98f, 0.55f));
                break;
            case DiceSkillKind.Purify:
                SpawnCustomFloatingText(playerEntity.transform, "THANH TẨY!", new Color(0.55f, 0.98f, 1f));
                break;
            case DiceSkillKind.PoisonSting:
                SpawnCustomFloatingText(enemyEntity.transform, $"+{face.valueV} TRÚNG ĐỘC", new Color(0.75f, 0.38f, 1f));
                break;
            case DiceSkillKind.ShockStun:
                SpawnCustomFloatingText(enemyEntity.transform, "CHOÁNG!", new Color(1f, 0.92f, 0.25f));
                break;
            case DiceSkillKind.Ignite:
                SpawnCustomFloatingText(enemyEntity.transform, $"+{face.valueV} THIÊU ĐỐT!", new Color(1f, 0.55f, 0.15f));
                break;
            case DiceSkillKind.ManaSpark:
                SpawnCustomFloatingText(playerEntity.transform, $"+{face.valueV} NĂNG LƯỢNG!", new Color(0.38f, 0.88f, 1f));
                break;
            case DiceSkillKind.ArcaneSurge:
                SpawnCustomFloatingText(playerEntity.transform, $"+{face.valueV} NĂNG LƯỢNG & +2 GIÁP!", new Color(0.45f, 0.92f, 1f));
                break;
            case DiceSkillKind.Overcharge:
                SpawnCustomFloatingText(playerEntity.transform, $"+{face.valueV} QUÁ TẢI (-1 NL SKILL)!", new Color(0.95f, 0.78f, 0.25f));
                break;
            case DiceSkillKind.Blank:
                SpawnCustomFloatingText(playerEntity.transform, "TRƯỢT ĐÀ!", new Color(0.75f, 0.75f, 0.75f));
                break;
        }
    }

    /// <summary>
    /// Hoàn tác (Undo) hành động gần nhất trong pha PlayerAction:
    /// lấy bản ghi từ CommandManager, khôi phục Snapshot của Hiệp Sĩ &amp; Quái Vật,
    /// mở lại ô xúc xắc chính (và ô phụ nếu có) trên khay rồi làm mới toàn bộ giao diện.
    /// </summary>
    public void UndoLastDiceAction()
    {
        if (isAnimating || combatEnded || currentPhase != CombatPhase.PlayerAction) return;
        if (commandManager == null) return;

        if (commandManager.TryPopLastDiceAction(out CombatCommandRecord record))
        {
            if (playerEntity != null) playerEntity.RestoreSnapshot(record.playerBefore);
            if (enemyEntity != null) enemyEntity.RestoreSnapshot(record.enemyBefore);

            // Khôi phục lại trạng thái chưa dùng cho viên xúc xắc chính và viên phụ trợ (nếu kỹ năng có tiêu thụ thêm)
            tray.Restore(record.primaryDiceSlotIndex);
            tray.Restore(record.extraConsumedSlotIndex);

            RefreshDiceSlotVisuals();
            UpdateControlButtonsUI();

            SetTooltipMessage($"Đã hoàn tác (Undo): <b>[{record.description}]</b>");
        }
    }

    /// <summary>
    /// Coroutine thực hiện thao tác Gieo lại (Re-roll) trong pha PlayerAction:
    /// kiểm tra còn lượt Re-roll và còn ít nhất 1 viên xúc xắc chưa dùng, trừ lượt Re-roll,
    /// chạy hiệu ứng gieo lại các ô đã chọn (hoặc toàn bộ ô chưa dùng) rồi mở khóa lại thao tác.
    /// </summary>
    /// <returns>IEnumerator cho Unity Coroutine.</returns>
    private IEnumerator AnimateReroll()
    {
        if (rerollsLeft <= 0) yield break;

        if (!tray.HasUnused) yield break;

        rerollsLeft--;
        isAnimating = true;
        UpdateControlButtonsUI();

        yield return StartCoroutine(RollAllDiceCoroutine(true));

        isAnimating = false;
        UpdateControlButtonsUI();
    }
}