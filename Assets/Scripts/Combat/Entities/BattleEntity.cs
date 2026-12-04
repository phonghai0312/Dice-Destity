using System;
using UnityEngine;

/// <summary>Connects a combatant's model to scene events, feedback and run progress.</summary>
public class BattleEntity : MonoBehaviour
{
    [SerializeField] private BattleEntityModel model = new BattleEntityModel();
    public int maxHP { get => model.maxHP; set => model.maxHP = value; }
    public int maxEnergy { get => model.maxEnergy; set => model.maxEnergy = value; }

    private const int FinishHimHpThreshold = 5;
    private bool finishHimTriggered;

    public event Action<int, int> OnHPChanged
    {
        add => model.OnHPChanged += value;
        remove => model.OnHPChanged -= value;
    }
    public event Action<int> OnShieldChanged
    {
        add => model.OnShieldChanged += value;
        remove => model.OnShieldChanged -= value;
    }
    public event Action<int> OnDamageTaken
    {
        add => model.OnDamageTaken += value;
        remove => model.OnDamageTaken -= value;
    }
    public event Action<int> OnHealed
    {
        add => model.OnHealed += value;
        remove => model.OnHealed -= value;
    }
    public event Action<int, int> OnEnergyChanged
    {
        add => model.OnEnergyChanged += value;
        remove => model.OnEnergyChanged -= value;
    }
    public event Action OnStatusChanged
    {
        add => model.OnStatusChanged += value;
        remove => model.OnStatusChanged -= value;
    }

    public int CurrentHP => model.CurrentHP;
    public int MaxHP => model.MaxHP;
    public int CurrentShield => model.CurrentShield;
    public int CurrentEnergy => model.CurrentEnergy;
    public int MaxEnergy => model.MaxEnergy;
    public int NextSkillCostReduction => model.NextSkillCostReduction;
    public int PoisonStacks => model.PoisonStacks;
    public int ConsecutivePoisonTurns => model.ConsecutivePoisonTurns;
    public int BurnStacks => model.BurnStacks;
    public int StunStacks => model.StunStacks;
    public int WeakStacks => model.WeakStacks;
    public int BonusAttack => model.BonusAttack;
    public bool RetainHalfShieldNextTurn => model.RetainHalfShieldNextTurn;

    private void Start()
    {
        if (!IsEnemyEntity() && CurrentHP <= 0)
        {
            model.SetHP(maxHP, maxHP);
            ResetFinishHimState();
            NotifyAllStats();
        }
    }

