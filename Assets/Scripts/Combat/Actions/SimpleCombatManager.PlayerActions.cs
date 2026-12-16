using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public partial class SimpleCombatManager
{
    /// <summary>Chỉ cho dùng ô đã có mặt, chưa tiêu thụ và đang trong pha hành động của người chơi.</summary>
    public bool CanInteractWithDiceSlot(int slotIndex)
    {
        if (isAnimating || combatEnded || currentPhase != CombatPhase.PlayerAction) return false;
        if (slotIndex < 0 || slotIndex >= diceSlots.Count) return false;
        if (tray.IsUsed(slotIndex)) return false;
        if (tray.FaceAt(slotIndex) == null) return false;
        return true;
    }

    /// <summary>Kiểm tra ô đang có mặt Trống để giao diện xử lý riêng.</summary>
    public bool IsBlankDiceSlot(int slotIndex)
    {
        if (slotIndex < 0 || tray.FaceAt(slotIndex) == null) return false;
        return tray.FaceAt(slotIndex).GetResolvedSkillKind() == DiceSkillKind.Blank;
    }

    /// <summary>Khi người chơi cố dùng mặt Trống, hiện gợi ý gieo lại hoặc kết thúc lượt.</summary>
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

    /// <summary>Bấm vào một viên để chọn hoặc bỏ chọn rồi cập nhật khay và các nút.</summary>
    private void OnDiceSlotLeftClicked(int slotIndex)
    {
        if (!CanInteractWithDiceSlot(slotIndex)) return;

        tray.ToggleSelection(slotIndex);
        RefreshDiceSlotVisuals();
        ShowDiceTooltip(slotIndex);
        UpdateControlButtonsUI();
    }

    /// <summary>Dùng nhanh mặt vừa gieo bằng cách tự chọn hiệp sĩ hoặc quái theo tác dụng của mặt đó.</summary>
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

    /// <summary>Khi thả viên, kiểm tra có thể dùng hay không, chụp trạng thái hai bên, thực thi tác dụng rồi ghi lệnh Undo.</summary>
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

    /// <summary>Đồng bộ âm thanh và hoạt ảnh chiêu cuối với thời điểm gây sát thương, bảo đảm đòn chỉ trúng một lần.</summary>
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

    /// <summary>Khi nhấn Z trong pha hành động, lấy bản ghi mới nhất để phục hồi hai nhân vật và trả các ô đã tiêu thụ.</summary>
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

    /// <summary>Tiêu một lượt gieo lại nếu còn viên chưa dùng, rồi chờ khay gieo xong mới mở thao tác.</summary>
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
