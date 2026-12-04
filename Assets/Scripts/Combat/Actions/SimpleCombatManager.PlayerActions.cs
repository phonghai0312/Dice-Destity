using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public partial class SimpleCombatManager
{
    public bool CanInteractWithDiceSlot(int slotIndex)
    {
        if (isAnimating || combatEnded || currentPhase != CombatPhase.PlayerAction) return false;
        if (slotIndex < 0 || slotIndex >= diceSlots.Count) return false;
        if (tray.IsUsed(slotIndex)) return false;
        if (tray.FaceAt(slotIndex) == null) return false;
        return true;
    }

    public bool IsBlankDiceSlot(int slotIndex)
    {
        if (slotIndex < 0 || tray.FaceAt(slotIndex) == null) return false;
        return tray.FaceAt(slotIndex).GetResolvedSkillKind() == DiceSkillKind.Blank;
    }

    public void NotifyBlankDiceBlocked(int slotIndex)
    {
        if (tooltipLabel != null)
        {
            SetTMPText(tooltipLabel, "Mặt <b>TRỐNG (Bị khoá)</b> — Không thể dùng! Hãy chọn để <b>RE-ROLL</b> hoặc <b>END TURN</b>.");
        }
        AudioManager.ResolveInstance().PlayButtonClick();
    }

    /// <summary>
    /// Bật/tắt vòng sáng chỉ định mục tiêu dưới chân Hiệp Sĩ hoặc Quái Vật khi người chơi đang kéo xúc xắc.
    /// </summary>
    public void OnDiceDragStateChanged(int slotIndex, bool isDragging)
    {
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
            if (tooltipLabel != null)
            {
                SetTMPText(tooltipLabel, $"Thả [{face.faceName}] vào <b>QUÁI VẬT</b> ở bên phải để tung đòn!");
            }
        }
        else
        {
            if (playerTargetRing != null)
            {
                playerTargetRing.color = new Color(0.25f, 0.92f, 0.65f, 0.78f);
            }
            if (tooltipLabel != null)
            {
                SetTMPText(tooltipLabel, $"Thả [{face.faceName}] vào <b>HIỆP SĨ</b> ở bên trái để kích hoạt hỗ trợ!");
            }
        }
    }

    private void OnDiceSlotLeftClicked(int slotIndex)
    {
        if (!CanInteractWithDiceSlot(slotIndex)) return;

        tray.ToggleSelection(slotIndex);
        RefreshDiceSlotVisuals();
        ShowDiceTooltip(slotIndex);
        UpdateControlButtonsUI();
    }

    public void UseDiceSlotImmediately(int slotIndex)
    {
        if (!CanInteractWithDiceSlot(slotIndex)) return;

        DiceFaceData face = tray.FaceAt(slotIndex);
        if (face.GetResolvedSkillKind() == DiceSkillKind.Blank)
        {
            NotifyBlankDiceBlocked(slotIndex);
            return;
        }

        DropTarget.TargetType naturalTarget = face.TargetsEnemy()
            ? DropTarget.TargetType.Enemy
            : DropTarget.TargetType.Player;

        TryUseDiceFromDrag(slotIndex, naturalTarget);
    }

    public bool TryUseDiceFromDrag(int slotIndex, DropTarget.TargetType dropTargetType)
    {
        if (!CanInteractWithDiceSlot(slotIndex)) return false;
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

        IDiceAction strategy = DiceActionRegistry.GetStrategy(face);
        DiceActionContext ctx = new DiceActionContext(
            playerEntity,
            resolvedTarget,
            face,
            () => tray.TryConsumeUnusedBlockSlot(slotIndex, out extraConsumedSlot));

        if (!strategy.CanExecute(ctx, out string failReason))
        {
            if (tooltipLabel != null && !string.IsNullOrEmpty(failReason))
            {
                SetTMPText(tooltipLabel, failReason);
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
    /// Điều phối hoạt ảnh hành động của Hiệp Sĩ theo đúng bản chất kỹ năng xúc xắc vừa sử dụng:
    /// - Strike / HeavySlash: Lao tới chém kiếm (HeavySlash có vệt chém chữ X khổng lồ)
    /// - Vampiric: Chém huyết kiếm & gồng hấp thụ máu
    /// - Regenerate / Purify: Gồng tụ khí hồi máu / thanh tẩy kèm vòng hào quang dâng lên
    /// - Block / IronWall: Dậm chân thế thủ & dựng lá chắn quang học trước ngực
    /// - PoisonSting: Lao đâm mũi độc & nổ độc tím trên mục tiêu
    /// - ShockStun: Giương vũ khí phóng tia sét vàng gây choáng
    /// - Blank: Nghiêng người trượt đà
    /// </summary>
    private void TriggerPlayerCharacterActionAnimation(DiceFaceData face)
    {
        if (face == null || playerPortraitImage == null) return;

        CharacterSpriteAnimator pAnim = playerPortraitImage.GetComponent<CharacterSpriteAnimator>();
        if (pAnim == null) return;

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
    /// Kỹ năng Thường: Tiêu hao Năng lượng thấp (mặc định 2 Energy), gây 1 lượng đơn vị sát thương lên đối thủ.
    /// </summary>
    public void TryCastNormalSkill()
    {
        if (isAnimating || combatEnded || currentPhase != CombatPhase.PlayerAction) return;
        if (playerEntity == null || enemyEntity == null || !enemyEntity.IsAlive()) return;

        int cost = playerEntity.GetEffectiveSkillCost(normalSkillBaseCost);
        if (playerEntity.CurrentEnergy < cost)
        {
            if (tooltipLabel != null)
            {
                SetTMPText(tooltipLabel, $"Không đủ Năng lượng để dùng Kỹ năng Thường! (Cần {cost} NL, hiện có {playerEntity.CurrentEnergy} NL)");
            }
            return;
        }

        EntityStateSnapshot playerSnapBefore = playerEntity.CaptureSnapshot();
        EntityStateSnapshot enemySnapBefore = enemyEntity.CaptureSnapshot();

        if (!playerEntity.TrySpendEnergyForSkill(normalSkillBaseCost)) return;

        int finalDmg = playerEntity.CalculateOutgoingDamage(normalSkillDamage);
        enemyEntity.TakeDamage(finalDmg);
        AudioManager.ResolveInstance().PlayAttack();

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

        if (playerPortraitImage != null)
        {
            CharacterSpriteAnimator pAnim = playerPortraitImage.GetComponent<CharacterSpriteAnimator>();
            Transform enemyVisualTr = enemyPortraitImage != null ? enemyPortraitImage.transform : enemyEntity.transform;
            if (pAnim != null) pAnim.PlaySlashAttack(enemyVisualTr, isHeavySlash: false);
        }

        SpawnCustomFloatingText(playerEntity.transform, $"SKILL THƯỜNG! (-{cost} NL)", new Color(0.45f, 0.88f, 1f));
        UpdateControlButtonsUI();
    }

    /// <summary>
    /// Kỹ năng Tối thượng (Ultimate): Tiêu hao Năng lượng lớn (mặc định 6 Energy),
    /// gây 1 lượng sát thương lớn và áp hiệu ứng Thiêu đốt (Burn) lên đối thủ.
    /// </summary>
    public void TryCastUltimateSkill()
    {
        if (isAnimating || combatEnded || currentPhase != CombatPhase.PlayerAction) return;
        if (playerEntity == null || enemyEntity == null || !enemyEntity.IsAlive()) return;

        int cost = playerEntity.GetEffectiveSkillCost(ultimateSkillBaseCost);
        if (playerEntity.CurrentEnergy < cost)
        {
            if (tooltipLabel != null)
            {
                SetTMPText(tooltipLabel, $"Không đủ Năng lượng để tung Kỹ năng Tối thượng! (Cần {cost} NL, hiện có {playerEntity.CurrentEnergy} NL)");
            }
            return;
        }

        EntityStateSnapshot playerSnapBefore = playerEntity.CaptureSnapshot();
        EntityStateSnapshot enemySnapBefore = enemyEntity.CaptureSnapshot();

        if (!playerEntity.TrySpendEnergyForSkill(ultimateSkillBaseCost)) return;

        StartCoroutine(CastUltimateSkillSequence(cost, playerSnapBefore, enemySnapBefore));
    }

    private IEnumerator CastUltimateSkillSequence(
        int cost,
        EntityStateSnapshot playerSnapBefore,
        EntityStateSnapshot enemySnapBefore)
    {
        isAnimating = true;
        UpdateControlButtonsUI();

        float ultAudioDuration = AudioManager.ResolveInstance().PlayUltimateSkill();
        SpawnCustomFloatingText(playerEntity.transform, $"⚡ TỐI THƯỢNG! (-{cost} NL)", new Color(1f, 0.86f, 0.16f));

        CharacterSpriteAnimator pAnim = playerPortraitImage != null
            ? playerPortraitImage.GetComponent<CharacterSpriteAnimator>()
            : null;
        Transform enemyVisualTr = enemyPortraitImage != null
            ? enemyPortraitImage.transform
            : enemyEntity.transform;

        bool impactResolved = false;
        System.Action applyUltimateImpact = () =>
        {
            if (impactResolved) return;
            impactResolved = true;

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
            if (ultAudioDuration < 1.2f)
            {
                AudioManager am = AudioManager.ResolveInstance();
                am.PlayLightning();
                am.PlayFire();
            }
        };

        if (pAnim != null)
        {
            pAnim.PlayUltimateThunderDash(enemyVisualTr, ultAudioDuration, applyUltimateImpact);
            while (pAnim != null && pAnim.IsExecutingAction)
            {
                yield return null;
            }
        }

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

    public void UndoLastDiceAction()
    {
        if (isAnimating || combatEnded || currentPhase != CombatPhase.PlayerAction) return;
        if (commandManager == null) return;

        if (commandManager.TryPopLastDiceAction(out CombatCommandRecord record))
        {
            if (playerEntity != null) playerEntity.RestoreSnapshot(record.playerBefore);
            if (enemyEntity != null) enemyEntity.RestoreSnapshot(record.enemyBefore);

            tray.Restore(record.primaryDiceSlotIndex);
            tray.Restore(record.extraConsumedSlotIndex);

            RefreshDiceSlotVisuals();
            UpdateControlButtonsUI();

            if (tooltipLabel != null)
            {
                SetTMPText(tooltipLabel, $"Đã hoàn tác (Undo): <b>[{record.description}]</b>");
            }
        }
    }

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
