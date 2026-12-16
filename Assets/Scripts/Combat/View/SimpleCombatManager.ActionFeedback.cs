using UnityEngine; // Thư viện lõi Unity: Transform, Color.

/// <summary>
/// Phần partial của SimpleCombatManager chuyên xử lý phản hồi trực quan (hoạt ảnh nhân vật, âm thanh và chữ bay)
/// khi người chơi kích hoạt từng mặt xúc xắc.
/// </summary>
public partial class SimpleCombatManager
{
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
}