    public bool IsEnemyEntity()
    {
        return gameObject.name.IndexOf("Enemy", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>
    /// Khởi tạo thông số cho Enemy từ EnemyData hoặc khởi tạo Player đầu trận.
    /// </summary>
    public void Initialize(EnemyData data)
    {
        int maximum = data != null ? data.maxHP : maxHP;
        int hp = maximum;
        if (data == null && GameManager.Instance != null && !IsEnemyEntity())
        {
            maximum = GameManager.Instance.playerMaxHP;
            hp = Mathf.Clamp(GameManager.Instance.playerCurrentHP, 1, maximum);
        }
        model.Initialize(hp, maximum, data != null ? data.startingShield : 0);
        ResetFinishHimState();
        NotifyAllStats();
    }

    public void SetHP(int hp, int max)
    {
        model.SetHP(hp, max);
        ResetFinishHimState();
        model.NotifyHP();
    }

    private void ResetFinishHimState()
    {
        finishHimTriggered = CurrentHP > 0 && CurrentHP < FinishHimHpThreshold;
    }

    public void TakeDamage(int damage, bool triggerDefeatCallback = true)
    {
        if (damage <= 0 || !IsAlive()) return;
        TakeDirectDamage(model.AbsorbWithShield(damage), triggerDefeatCallback);
    }

    public void TakeDirectDamage(int directDamage, bool triggerDefeatCallback = true)
    {
        if (directDamage <= 0 || !IsAlive()) return;
        model.ApplyDirectDamage(directDamage);
        CheckAndTriggerFinishHim();

        SyncPlayerHPToGameManager();

        if (CurrentHP <= 0 && IsEnemyEntity() && triggerDefeatCallback)
        {
            if (GameManager.Instance != null && FindAnyObjectByType<SimpleCombatManager>() == null)
            {
                GameManager.Instance.OnEnemyDefeated();
            }
        }
    }

    private void CheckAndTriggerFinishHim()
    {
        if (!IsEnemyEntity()) return;

        if (CurrentHP <= 0 || CurrentHP >= FinishHimHpThreshold)
        {
            if (CurrentHP >= FinishHimHpThreshold)
            {
                finishHimTriggered = false;
            }
            FinishHimPopupUI.HideIfActive();
            return;
        }

        if (!finishHimTriggered)
        {
            finishHimTriggered = true;
            AudioManager.ResolveInstance().PlayFinishHim();
            FinishHimPopupUI.ShowOnActiveCanvas();
        }
    }

    public int Heal(int amount)
    {
        if (amount <= 0 || !IsAlive()) return 0;
        int actualHealed = model.Heal(amount);
        if (CurrentHP >= FinishHimHpThreshold)
        {
            finishHimTriggered = false;
            if (IsEnemyEntity())
            {
                FinishHimPopupUI.HideIfActive();
            }
        }

        model.NotifyHP();
        SyncPlayerHPToGameManager();
        return actualHealed;
    }

    public void NotifyAllStats() => model.NotifyAllStats();
    public void AddEnergy(int amount, int skillDiscount = 0) => model.AddEnergy(amount, skillDiscount);
    public int GetEffectiveSkillCost(int baseCost) => model.GetEffectiveSkillCost(baseCost);
    public bool TrySpendEnergyForSkill(int baseCost) => model.TrySpendEnergyForSkill(baseCost);
    public void ResetTurnSkillDiscount() => model.ResetTurnSkillDiscount();
    public int CalculateOutgoingDamage(int rawDamage, bool consumeBonusAttack = true) => model.CalculateOutgoingDamage(rawDamage, consumeBonusAttack);
    public void AddShield(int amount, bool retainHalf = false) => model.AddShield(amount, retainHalf);
    public void ResetShieldForNewTurn() => model.ResetShieldForNewTurn();
    public void AddPoison(int stacks) => model.AddPoison(stacks);
    public void AddBurn(int stacks) => model.AddBurn(stacks);
    public void AddStun(int stacks = 1) => model.AddStun(stacks);
    public void AddWeak(int stacks) => model.AddWeak(stacks);
    public void AddBonusAttack(int amount) => model.AddBonusAttack(amount);
    public void Purify() => model.Purify();
    public int ClearPoison() => model.ClearPoison();
    public void ClearAllStatuses() => model.ClearAllStatuses();
    public bool CheckAndConsumeStun() => model.CheckAndConsumeStun();
    public EntityStateSnapshot CaptureSnapshot() => model.CaptureSnapshot();

    public int ProcessRoundEndStatuses(bool triggerDefeatCallback = true)
    {
        return model.ProcessRoundEndStatuses(damage => TakeDirectDamage(damage, triggerDefeatCallback));
    }

    public void RestoreSnapshot(EntityStateSnapshot snapshot)
    {
        model.RestoreSnapshot(snapshot);
        ResetFinishHimState();
        if (IsEnemyEntity() && !this.finishHimTriggered)
        {
            FinishHimPopupUI.HideIfActive();
        }

        SyncPlayerHPToGameManager();
        NotifyAllStats();
    }

    private void SyncPlayerHPToGameManager()
    {
        if (!IsEnemyEntity() && GameManager.Instance != null)
        {
            GameManager.Instance.playerCurrentHP = CurrentHP;
        }
    }

    // Các hàm getter giữ nguyên chữ ký cũ để tương thích 100%
    public bool IsAlive() => CurrentHP > 0;
    public int GetCurrentHP() => CurrentHP;
    public int GetMaxHP() => maxHP;
    public int GetCurrentShield() => CurrentShield;
}
