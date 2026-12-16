using System; // Cung cấp Attribute [Serializable] và delegate Action / Action<T> cho Observer Pattern.
using UnityEngine; // Thư viện lõi Unity: cung cấp Mathf, Header và SerializeField.

/// <summary>
/// Mô hình dữ liệu và quy tắc toán học chiến đấu dùng chung cho cả Hiệp Sĩ (Player) và Quái Vật (Enemy).
/// Quản lý Máu (HP), Giáp (Shield), Năng lượng (Energy), các hiệu ứng trạng thái (Poison, Burn, Stun, Weak, BonusAttack),
/// phát sự kiện Observer cập nhật UI và hỗ trợ chụp/khôi phục Snapshot để Undo.
/// </summary>
[Serializable]
public sealed class BattleEntityModel
{
    [Header("Core Stats (GDD 3.1)")]
    /// <summary>Lượng máu tối đa của thực thể.</summary>
    public int maxHP = 20;

    /// <summary>Lượng máu hiện tại của thực thể (0..maxHP).</summary>
    [SerializeField] private int currentHP;

    /// <summary>Lượng giáp hiện tại dùng để hấp thụ sát thương thường.</summary>
    [SerializeField] private int currentShield;

    /// <summary>Cờ bảo lưu nửa giáp sang lượt sau (thuộc cơ chế cũ, hiện giáp được bảo lưu toàn bộ).</summary>
    [SerializeField] private bool retainHalfShieldNextTurn;

    [Header("Player Energy / Skill Resource")]
    /// <summary>Giới hạn Năng lượng tối đa có thể tích trữ.</summary>
    public int maxEnergy = 10;

    /// <summary>Lượng Năng lượng hiện có để thi triển Kỹ năng Thường và Kỹ năng Tối thượng.</summary>
    [SerializeField] private int currentEnergy;

    /// <summary>Mức giảm chi phí Năng lượng cho kỹ năng tiếp theo trong lượt (từ mặt Overcharge).</summary>
    [SerializeField] private int nextSkillCostReduction;

    [Header("Status Effects (GDD 3.1 & 3.3)")]
    /// <summary>Số tầng Độc (Poison): cuối hiệp gây sát thương xuyên giáp bằng số tầng rồi giảm 1.</summary>
    [SerializeField] private int poisonStacks;

    /// <summary>Số lượt liên tiếp thực thể đang mang hiệu ứng Độc (dùng xét điều kiện Chém Kích Nổ Độc).</summary>
    [SerializeField] private int consecutivePoisonTurns;

    /// <summary>Số tầng Thiêu đốt (Burn): giảm 50% hồi máu, cuối hiệp gây sát thương xuyên giáp bằng số tầng rồi giảm 1.</summary>
    [SerializeField] private int burnStacks;

    /// <summary>Số tầng Choáng (Stun): tiêu thụ 1 tầng để buộc thực thể mất lượt hành động.</summary>
    [SerializeField] private int stunStacks;

    /// <summary>Số tầng Suy yếu (Weak): giảm 25% sát thương đầu ra, cuối hiệp giảm 1 tầng.</summary>
    [SerializeField] private int weakStacks;

    /// <summary>Sát thương cộng thêm cho đòn tấn công kế tiếp (tiêu thụ sau khi đánh).</summary>
    [SerializeField] private int bonusAttack;

    // Observer Pattern Events (GDD mục 6)
    /// <summary>Sự kiện phát ra khi HP thay đổi: tham số gồm (CurrentHP, MaxHP).</summary>
    public event Action<int, int> OnHPChanged;     // <CurrentHP, MaxHP>

    /// <summary>Sự kiện phát ra khi lượng Giáp thay đổi: tham số là (CurrentShield).</summary>
    public event Action<int> OnShieldChanged;      // <CurrentShield>

