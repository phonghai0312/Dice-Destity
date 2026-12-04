using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public partial class SimpleCombatManager
{
    private void UpdateStageProgressUI()
    {
        if (stageProgressLabel == null) return;
        string s1 = currentStage == 1 ? "<color=#ffd166><b>[Ải 1: Goblin]</b></color>" : (currentStage > 1 ? "<color=#52b788>[X] Ải 1</color>" : "Ải 1");
        string s2 = currentStage == 2 ? "<color=#ffd166><b>[Ải 2: Orc]</b></color>" : (currentStage > 2 ? "<color=#52b788>[X] Ải 2</color>" : "Ải 2");
        string s3 = currentStage == 3 ? "<color=#ef476f><b>[Ải 3: Minotaur]</b></color>" : "Ải 3";
        SetTMPText(stageProgressLabel, $"HÀNH TRÌNH:  {s1}  >>  {s2}  >>  {s3}");
    }

    // =========================================================================
    // 3. ĐĂNG KÝ OBSERVER EVENTS CHO MÁU, GIÁP, HIỆU ỨNG & NHẬN SÁT THƯƠNG
    // =========================================================================

    private void RefreshEntityStatusDisplay(BattleEntity entity, Component statusLabel)
    {
        if (entity == null || statusLabel == null) return;

        List<string> badges = new List<string>();
        if (entity.CurrentShield > 0) badges.Add($"<color=#38bdf8>Giáp: {entity.CurrentShield}</color>");
        if (entity.RetainHalfShieldNextTurn) badges.Add("<color=#fde047>Giữ 50% Giáp</color>");
        if (entity.PoisonStacks > 0) badges.Add($"<color=#c084fc>Độc: {entity.PoisonStacks}</color>");
        if (entity.BurnStacks > 0) badges.Add($"<color=#fb923c>Thiêu đốt: {entity.BurnStacks}</color>");
        if (entity.StunStacks > 0) badges.Add($"<color=#facc15>Choáng: {entity.StunStacks}</color>");
        if (entity.WeakStacks > 0) badges.Add($"<color=#94a3b8>Yếu: {entity.WeakStacks}</color>");
        if (entity.BonusAttack > 0) badges.Add($"<color=#fb923c>+Công: {entity.BonusAttack}</color>");

        string text;
        if (entity == playerEntity)
        {
            string energyStr = $"<color=#7dd3fc>Năng lượng: {entity.CurrentEnergy} / {entity.MaxEnergy}</color>";
            if (badges.Count > 0)
            {
                text = $"{string.Join("   ", badges)}   |   {energyStr}";
            }
            else
            {
                text = energyStr;
            }
        }
        else
        {
            text = badges.Count > 0 ? string.Join("   ", badges) : "<color=#94a3b8>Giáp: 0 - Bình thường</color>";
        }
        SetTMPText(statusLabel, text);
    }

    // =========================================================================
    // 4. CẤU HÌNH XÚC XẮC & NÚT ĐIỀU KHIỂN
    // =========================================================================

    public void RefreshDiceSlotVisuals()
    {
        for (int i = 0; i < diceSlots.Count; i++)
        {
            GameObject slotObj = diceSlots[i];
            if (slotObj == null) continue;

            DiceFaceData face = tray.FaceAt(i);
            bool used = tray.IsUsed(i);
            bool selected = tray.IsSelected(i);

            CombatDiceSlotView.Render(slotObj, face, GetSkillSprite(face), slotBaseColors[i], selected, used);
        }
    }

    private Sprite GetSkillSprite(DiceFaceData face)
    {
        if (face == null) return null;
        if (face.icon != null) return face.icon;

        switch (face.GetResolvedSkillKind())
        {
            case DiceSkillKind.Strike:
            case DiceSkillKind.HeavySlash:
            case DiceSkillKind.Vampiric:
                return diceFaceAttackSprite;
            case DiceSkillKind.Block:
            case DiceSkillKind.IronWall:
                return diceFaceShieldSprite;
            case DiceSkillKind.PoisonSting:
                return diceFacePoisonSprite != null ? diceFacePoisonSprite : diceFaceAttackSprite;
            case DiceSkillKind.Regenerate:
            case DiceSkillKind.Purify:
                return diceFaceHealSprite != null ? diceFaceHealSprite : diceFaceShieldSprite;
            case DiceSkillKind.ShockStun:
                return diceFaceLightningSprite != null ? diceFaceLightningSprite : diceFaceAttackSprite;
            case DiceSkillKind.Ignite:
                return diceFaceFireSprite != null ? diceFaceFireSprite : diceFaceAttackSprite;
            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
            case DiceSkillKind.Overcharge:
                return diceFaceEnergySprite != null ? diceFaceEnergySprite : diceFaceShieldSprite;
            case DiceSkillKind.Blank:
                return diceFaceBlankSprite != null ? diceFaceBlankSprite : diceFaceShieldSprite;
            default:
                return diceFaceAttackSprite;
        }
    }
    public void ShowDiceTooltip(int slotIndex)
    {
        if (tooltipLabel == null) return;
        if (slotIndex < 0 || tray.FaceAt(slotIndex) == null)
        {
            SetDefaultHintText();
            return;
        }

        DiceFaceData face = tray.FaceAt(slotIndex);
        string actionVerb = GetActionAnimationDescription(face.GetResolvedSkillKind());
        string flatTooltip = face.GetTooltipText().Replace("\n", " — ");
        SetTMPText(tooltipLabel, $"{flatTooltip}   |   <i>{actionVerb}</i>");
    }

    private string GetActionAnimationDescription(DiceSkillKind kind)
    {
        switch (kind)
        {
            case DiceSkillKind.Strike: return "Hành động: Lao tới chém kiếm";
            case DiceSkillKind.HeavySlash: return "Hành động: Trọng kích chém chữ X";
            case DiceSkillKind.Vampiric: return "Hành động: Chém huyết kiếm & Hấp thụ";
            case DiceSkillKind.Block: return "Hành động: Dậm chân dựng khiên chắn";
            case DiceSkillKind.IronWall: return "Hành động: Thế thủ Kim Cang Bất Khuất";
            case DiceSkillKind.Regenerate: return "Hành động: Gồng tụ khí hồi máu";
            case DiceSkillKind.Purify: return "Hành động: Gồng thanh tẩy độc tố";
            case DiceSkillKind.PoisonSting: return "Hành động: Đâm mũi kiếm kịch độc";
            case DiceSkillKind.ShockStun: return "Hành động: Giáng sấm sét gây choáng";
            case DiceSkillKind.Ignite: return "Hành động: Chém bốc lửa & Thiêu đốt";
            case DiceSkillKind.ManaSpark:
            case DiceSkillKind.ArcaneSurge:
            case DiceSkillKind.Overcharge: return "Hành động: Tụ khí nạp Năng lượng kỹ năng";
            default: return "Hành động: Trượt đà";
        }
    }

    public void HideTooltip()
    {
        SetDefaultHintText();
    }

    public void ShowCustomBannerTooltip(string message)
    {
        if (tooltipLabel == null) return;
        SetTMPText(tooltipLabel, message);
    }

    private void SetDefaultHintText()
    {
        if (tooltipLabel == null) return;
        SetTMPText(tooltipLabel, string.Empty);
    }

    private void LateUpdate()
    {
        // Panel tooltip chỉ hiển thị khi có nội dung (hover xúc xắc, hover skill hoặc thông báo lỗi)
        if (tooltipPanel != null && tooltipLabel != null && tmpType != null)
        {
            string txt = tmpType.GetProperty("text")?.GetValue(tooltipLabel) as string;
            bool shouldShow = !string.IsNullOrWhiteSpace(txt);
            if (tooltipPanel.activeSelf != shouldShow)
            {
                tooltipPanel.SetActive(shouldShow);
            }
        }
    }
    private void UpdateEnemyIntentUI()
    {
        int bonusAtk = enemyEntity != null ? enemyEntity.BonusAttack : 0;
        string desc = currentEnemyIntent.GetDisplayDescription(bonusAtk);
        if (enemyIntentLabel != null)
        {
            if (enemyEntity != null && enemyEntity.StunStacks > 0)
            {
                SetTMPText(enemyIntentLabel, "ĐANG BỊ CHOÁNG — Mất lượt hành động kế tiếp!");
            }
            else
            {
                SetTMPText(enemyIntentLabel, $"Ý ĐỊNH ĐỊCH:  {desc}");
            }
        }

        // Đổi màu viền khung Intent theo loại hành động sắp tới của Quái Vật
        if (enemyIntentOutline != null)
        {
            switch (currentEnemyIntent.intentType)
            {
                case EnemyIntentType.Defend:
                    enemyIntentOutline.effectColor = new Color(0.3f, 0.8f, 1f, 0.9f);
                    break;
                case EnemyIntentType.AttackAndPoison:
                    enemyIntentOutline.effectColor = new Color(0.75f, 0.35f, 1f, 0.9f);
                    break;
                case EnemyIntentType.DetonatePoison:
                    enemyIntentOutline.effectColor = new Color(0.92f, 0.2f, 0.95f, 1f); // Tím đậm cảnh báo Tuyệt Kỹ Nổ Độc
                    break;
                case EnemyIntentType.ChargeBuffAttack:
                    enemyIntentOutline.effectColor = new Color(1f, 0.6f, 0.15f, 0.95f);
                    break;
                default:
                    enemyIntentOutline.effectColor = new Color(0.95f, 0.3f, 0.25f, 0.9f);
                    break;
            }
        }

        GameObject turnBadgeGo = GameObject.Find("TurnBadge");
        if (turnBadgeGo != null && tmpType != null)
        {
            Component turnTmp = turnBadgeGo.GetComponentInChildren(tmpType);
            string phaseText = GetPhaseDisplayName(currentPhase);
            SetTMPText(turnTmp, $"ẢI {currentStage}/3   -   HIỆP {currentRound}   -   {phaseText}");
        }
    }

    private string GetPhaseDisplayName(CombatPhase phase)
    {
        switch (phase)
        {
            case CombatPhase.PlayerRoll: return "<color=#93c5fd>ĐANG GIEO XÚC XẮC</color>";
            case CombatPhase.PlayerAction: return "<color=#fde047>LƯỢT HIỆP SĨ</color>";
            case CombatPhase.EnemyExecution: return "<color=#fca5a5>QUÁI VẬT HÀNH ĐỘNG</color>";
            case CombatPhase.RoundEnd: return "<color=#d8b4fe>KẾT THÚC HIỆP</color>";
            case CombatPhase.CombatOver: return "<color=#86efac>KẾT THÚC TRẬN</color>";
            default: return "KHỞI ĐẦU HIỆP";
        }
    }

    private void UpdateControlButtonsUI()
    {
        if (rerollButton != null)
        {
            rerollButton.interactable = !isAnimating && currentPhase == CombatPhase.PlayerAction && rerollsLeft > 0;
            UpdateButtonCaption(rerollButton, $"GIEO LẠI ({rerollsLeft})");
        }

        if (endTurnButton != null)
        {
            endTurnButton.interactable = !isAnimating && currentPhase == CombatPhase.PlayerAction;
            string endCaption = tray.Selected.Count > 0
                ? $"DÙNG ({tray.Selected.Count}) & KẾT THÚC LƯỢT"
                : "KẾT THÚC LƯỢT (END TURN)";
            UpdateButtonCaption(endTurnButton, endCaption);
        }

        if (undoButton != null)
        {
            int undoCount = commandManager != null ? commandManager.UndoCount : 0;
            bool canUndo = !isAnimating &&
                           currentPhase == CombatPhase.PlayerAction &&
                           undoCount > 0;
            undoButton.interactable = canUndo;
            UpdateButtonCaption(undoButton, $"UNDO ({undoCount}) [Z]");
        }

        UpdateCharacterSkillsUI();
    }

    private void UpdateCharacterSkillsUI()
    {
        if (characterSkillBarUI != null)
        {
            characterSkillBarUI.RefreshSkillBarState();
        }
    }

    private void UpdateButtonCaption(Button btn, string text)
    {
        if (btn == null || tmpType == null) return;
        Component txt = btn.GetComponentInChildren(tmpType);
        SetTMPText(txt, text);
    }

    // =========================================================================
    // 8. HIỆU ỨNG THANH MÁU, CHỮ NỔI (FLOATING TEXT) & XỬ LÝ THẮNG / THUA
    // =========================================================================

    private void UpdateHPBar(Image fill, int current, int max)
    {
        if (fill == null || max <= 0) return;
        float targetPct = Mathf.Clamp01((float)current / max);
        StartCoroutine(SmoothLerpHP(fill, targetPct));
    }

    private IEnumerator SmoothLerpHP(Image fill, float targetPct)
    {
        RectTransform rt = fill.transform as RectTransform;
        if (rt == null) yield break;

        float startPct = rt.anchorMax.x;
        float elapsed = 0f;
        float duration = 0.32f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            t = t * t * (3f - 2f * t);
            rt.anchorMax = new Vector2(Mathf.Lerp(startPct, targetPct, t), rt.anchorMax.y);
            rt.sizeDelta = new Vector2(0f, rt.sizeDelta.y);
            yield return null;
        }
        rt.anchorMax = new Vector2(targetPct, rt.anchorMax.y);
    }

    private void SpawnFloatingText(Transform parent, int damage, bool isPierce)
    {
        if (parent == null) return;
        GameObject go = new GameObject("FloatingText");
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(Random.Range(-25f, 25f), 65f);

        if (tmpType != null)
        {
            Component tmp = go.AddComponent(tmpType);
            SetTMPText(tmp, "-" + damage.ToString());
            tmpType.GetProperty("fontSize")?.SetValue(tmp, 44f);
            Color red = new Color(0.98f, 0.25f, 0.25f);
            tmpType.GetProperty("color")?.SetValue(tmp, red);
            tmpType.GetProperty("alignment")?.SetValue(tmp, 514);
        }

        FloatingText ft = go.AddComponent<FloatingText>();
        ft.floatSpeed = 85f;
        ft.fadeDuration = 0.85f;
        ft.Setup(damage, isPierce);
    }

    private void SpawnCustomFloatingText(Transform parent, string message, Color color)
    {
        if (parent == null) return;
        GameObject go = new GameObject("CustomFloatingText");
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(Random.Range(-20f, 20f), 95f);
        rt.sizeDelta = new Vector2(360f, 52f);

        if (tmpType != null)
        {
            Component tmp = go.AddComponent(tmpType);
            SetTMPText(tmp, message);
            tmpType.GetProperty("fontSize")?.SetValue(tmp, 28f);
            tmpType.GetProperty("color")?.SetValue(tmp, color);
            tmpType.GetProperty("alignment")?.SetValue(tmp, 514);
        }

        FloatingText ft = go.AddComponent<FloatingText>();
        ft.floatSpeed = 68f;
        ft.fadeDuration = 0.95f;
        ft.SetupCustom(message, color);
    }

    private void UpdateHPLabel(Component label, int current, int max)
    {
        if (label == null) return;
        SetTMPText(label, $"{current} / {max} HP");
    }

    private void SetTMPText(Component tmpComp, string value)
    {
        if (tmpComp == null || tmpType == null) return;
        tmpType.GetProperty("text")?.SetValue(tmpComp, value);
    }
}
