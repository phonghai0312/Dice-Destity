using System;
using UnityEngine;

/// <summary>Combat stats and rules shared by player and enemy.</summary>
[Serializable]
public sealed class BattleEntityModel
{
    [Header("Core Stats (GDD 3.1)")]
    public int maxHP = 20;
    [SerializeField] private int currentHP;
    [SerializeField] private int currentShield;
    [SerializeField] private bool retainHalfShieldNextTurn;

    [Header("Player Energy / Skill Resource")]
    public int maxEnergy = 10;
    [SerializeField] private int currentEnergy;
    [SerializeField] private int nextSkillCostReduction;

    [Header("Status Effects (GDD 3.1 & 3.3)")]
    [SerializeField] private int poisonStacks;
    [SerializeField] private int consecutivePoisonTurns;
    [SerializeField] private int burnStacks;
    [SerializeField] private int stunStacks;
    [SerializeField] private int weakStacks;
    [SerializeField] private int bonusAttack;

    // Observer Pattern Events (GDD mục 6)
    public event Action<int, int> OnHPChanged;     // <CurrentHP, MaxHP>
    public event Action<int> OnShieldChanged;      // <CurrentShield>
    public event Action<int> OnDamageTaken;        // <DamageAmount>
    public event Action<int> OnHealed;             // <HealAmount>
    public event Action<int, int> OnEnergyChanged; // <CurrentEnergy, MaxEnergy>
    public event Action OnStatusChanged;           // Kích hoạt khi Poison/Burn/Stun/Weak/BonusAtk/Energy thay đổi

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public int CurrentShield => currentShield;
    public int CurrentEnergy => currentEnergy;
    public int MaxEnergy => maxEnergy;
    public int NextSkillCostReduction => nextSkillCostReduction;
    public int PoisonStacks => poisonStacks;
    public int ConsecutivePoisonTurns => consecutivePoisonTurns;
    public int BurnStacks => burnStacks;
    public int StunStacks => stunStacks;
    public int WeakStacks => weakStacks;
    public int BonusAttack => bonusAttack;
    public bool RetainHalfShieldNextTurn => retainHalfShieldNextTurn;

    /// <summary>Chuẩn bị nhân vật cho trận mới: đặt máu, giáp và xóa các trạng thái từ trận trước.</summary>
    public void Initialize(int hp, int maximum, int shield)
    {
        ClearAllStatuses();
        currentEnergy = 0;
        nextSkillCostReduction = 0;
        retainHalfShieldNextTurn = false;
        currentHP = hp;
        maxHP = maximum;
        currentShield = shield;
    }

    /// <summary>Đặt lại máu hiện tại và giới hạn nó trong khoảng từ 0 đến máu tối đa.</summary>
    public void SetHP(int hp, int maximum)
    {
        maxHP = Mathf.Max(1, maximum);
        currentHP = Mathf.Clamp(hp, 0, maxHP);
    }

    /// <summary>Báo HP hiện tại và HP tối đa cho các thành phần đang theo dõi máu.</summary>
    public void NotifyHP() => OnHPChanged?.Invoke(currentHP, maxHP);

