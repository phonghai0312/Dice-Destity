using UnityEngine;

internal static class EnemyIntentExecutor
{
    /// <summary>Áp dụng chiêu quái đã chọn. Ví dụ, nổ độc đọc số tầng độc còn lại lúc đánh.</summary>
    internal static void Execute(EnemyIntentStep intent, BattleEntity enemyEntity, BattleEntity playerEntity,
        System.Action<Transform, string, Color> showFeedback)
    {
        if (enemyEntity == null || playerEntity == null) return;

        switch (intent.intentType)
        {
            case EnemyIntentType.Attack:
                {
                    int dmg = enemyEntity.CalculateOutgoingDamage(intent.primaryValue);
                    playerEntity.TakeDamage(dmg);
                    break;
                }
            case EnemyIntentType.Defend:
                {
                    enemyEntity.AddShield(intent.primaryValue);
                    showFeedback(enemyEntity.transform, $"+{intent.primaryValue} DỰNG GIÁP", new Color(0.4f, 0.82f, 1f));
                    break;
                }
            case EnemyIntentType.AttackAndPoison:
                {
                    int dmg = enemyEntity.CalculateOutgoingDamage(intent.primaryValue);
                    playerEntity.TakeDamage(dmg);
                    playerEntity.AddPoison(intent.secondaryValue);
                    showFeedback(playerEntity.transform, $"+{intent.secondaryValue} TRÚNG ĐỘC", new Color(0.75f, 0.35f, 0.98f));
                    break;
                }
            case EnemyIntentType.ChargeBuffAttack:
                {
                    enemyEntity.AddBonusAttack(intent.primaryValue);
                    showFeedback(enemyEntity.transform, $"CUỒNG NỘ +{intent.primaryValue} CÔNG!", new Color(1f, 0.5f, 0.2f));
                    break;
                }
            case EnemyIntentType.AttackAndHeal:
                {
                    int dmg = enemyEntity.CalculateOutgoingDamage(intent.primaryValue);
                    playerEntity.TakeDamage(dmg);
                    int actualHealed = enemyEntity.Heal(intent.secondaryValue);
                    if (enemyEntity.BurnStacks > 0)
                    {
                        showFeedback(enemyEntity.transform, $"BỎNG LỬA (HỒI -50%: +{actualHealed} HP)", new Color(1f, 0.5f, 0.15f));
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
                    showFeedback(playerEntity.transform, $"CHÉM KÍCH NỔ ĐỘC -{burstDmg}!", new Color(0.85f, 0.2f, 0.95f));
                    if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.35f, 15f);
                    break;
                }
        }
    }
}