    /// <summary>Sự kiện phát ra khi thực thể bị trừ HP trực tiếp: tham số là (DamageAmount).</summary>
    public event Action<int> OnDamageTaken;        // <DamageAmount>

    /// <summary>Sự kiện phát ra khi thực thể được hồi máu thành công: tham số là (HealAmount thực tế).</summary>
    public event Action<int> OnHealed;             // <HealAmount>

    /// <summary>Sự kiện phát ra khi Năng lượng hoặc mức giảm chi phí thay đổi: tham số gồm (CurrentEnergy, MaxEnergy).</summary>
    public event Action<int, int> OnEnergyChanged; // <CurrentEnergy, MaxEnergy>

    /// <summary>Sự kiện phát ra khi bất kỳ hiệu ứng trạng thái nào (Poison/Burn/Stun/Weak/BonusAtk/Energy) thay đổi.</summary>
    public event Action OnStatusChanged;           // Kích hoạt khi Poison/Burn/Stun/Weak/BonusAtk/Energy thay đổi

    /// <summary>Lượng máu hiện tại.</summary>
    public int CurrentHP => currentHP;

    /// <summary>Lượng máu tối đa.</summary>
    public int MaxHP => maxHP;

    /// <summary>Lượng giáp hiện tại.</summary>
    public int CurrentShield => currentShield;

    /// <summary>Lượng Năng lượng hiện tại.</summary>
    public int CurrentEnergy => currentEnergy;

    /// <summary>Lượng Năng lượng tối đa.</summary>
    public int MaxEnergy => maxEnergy;

    /// <summary>Mức giảm chi phí Năng lượng cho kỹ năng tiếp theo.</summary>
    public int NextSkillCostReduction => nextSkillCostReduction;

    /// <summary>Số tầng Độc hiện tại.</summary>
    public int PoisonStacks => poisonStacks;

    /// <summary>Số lượt liên tiếp đang bị dính Độc.</summary>
    public int ConsecutivePoisonTurns => consecutivePoisonTurns;

    /// <summary>Số tầng Thiêu đốt hiện tại.</summary>
    public int BurnStacks => burnStacks;

    /// <summary>Số tầng Choáng hiện tại.</summary>
    public int StunStacks => stunStacks;

    /// <summary>Số tầng Suy yếu hiện tại.</summary>
    public int WeakStacks => weakStacks;

    /// <summary>Sát thương cộng thêm cho đòn đánh kế tiếp.</summary>
    public int BonusAttack => bonusAttack;

    /// <summary>Cờ cho biết có giữ nửa giáp sang lượt sau hay không.</summary>
    public bool RetainHalfShieldNextTurn => retainHalfShieldNextTurn;

    /// <summary>
    /// Khởi tạo lại toàn bộ chỉ số của thực thể đầu trận: xóa mọi trạng thái, đặt năng lượng về 0 và gán HP/Giáp ban đầu.
    /// </summary>
    /// <param name="hp">Máu khởi đầu.</param>
    /// <param name="maximum">Máu tối đa.</param>
    /// <param name="shield">Giáp khởi đầu.</param>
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

    /// <summary>
    /// Gán trực tiếp máu hiện tại và máu tối đa (đảm bảo maxHP >= 1 và currentHP nằm trong [0, maxHP]).
    /// </summary>
    /// <param name="hp">Máu hiện tại mới.</param>
    /// <param name="maximum">Máu tối đa mới.</param>
    public void SetHP(int hp, int maximum)
    {
        maxHP = Mathf.Max(1, maximum);
        currentHP = Mathf.Clamp(hp, 0, maxHP);
    }

    /// <summary>Phát sự kiện OnHPChanged để cập nhật thanh máu và nhãn HP trên UI.</summary>
    public void NotifyHP() => OnHPChanged?.Invoke(currentHP, maxHP);