    /// <summary>Phát lại các chỉ số để HUD cập nhật đồng bộ, chẳng hạn ngay sau khi Undo.</summary>
    public void NotifyAllStats()
    {
        OnHPChanged?.Invoke(currentHP, maxHP);
        OnShieldChanged?.Invoke(currentShield);
        OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);
        OnStatusChanged?.Invoke();
    }

    // ─── Quản lý Thanh Năng Lượng & Chi Phí Kỹ Năng Nhân Vật ───────────────────

    /// <summary>
    /// Tích lũy Năng lượng từ các mặt xúc xắc Năng lượng (Mana Spark, Arcane Surge, Overcharge).
    /// </summary>
    public void AddEnergy(int amount, int skillDiscount = 0)
    {
        if (amount > 0)
        {
            currentEnergy = Mathf.Clamp(currentEnergy + amount, 0, maxEnergy);
        }
        if (skillDiscount > 0)
        {
            nextSkillCostReduction += skillDiscount;
        }
        OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);
        OnStatusChanged?.Invoke();
    }

    /// <summary>
    /// Tính chi phí Năng lượng thực tế của kỹ năng sau khi trừ giảm giá từ mặt Overcharge (nếu có).
    /// </summary>
    public int GetEffectiveSkillCost(int baseCost)
    {
        return Mathf.Max(0, baseCost - nextSkillCostReduction);
    }

    /// <summary>
    /// Kiểm tra và tiêu hao Năng lượng để thi triển Kỹ năng Thường hoặc Kỹ năng Tối thượng.
    /// </summary>
    public bool TrySpendEnergyForSkill(int baseCost)
    {
        int effectiveCost = GetEffectiveSkillCost(baseCost);
        if (currentEnergy < effectiveCost)
        {
            return false;
        }

        currentEnergy -= effectiveCost;
        nextSkillCostReduction = 0; // Tiêu thụ hiệu ứng giảm chi phí cho kỹ năng tiếp theo
        OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);
        OnStatusChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Xóa hiệu ứng giảm chi phí kỹ năng trong lượt khi kết thúc hiệp (Năng lượng vẫn được bảo lưu giữa các hiệp).
    /// </summary>
    public void ResetTurnSkillDiscount()
    {
        if (nextSkillCostReduction != 0)
        {
            nextSkillCostReduction = 0;
            OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);
            OnStatusChanged?.Invoke();
        }
    }

    // ─── Quy tắc Toán học Chiến đấu (GDD 3.3) ──────────────────────────────────

    /// <summary>
    /// Tính sát thương đầu ra thực tế từ sát thương gốc (áp dụng BonusAttack và giảm 25% nếu bị Weak).
    /// Công thức GDD 3.3: nếu bị dính Weak -> D_actual = max(1, floor(D_raw * 0.75)).
    /// </summary>
    public int CalculateOutgoingDamage(int rawDamage, bool consumeBonusAttack = true)
    {
        if (rawDamage <= 0) return 0;

        int totalRaw = rawDamage + bonusAttack;
        if (consumeBonusAttack && bonusAttack != 0)
        {
            bonusAttack = 0;
            OnStatusChanged?.Invoke();
        }

        if (weakStacks > 0)
        {
            return Mathf.Max(1, Mathf.FloorToInt(totalRaw * 0.75f));
        }

        return totalRaw;
    }

    /// <summary>Trừ giáp trước và trả về phần sát thương còn lọt qua giáp.</summary>
    public int AbsorbWithShield(int damage)
    {
        if (currentShield <= 0) return damage;
        int absorbed = Mathf.Min(currentShield, damage);
        currentShield -= absorbed;
        OnShieldChanged?.Invoke(currentShield);
        return damage - absorbed;
    }

    /// <summary>Trừ HP và phát sự kiện để bên theo dõi biết nhân vật vừa nhận sát thương.</summary>
    public void ApplyDirectDamage(int damage)
    {
        currentHP = Mathf.Max(0, currentHP - damage);
        OnDamageTaken?.Invoke(damage);
        NotifyHP();
    }

    /// <summary>Hồi máu trong giới hạn tối đa; khi đang cháy, lượng hồi bị giảm. Trả về số HP thực sự hồi được.</summary>
    public int Heal(int amount)
    {
        if (amount <= 0 || currentHP <= 0) return 0;

        // Khắc chế từ Thiêu đốt (Burn): Lửa thiêu đốt làm giảm 50% khả năng hồi máu
        if (burnStacks > 0)
        {
            amount = Mathf.Max(1, Mathf.FloorToInt(amount * 0.5f));
        }

        int previousHP = currentHP;
        currentHP = Mathf.Min(maxHP, currentHP + amount);
        int actualHealed = currentHP - previousHP;

        if (actualHealed > 0)
        {
            OnHealed?.Invoke(actualHealed);
        }

        return actualHealed;
    }

    /// <summary>
    /// Cộng Giáp (Block / Iron Wall) — Giáp được bảo lưu và cộng dồn xuyên suốt qua các lượt trong trận đấu.
    /// </summary>
    public void AddShield(int amount, bool retainHalf = false)
    {
        if (amount <= 0) return;

        currentShield += amount;
        retainHalfShieldNextTurn = false;
        OnShieldChanged?.Invoke(currentShield);
        OnStatusChanged?.Invoke();
    }

    /// <summary>
    /// Cập nhật trạng thái đầu mỗi lượt mới (RoundStart):
    /// - Giáp hiện tại được GIỮ NGUYÊN và cộng dồn qua các lượt (không bị xóa về 0).
    /// - Cập nhật số lượt liên tiếp đang mang hiệu ứng Độc để xét điều kiện chiêu Chém Kích Nổ Độc.
    /// </summary>
    public void ResetShieldForNewTurn()
    {
        retainHalfShieldNextTurn = false;

        if (poisonStacks > 0)
        {
            consecutivePoisonTurns++;
        }
        else
        {
            consecutivePoisonTurns = 0;
        }

        OnShieldChanged?.Invoke(currentShield);
        OnStatusChanged?.Invoke();
    }

    // ─── Quản lý Hiệu ứng Trạng thái (Status Effects - GDD 3.1, 3.2, 3.4) ──────

    /// <summary>Cộng tầng độc để xử lý sát thương cuối hiệp và xét điều kiện nổ độc.</summary>
    public void AddPoison(int stacks)
    {
        if (stacks <= 0) return;
        poisonStacks += stacks;
        OnStatusChanged?.Invoke();
    }

    /// <summary>Cộng tầng thiêu đốt, ảnh hưởng tới hồi máu và sát thương cuối hiệp.</summary>
    public void AddBurn(int stacks)
    {
        if (stacks <= 0) return;
        burnStacks += stacks;
        OnStatusChanged?.Invoke();
    }

    /// <summary>Cộng tầng choáng để nhân vật có thể bị mất lượt khi tới pha hành động.</summary>
    public void AddStun(int stacks = 1)
    {
        if (stacks <= 0) return;
        stunStacks += stacks;
        OnStatusChanged?.Invoke();
    }

    /// <summary>Cộng tầng Suy yếu, làm giảm sát thương đầu ra của nhân vật.</summary>
    public void AddWeak(int stacks)
    {
        if (stacks <= 0) return;
        weakStacks += stacks;
        OnStatusChanged?.Invoke();
    }

    /// <summary>Điều chỉnh phần công cộng thêm cho đòn đánh sau.</summary>
    public void AddBonusAttack(int amount)
    {
        if (amount == 0) return;
        bonusAttack += amount;
        OnStatusChanged?.Invoke();
    }

    /// <summary>
    /// Kỹ năng Purify (GDD 3.2): Giải trừ toàn bộ hiệu ứng bất lợi (Poison, Burn, Weak, Stun).
    /// </summary>
    public void Purify()
    {
        poisonStacks = 0;
        consecutivePoisonTurns = 0;
        burnStacks = 0;
        weakStacks = 0;
        stunStacks = 0;
        OnStatusChanged?.Invoke();
    }

    /// <summary>
    /// Xóa toàn bộ số tầng Độc (dùng khi chiêu Kích Nổ Độc - Venom Burst phát tác tiêu thụ độc).
    /// </summary>
    public int ClearPoison()
    {
        int prev = poisonStacks;
        poisonStacks = 0;
        consecutivePoisonTurns = 0;
        OnStatusChanged?.Invoke();
        return prev;
    }

    /// <summary>Xóa các hiệu ứng trạng thái và công cộng thêm khi đặt lại nhân vật.</summary>
    public void ClearAllStatuses()
    {
        poisonStacks = 0;
        consecutivePoisonTurns = 0;
        burnStacks = 0;
        weakStacks = 0;
        stunStacks = 0;
        bonusAttack = 0;
        OnStatusChanged?.Invoke();
    }

    /// <summary>
    /// Kiểm tra và tiêu thụ 1 tầng Choáng (Stun) ở pha EnemyExecution (GDD 3.4).
    /// Trả về true nếu thực thể đang bị Choáng và phải bỏ qua lượt.
    /// </summary>
    public bool CheckAndConsumeStun()
    {
        if (stunStacks > 0)
        {
            stunStacks = Mathf.Max(0, stunStacks - 1);
            OnStatusChanged?.Invoke();
            return true;
        }
        return false;
    }

    /// <summary>
    /// Xử lý cuối mỗi Round (RoundEnd - GDD 3.3 & 3.4):
    /// - Kích hoạt Độc (Poison: trừ máu trực tiếp, giảm 1 stack).
    /// - Kích hoạt Thiêu đốt (Burn: trừ máu trực tiếp, giảm 1 stack).
    /// - Giảm 1 stack Suy yếu (Weak) nếu có.
    /// Trả về tổng lượng sát thương theo thời gian (Độc + Thiêu đốt) đã gây ra.
    /// </summary>
    public int ProcessRoundEndStatuses(Action<int> applyDirectDamage)
    {
        int totalDotDamage = 0;

        if (poisonStacks > 0 && currentHP > 0)
        {
            int poisonDmg = poisonStacks;
            poisonStacks = Mathf.Max(0, poisonStacks - 1);
            if (poisonStacks <= 0)
            {
                consecutivePoisonTurns = 0;
            }
            totalDotDamage += poisonDmg;
            applyDirectDamage(poisonDmg);
        }

        if (burnStacks > 0 && currentHP > 0)
        {
            int burnDmg = burnStacks;
            burnStacks = Mathf.Max(0, burnStacks - 1);
            totalDotDamage += burnDmg;
            applyDirectDamage(burnDmg);
        }

        if (weakStacks > 0)
        {
            weakStacks = Mathf.Max(0, weakStacks - 1);
        }

        ResetTurnSkillDiscount();
        OnStatusChanged?.Invoke();
        return totalDotDamage;
    }

    /// <summary>Chụp các chỉ số trước hành động để Undo có thể trả nhân vật về đúng trạng thái này.</summary>
    public EntityStateSnapshot CaptureSnapshot()
    {
        return new EntityStateSnapshot
        {
            currentHP = this.currentHP,
            maxHP = this.maxHP,
            currentShield = this.currentShield,
            retainHalfShieldNextTurn = this.retainHalfShieldNextTurn,
            poisonStacks = this.poisonStacks,
            consecutivePoisonTurns = this.consecutivePoisonTurns,
            burnStacks = this.burnStacks,
            stunStacks = this.stunStacks,
            weakStacks = this.weakStacks,
            bonusAttack = this.bonusAttack,
            currentEnergy = this.currentEnergy,
            maxEnergy = this.maxEnergy,
            nextSkillCostReduction = this.nextSkillCostReduction
        };
    }

    /// <summary>Khôi phục các chỉ số từ bản chụp đã lưu trước hành động.</summary>
    public void RestoreSnapshot(EntityStateSnapshot snapshot)
    {
        this.maxHP = snapshot.maxHP;
        this.currentHP = snapshot.currentHP;
        this.currentShield = snapshot.currentShield;
        this.retainHalfShieldNextTurn = snapshot.retainHalfShieldNextTurn;
        this.poisonStacks = snapshot.poisonStacks;
        this.consecutivePoisonTurns = snapshot.consecutivePoisonTurns;
        this.burnStacks = snapshot.burnStacks;
        this.stunStacks = snapshot.stunStacks;
        this.weakStacks = snapshot.weakStacks;
        this.bonusAttack = snapshot.bonusAttack;
        this.currentEnergy = snapshot.currentEnergy;
        this.maxEnergy = snapshot.maxEnergy > 0 ? snapshot.maxEnergy : 10;
        this.nextSkillCostReduction = snapshot.nextSkillCostReduction;
    }
}
