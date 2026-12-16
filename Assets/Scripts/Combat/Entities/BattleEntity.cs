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

    /// <summary>Khi hiệp sĩ vào scene mà HP chưa được nạp, đặt lại máu theo mức tối đa.</summary>
    private void Start()
    {
        if (!IsEnemyEntity() && CurrentHP <= 0)
        {
            model.SetHP(maxHP, maxHP);
            ResetFinishHimState();
            NotifyAllStats();
        }
    }

    /// <summary>Nhận diện đối tượng quái qua tên GameObject để xử lý thắng trận và đồng bộ máu đúng bên.</summary>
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

    /// <summary>Đặt lại máu hiện tại và giới hạn nó trong khoảng từ 0 đến máu tối đa.</summary>
    public void SetHP(int hp, int max)
    {
        model.SetHP(hp, max);
        ResetFinishHimState();
        model.NotifyHP();
    }

    /// <summary>Đồng bộ cờ FINISH HIM với ngưỡng máu hiện tại sau khi khởi tạo hoặc đổi HP trực tiếp.</summary>
    private void ResetFinishHimState()
    {
        finishHimTriggered = CurrentHP > 0 && CurrentHP < FinishHimHpThreshold;
    }

    /// <summary>Cho giáp hấp thụ đòn thường trước, rồi mới trừ phần sát thương còn dư vào máu.</summary>
    public void TakeDamage(int damage, bool triggerDefeatCallback = true)
    {
        if (damage <= 0 || !IsAlive()) return;
        TakeDirectDamage(model.AbsorbWithShield(damage), triggerDefeatCallback);
    }

    /// <summary>Trừ thẳng vào HP, cập nhật phản hồi trong scene và xử lý khi nhân vật gục.</summary>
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

    /// <summary>Khi quái còn từ 1 đến 4 HP, kích hoạt banner và âm thanh một lần khi vào ngưỡng.</summary>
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

    /// <summary>Hồi máu trong giới hạn tối đa; khi đang cháy, lượng hồi bị giảm. Trả về số HP thực sự hồi được.</summary>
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

    /// <summary>Phát lại các chỉ số để HUD cập nhật đồng bộ, chẳng hạn ngay sau khi Undo.</summary>
    public void NotifyAllStats() => model.NotifyAllStats();
    /// <summary>Cộng năng lượng từ mặt xúc xắc và ghi nhận giảm giá cho lần dùng kỹ năng kế tiếp.</summary>
    public void AddEnergy(int amount, int skillDiscount = 0) => model.AddEnergy(amount, skillDiscount);
    /// <summary>Tính số năng lượng phải trả sau khi áp dụng giảm giá cho kỹ năng.</summary>
    public int GetEffectiveSkillCost(int baseCost) => model.GetEffectiveSkillCost(baseCost);
    /// <summary>Nếu đủ năng lượng thì trừ chi phí thực tế, dùng hết giảm giá và báo thành công.</summary>
    public bool TrySpendEnergyForSkill(int baseCost) => model.TrySpendEnergyForSkill(baseCost);
    /// <summary>Xóa phần giảm giá chưa dùng khi kết thúc hiệp.</summary>
    public void ResetTurnSkillDiscount() => model.ResetTurnSkillDiscount();
    /// <summary>Tính sức đánh sau khi cộng công và áp dụng Suy yếu; có thể tiêu phần công đã tích.</summary>
    public int CalculateOutgoingDamage(int rawDamage, bool consumeBonusAttack = true) => model.CalculateOutgoingDamage(rawDamage, consumeBonusAttack);
    /// <summary>Cộng giáp cho nhân vật; lượng giáp còn dư được giữ qua các hiệp.</summary>
    public void AddShield(int amount, bool retainHalf = false) => model.AddShield(amount, retainHalf);
    /// <summary>Đầu hiệp, giữ giáp còn dư và cập nhật số lượt nhiễm độc liên tiếp cho AI Orc.</summary>
    public void ResetShieldForNewTurn() => model.ResetShieldForNewTurn();
    /// <summary>Cộng tầng độc để xử lý sát thương cuối hiệp và xét điều kiện nổ độc.</summary>
    public void AddPoison(int stacks) => model.AddPoison(stacks);
    /// <summary>Cộng tầng thiêu đốt, ảnh hưởng tới hồi máu và sát thương cuối hiệp.</summary>
    public void AddBurn(int stacks) => model.AddBurn(stacks);
    /// <summary>Cộng tầng choáng để nhân vật có thể bị mất lượt khi tới pha hành động.</summary>
    public void AddStun(int stacks = 1) => model.AddStun(stacks);
    /// <summary>Cộng tầng Suy yếu, làm giảm sát thương đầu ra của nhân vật.</summary>
    public void AddWeak(int stacks) => model.AddWeak(stacks);
    /// <summary>Điều chỉnh phần công cộng thêm cho đòn đánh sau.</summary>
    public void AddBonusAttack(int amount) => model.AddBonusAttack(amount);
    /// <summary>Xóa độc, cháy, choáng và suy yếu; đồng thời đặt lại bộ đếm nhiễm độc liên tiếp.</summary>
    public void Purify() => model.Purify();
    /// <summary>Xóa độc sau khi kích nổ và trả về số tầng trước khi xóa.</summary>
    public int ClearPoison() => model.ClearPoison();
    /// <summary>Xóa các hiệu ứng trạng thái và công cộng thêm khi đặt lại nhân vật.</summary>
    public void ClearAllStatuses() => model.ClearAllStatuses();
    /// <summary>Nếu đang choáng thì tiêu một tầng và báo cho vòng đấu bỏ qua hành động.</summary>
    public bool CheckAndConsumeStun() => model.CheckAndConsumeStun();
    /// <summary>Chụp các chỉ số trước hành động để Undo có thể trả nhân vật về đúng trạng thái này.</summary>
    public EntityStateSnapshot CaptureSnapshot() => model.CaptureSnapshot();

    /// <summary>Cuối hiệp, xử lý sát thương độc rồi thiêu đốt, giảm tầng và xóa giảm giá kỹ năng.</summary>
    public int ProcessRoundEndStatuses(bool triggerDefeatCallback = true)
    {
        return model.ProcessRoundEndStatuses(damage => TakeDirectDamage(damage, triggerDefeatCallback));
    }

    /// <summary>Khôi phục các chỉ số từ bản chụp đã lưu trước hành động.</summary>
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

    /// <summary>Ghi HP hiện tại của hiệp sĩ vào tiến trình để dùng khi chuyển ải.</summary>
    private void SyncPlayerHPToGameManager()
    {
        if (!IsEnemyEntity() && GameManager.Instance != null)
        {
            GameManager.Instance.playerCurrentHP = CurrentHP;
        }
    }

    // Các hàm getter giữ nguyên chữ ký cũ để tương thích 100%
    /// <summary>Vòng đấu dùng kết quả này để quyết định nhân vật còn được hành động hay không.</summary>
    public bool IsAlive() => CurrentHP > 0;
    /// <summary>Đọc lượng HP nhân vật còn lại tại thời điểm gọi.</summary>
    public int GetCurrentHP() => CurrentHP;
    /// <summary>Đọc giới hạn HP của nhân vật, chẳng hạn để hiển thị thanh máu.</summary>
    public int GetMaxHP() => maxHP;
    /// <summary>Đọc phần giáp còn có thể hấp thụ sát thương.</summary>
    public int GetCurrentShield() => CurrentShield;
}