    /// <summary>Phát toàn bộ các sự kiện chỉ số (HP, Giáp, Năng lượng, Trạng thái) để đồng bộ lại toàn bộ giao diện.</summary>
    public void NotifyAllStats()
    {
        OnHPChanged?.Invoke(currentHP, maxHP);
        OnShieldChanged?.Invoke(currentShield);
        OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);
        OnStatusChanged?.Invoke();
    }

    // ─── Quản lý Thanh Năng Lượng & Chi Phí Kỹ Năng Nhân Vật ───────────────────

    /// <summary>
    /// Tích lũy Năng lượng từ các mặt xúc xắc Năng lượng (Mana Spark, Arcane Surge, Overcharge)
    /// và cộng dồn mức giảm chi phí kỹ năng (nếu có).
    /// </summary>
    /// <param name="amount">Lượng Năng lượng cộng thêm (giới hạn tối đa là maxEnergy).</param>
    /// <param name="skillDiscount">Lượng giảm chi phí Năng lượng cho kỹ năng tiếp theo trong lượt.</param>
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
    /// Tính chi phí Năng lượng thực tế của kỹ năng sau khi trừ giảm giá từ mặt Overcharge (nếu có), tối thiểu bằng 0.
    /// </summary>
    /// <param name="baseCost">Chi phí Năng lượng gốc của kỹ năng.</param>
    /// <returns>Chi phí Năng lượng thực tế cần trả.</returns>
    public int GetEffectiveSkillCost(int baseCost)
    {
        return Mathf.Max(0, baseCost - nextSkillCostReduction);
    }

    /// <summary>
    /// Kiểm tra và tiêu hao Năng lượng để thi triển Kỹ năng Thường hoặc Kỹ năng Tối thượng.
    /// Nếu thành công sẽ đồng thời tiêu thụ toàn bộ hiệu ứng giảm chi phí kỹ năng hiện có.
    /// </summary>
    /// <param name="baseCost">Chi phí Năng lượng gốc của kỹ năng muốn thi triển.</param>
    /// <returns>True nếu đủ Năng lượng và đã trừ thành công; False nếu không đủ.</returns>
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
    /// <param name="rawDamage">Sát thương gốc của đòn đánh hoặc kỹ năng.</param>
    /// <param name="consumeBonusAttack">True để tiêu thụ hết BonusAttack sau khi tính; False nếu chỉ xem trước.</param>
    /// <returns>Lượng sát thương thực tế sẽ gây lên mục tiêu.</returns>
    public int CalculateOutgoingDamage(int rawDamage, bool consumeBonusAttack = true)
    {
        if (rawDamage <= 0) return 0;

        // Cộng dồn sát thương cường hóa (BonusAttack) vào sát thương gốc
        int totalRaw = rawDamage + bonusAttack;
        if (consumeBonusAttack && bonusAttack != 0)
        {
            bonusAttack = 0;
            OnStatusChanged?.Invoke();
        }

        // Nếu đang bị Suy yếu (Weak), giảm 25% sát thương và làm tròn xuống (tối thiểu 1)
        if (weakStacks > 0)
        {
            return Mathf.Max(1, Mathf.FloorToInt(totalRaw * 0.75f));
        }

        return totalRaw;
    }

    /// <summary>
    /// Cho Giáp hấp thụ sát thương trước khi phần dư truyền xuống HP.
    /// </summary>
    /// <param name="damage">Tổng sát thương nhận vào trước khi trừ giáp.</param>
    /// <returns>Phần sát thương còn dư xuyên qua giáp để trừ vào HP.</returns>
    public int AbsorbWithShield(int damage)
    {
        if (currentShield <= 0) return damage;
        // Lượng sát thương bị chặn bằng giá trị nhỏ hơn giữa giáp hiện có và sát thương vào
        int absorbed = Mathf.Min(currentShield, damage);
        currentShield -= absorbed;
        OnShieldChanged?.Invoke(currentShield);
        return damage - absorbed;
    }

    /// <summary>
    /// Trừ trực tiếp sát thương vào HP (bỏ qua giáp), phát sự kiện OnDamageTaken và cập nhật HP.
    /// </summary>
    /// <param name="damage">Lượng sát thương trừ trực tiếp vào máu.</param>
    public void ApplyDirectDamage(int damage)
    {
        currentHP = Mathf.Max(0, currentHP - damage);
        OnDamageTaken?.Invoke(damage);
        NotifyHP();
    }

    /// <summary>
    /// Hồi máu cho thực thể (nếu đang bị Thiêu đốt sẽ giảm 50% lượng hồi, tối thiểu 1).
    /// </summary>
    /// <param name="amount">Lượng máu gốc dự kiến hồi.</param>
    /// <returns>Lượng máu thực tế đã được hồi thêm (không vượt quá maxHP).</returns>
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
    /// <param name="amount">Lượng giáp cộng thêm.</param>
    /// <param name="retainHalf">Tham số giữ tương thích chữ ký cũ (không còn tác dụng vì giáp được giữ 100%).</param>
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

        // Đếm số lượt liên tiếp còn mang Độc; nếu đã hết Độc thì đặt lại về 0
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

    /// <summary>
    /// Cộng thêm số tầng Độc (Poison) và phát sự kiện cập nhật trạng thái.
    /// </summary>
    /// <param name="stacks">Số tầng Độc cộng thêm (bỏ qua nếu &lt;= 0).</param>
    public void AddPoison(int stacks)
    {
        if (stacks <= 0) return;
        poisonStacks += stacks;
        OnStatusChanged?.Invoke();
    }

    /// <summary>
    /// Cộng thêm số tầng Thiêu đốt (Burn) và phát sự kiện cập nhật trạng thái.
    /// </summary>
    /// <param name="stacks">Số tầng Thiêu đốt cộng thêm (bỏ qua nếu &lt;= 0).</param>
    public void AddBurn(int stacks)
    {
        if (stacks <= 0) return;
        burnStacks += stacks;
        OnStatusChanged?.Invoke();
    }

    /// <summary>
    /// Cộng thêm số tầng Choáng (Stun) và phát sự kiện cập nhật trạng thái.
    /// </summary>
    /// <param name="stacks">Số tầng Choáng cộng thêm (mặc định 1, bỏ qua nếu &lt;= 0).</param>
    public void AddStun(int stacks = 1)
    {
        if (stacks <= 0) return;
        stunStacks += stacks;
        OnStatusChanged?.Invoke();
    }

    /// <summary>
    /// Cộng thêm số tầng Suy yếu (Weak) và phát sự kiện cập nhật trạng thái.
    /// </summary>
    /// <param name="stacks">Số tầng Suy yếu cộng thêm (bỏ qua nếu &lt;= 0).</param>
    public void AddWeak(int stacks)
    {
        if (stacks <= 0) return;
        weakStacks += stacks;
        OnStatusChanged?.Invoke();
    }

    /// <summary>
    /// Cộng (hoặc trừ) sát thương cường hóa cho đòn đánh kế tiếp.
    /// </summary>
    /// <param name="amount">Giá trị thay đổi BonusAttack (bỏ qua nếu bằng 0).</param>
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
    /// <returns>Số tầng Độc trước khi bị xóa.</returns>
    public int ClearPoison()
    {
        int prev = poisonStacks;
        poisonStacks = 0;
        consecutivePoisonTurns = 0;
        OnStatusChanged?.Invoke();
        return prev;
    }

    /// <summary>
    /// Xóa sạch tất cả hiệu ứng trạng thái (bao gồm cả debuff và BonusAttack) về 0.
    /// </summary>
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
    /// Kiểm tra và tiêu thụ 1 tầng Choáng (Stun) ở pha EnemyExecution hoặc đầu lượt người chơi (GDD 3.4).
    /// </summary>
    /// <returns>True nếu thực thể đang bị Choáng và phải bỏ qua lượt; ngược lại False.</returns>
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
    /// Xử lý cuối mỗi Round (RoundEnd - GDD 3.3 &amp; 3.4):
    /// - Kích hoạt Độc (Poison: trừ máu trực tiếp, giảm 1 stack).
    /// - Kích hoạt Thiêu đốt (Burn: trừ máu trực tiếp, giảm 1 stack).
    /// - Giảm 1 stack Suy yếu (Weak) nếu có.
    /// </summary>
    /// <param name="applyDirectDamage">Hàm callback thực thi việc trừ máu trực tiếp (để BattleEntity xử lý sự kiện chết/popup).</param>
    /// <returns>Tổng lượng sát thương theo thời gian (Độc + Thiêu đốt) đã gây ra.</returns>
    public int ProcessRoundEndStatuses(Action<int> applyDirectDamage)
    {
        return ProcessRoundEndStatuses(applyDirectDamage, out _, out _);
    }

    /// <summary>
    /// Phiên bản chi tiết của xử lý cuối hiệp (RoundEnd): trả riêng sát thương Độc và sát thương Thiêu đốt đã gây ra
    /// để lớp UI hiển thị chữ bay (Floating Text) tương ứng.
    /// </summary>
    /// <param name="applyDirectDamage">Hàm callback thực thi trừ máu xuyên giáp.</param>
    /// <param name="poisonDmgDealt">Trả ra lượng sát thương Độc đã gây ra.</param>
    /// <param name="burnDmgDealt">Trả ra lượng sát thương Thiêu đốt đã gây ra.</param>
    /// <returns>Tổng sát thương theo thời gian (poisonDmgDealt + burnDmgDealt).</returns>
    public int ProcessRoundEndStatuses(Action<int> applyDirectDamage, out int poisonDmgDealt, out int burnDmgDealt)
    {
        poisonDmgDealt = 0;
        burnDmgDealt = 0;

        // 1. Kích hoạt Độc nếu thực thể còn sống và có tầng Độc
        if (poisonStacks > 0 && currentHP > 0)
        {
            int poisonDmg = poisonStacks;
            poisonStacks = Mathf.Max(0, poisonStacks - 1);
            if (poisonStacks <= 0)
            {
                consecutivePoisonTurns = 0;
            }
            poisonDmgDealt = poisonDmg;
            applyDirectDamage(poisonDmg);
        }

        // 2. Kích hoạt Thiêu đốt nếu thực thể vẫn còn sống sau sát thương Độc
        if (burnStacks > 0 && currentHP > 0)
        {
            int burnDmg = burnStacks;
            burnStacks = Mathf.Max(0, burnStacks - 1);
            burnDmgDealt = burnDmg;
            applyDirectDamage(burnDmg);
        }

        // 3. Giảm 1 tầng Suy yếu vào cuối hiệp
        if (weakStacks > 0)
        {
            weakStacks = Mathf.Max(0, weakStacks - 1);
        }

        // 4. Xóa hiệu ứng giảm giá kỹ năng của lượt hiện tại và thông báo cập nhật UI
        ResetTurnSkillDiscount();
        OnStatusChanged?.Invoke();
        return poisonDmgDealt + burnDmgDealt;
    }

    /// <summary>
    /// Chụp lại toàn bộ trạng thái hiện tại của thực thể thành một cấu trúc EntityStateSnapshot để phục vụ Undo.
    /// </summary>
    /// <returns>Bản chụp đầy đủ các chỉ số HP, Giáp, Năng lượng và hiệu ứng trạng thái.</returns>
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

    /// <summary>
    /// Khôi phục toàn bộ chỉ số của thực thể từ một bản chụp EntityStateSnapshot trước đó (khi người chơi Undo).
    /// </summary>
    /// <param name="snapshot">Bản chụp trạng thái cần phục hồi.</param>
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