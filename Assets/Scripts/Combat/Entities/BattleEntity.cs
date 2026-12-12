using System; // Cung cấp delegate Action, Action<T> và StringComparison để so sánh tên GameObject.
using UnityEngine; // Thư viện lõi Unity: cung cấp MonoBehaviour, SerializeField, Mathf và FindAnyObjectByType.

/// <summary>
/// Component MonoBehaviour đại diện cho một thực thể tham chiến (Hiệp Sĩ hoặc Quái Vật) trong scene.
/// Làm cầu nối giữa mô hình dữ liệu BattleEntityModel với vòng đời Unity, phản hồi UI/âm thanh ("Finish Him"),
/// đồng bộ máu về GameManager và xử lý kết thúc trận dự phòng.
/// </summary>
public class BattleEntity : MonoBehaviour
{
    /// <summary>Mô hình dữ liệu chiến đấu lõi chứa toàn bộ chỉ số và quy tắc toán học.</summary>
    [SerializeField] private BattleEntityModel model = new BattleEntityModel();

    /// <summary>Máu tối đa của thực thể (ủy quyền tới BattleEntityModel).</summary>
    public int maxHP { get => model.maxHP; set => model.maxHP = value; }

    /// <summary>Năng lượng tối đa của thực thể (ủy quyền tới BattleEntityModel).</summary>
    public int maxEnergy { get => model.maxEnergy; set => model.maxEnergy = value; }

    /// <summary>Ngưỡng máu kích hoạt hiệu ứng/popup "Finish Him" khi Quái vật sắp bị hạ gục.</summary>
    private const int FinishHimHpThreshold = 5;

    /// <summary>Cờ đánh dấu hiệu ứng "Finish Him" đã được kích hoạt trong đợt tụt máu hiện tại hay chưa.</summary>
    private bool finishHimTriggered;

    /// <summary>Sự kiện phát ra khi HP thay đổi (CurrentHP, MaxHP).</summary>
    public event Action<int, int> OnHPChanged
    {
        add => model.OnHPChanged += value;
        remove => model.OnHPChanged -= value;
    }

    /// <summary>Sự kiện phát ra khi Giáp thay đổi (CurrentShield).</summary>
    public event Action<int> OnShieldChanged
    {
        add => model.OnShieldChanged += value;
        remove => model.OnShieldChanged -= value;
    }

    /// <summary>Sự kiện phát ra khi thực thể nhận sát thương trừ trực tiếp vào máu.</summary>
    public event Action<int> OnDamageTaken
    {
        add => model.OnDamageTaken += value;
        remove => model.OnDamageTaken -= value;
    }

    /// <summary>Sự kiện phát ra khi thực thể được hồi máu.</summary>
    public event Action<int> OnHealed
    {
        add => model.OnHealed += value;
        remove => model.OnHealed -= value;
    }

    /// <summary>Sự kiện phát ra khi Năng lượng thay đổi (CurrentEnergy, MaxEnergy).</summary>
    public event Action<int, int> OnEnergyChanged
    {
        add => model.OnEnergyChanged += value;
        remove => model.OnEnergyChanged -= value;
    }

    /// <summary>Sự kiện phát ra khi các hiệu ứng trạng thái của thực thể thay đổi.</summary>
    public event Action OnStatusChanged
    {
        add => model.OnStatusChanged += value;
        remove => model.OnStatusChanged -= value;
    }

    /// <summary>Máu hiện tại của thực thể.</summary>
    public int CurrentHP => model.CurrentHP;

    /// <summary>Máu tối đa của thực thể.</summary>
    public int MaxHP => model.MaxHP;

    /// <summary>Lượng giáp hiện tại.</summary>
    public int CurrentShield => model.CurrentShield;

    /// <summary>Lượng Năng lượng hiện tại.</summary>
    public int CurrentEnergy => model.CurrentEnergy;

    /// <summary>Lượng Năng lượng tối đa.</summary>
    public int MaxEnergy => model.MaxEnergy;

    /// <summary>Mức giảm chi phí Năng lượng cho kỹ năng tiếp theo.</summary>
    public int NextSkillCostReduction => model.NextSkillCostReduction;

    /// <summary>Số tầng Độc hiện tại.</summary>
    public int PoisonStacks => model.PoisonStacks;

    /// <summary>Số lượt liên tiếp đang bị dính Độc.</summary>
    public int ConsecutivePoisonTurns => model.ConsecutivePoisonTurns;

    /// <summary>Số tầng Thiêu đốt hiện tại.</summary>
    public int BurnStacks => model.BurnStacks;

    /// <summary>Số tầng Choáng hiện tại.</summary>
    public int StunStacks => model.StunStacks;

    /// <summary>Số tầng Suy yếu hiện tại.</summary>
    public int WeakStacks => model.WeakStacks;

    /// <summary>Sát thương cộng thêm cho đòn kế tiếp.</summary>
    public int BonusAttack => model.BonusAttack;

    /// <summary>Cờ bảo lưu nửa giáp sang lượt sau.</summary>
    public bool RetainHalfShieldNextTurn => model.RetainHalfShieldNextTurn;

    /// <summary>
    /// Hàm vòng đời Unity: nếu đây là Hiệp Sĩ và máu hiện tại chưa được khởi tạo (&lt;= 0),
    /// tự động gán đầy maxHP và thông báo cập nhật UI.
    /// </summary>
    private void Start()
    {
        if (!IsEnemyEntity() && CurrentHP <= 0)
        {
            model.SetHP(maxHP, maxHP);
            ResetFinishHimState();
            NotifyAllStats();
        }
    }

    /// <summary>
    /// Xác định thực thể này có phải là Quái Vật hay không dựa trên tên GameObject (chứa từ "Enemy", không phân biệt hoa thường).
    /// </summary>
    /// <returns>True nếu là Quái Vật; False nếu là Hiệp Sĩ.</returns>
    public bool IsEnemyEntity()
    {
        return gameObject.name.IndexOf("Enemy", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>
    /// Khởi tạo thông số cho Enemy từ EnemyData hoặc khởi tạo Player đầu trận từ GameManager.
    /// </summary>
    /// <param name="data">Dữ liệu quái vật (null nếu khởi tạo Hiệp Sĩ).</param>
    /// <param name="maxHpOverride">Ghi đè máu tối đa nếu &gt; 0.</param>
    /// <param name="startingShieldOverride">Ghi đè giáp khởi đầu nếu &gt;= 0.</param>
    public void Initialize(EnemyData data, int maxHpOverride = -1, int startingShieldOverride = -1)
    {
        // Xác định máu tối đa ưu tiên theo: override -> EnemyData -> maxHP hiện tại
        int maximum = maxHpOverride > 0 ? maxHpOverride : (data != null && data.maxHP > 0 ? data.maxHP : maxHP);
        int hp = maximum;

        // Nếu là Hiệp Sĩ và không có override, lấy HP bảo lưu từ GameManager
        if (data == null && maxHpOverride <= 0 && GameManager.Instance != null && !IsEnemyEntity())
        {
            maximum = GameManager.Instance.playerMaxHP;
            hp = Mathf.Clamp(GameManager.Instance.playerCurrentHP, 1, maximum);
        }

        // Xác định giáp khởi đầu theo override hoặc EnemyData
        int startingShield = startingShieldOverride >= 0 ? startingShieldOverride : (data != null ? data.startingShield : 0);
        model.Initialize(hp, maximum, startingShield);
        ResetFinishHimState();
        NotifyAllStats();
    }

    /// <summary>
    /// Gán trực tiếp HP và MaxHP cho thực thể, đặt lại trạng thái "Finish Him" và thông báo UI.
    /// </summary>
    /// <param name="hp">Máu hiện tại mới.</param>
    /// <param name="max">Máu tối đa mới.</param>
    public void SetHP(int hp, int max)
    {
        model.SetHP(hp, max);
        ResetFinishHimState();
        model.NotifyHP();
    }

    /// <summary>
    /// Đồng bộ lại cờ finishHimTriggered dựa trên lượng máu hiện tại (tránh kích hoạt sai khi khởi tạo hoặc Undo).
    /// </summary>
    private void ResetFinishHimState()
    {
        finishHimTriggered = CurrentHP > 0 && CurrentHP < FinishHimHpThreshold;
    }

    /// <summary>
    /// Nhận sát thương thường (đi qua Giáp hấp thụ trước, phần dư mới trừ trực tiếp vào HP).
    /// </summary>
    /// <param name="damage">Lượng sát thương nhận vào.</param>
    /// <param name="triggerDefeatCallback">True để cho phép gọi fallback GameManager.OnEnemyDefeated nếu quái chết.</param>
    public void TakeDamage(int damage, bool triggerDefeatCallback = true)
    {
        if (damage <= 0 || !IsAlive()) return;
        TakeDirectDamage(model.AbsorbWithShield(damage), triggerDefeatCallback);
    }

    /// <summary>
    /// Nhận sát thương xuyên giáp (trừ thẳng vào HP), kiểm tra popup "Finish Him", đồng bộ HP Hiệp Sĩ
    /// và kích hoạt callback chiến thắng dự phòng nếu không có SimpleCombatManager trong scene.
    /// </summary>
    /// <param name="directDamage">Lượng sát thương trừ trực tiếp vào HP.</param>
    /// <param name="triggerDefeatCallback">True để cho phép gọi fallback khi Quái Vật gục.</param>
    public void TakeDirectDamage(int directDamage, bool triggerDefeatCallback = true)
    {
        if (directDamage <= 0 || !IsAlive()) return;
        model.ApplyDirectDamage(directDamage);
        CheckAndTriggerFinishHim();

        SyncPlayerHPToGameManager();

        // Chế độ dự phòng: chỉ gọi trực tiếp GameManager.OnEnemyDefeated khi scene không có SimpleCombatManager
        if (CurrentHP <= 0 && IsEnemyEntity() && triggerDefeatCallback)
        {
            if (GameManager.Instance != null && FindAnyObjectByType<SimpleCombatManager>() == null)
            {
                GameManager.Instance.OnEnemyDefeated();
            }
        }
    }

    /// <summary>
    /// Kiểm tra ngưỡng máu của Quái Vật để bật/tắt popup và âm thanh "Finish Him".
    /// Chỉ kích hoạt 1 lần khi máu tụt vào khoảng (0, FinishHimHpThreshold).
    /// </summary>
    private void CheckAndTriggerFinishHim()
    {
        if (!IsEnemyEntity()) return;

        // Nếu quái đã chết hoặc máu vẫn trên ngưỡng an toàn thì ẩn popup
        if (CurrentHP <= 0 || CurrentHP >= FinishHimHpThreshold)
        {
            if (CurrentHP >= FinishHimHpThreshold)
            {
                finishHimTriggered = false;
            }
            FinishHimPopupUI.HideIfActive();
            return;
        }

        // Lần đầu tụt dưới ngưỡng: phát âm thanh và hiện popup "Finish Him"
        if (!finishHimTriggered)
        {
            finishHimTriggered = true;
            AudioManager.ResolveInstance().PlayFinishHim();
            FinishHimPopupUI.ShowOnActiveCanvas();
        }
    }

    /// <summary>
    /// Hồi máu cho thực thể, tự động ẩn popup "Finish Him" nếu máu vượt lại ngưỡng, rồi đồng bộ UI và GameManager.
    /// </summary>
    /// <param name="amount">Lượng máu gốc dự kiến hồi.</param>
    /// <returns>Lượng máu thực tế đã hồi thêm.</returns>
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

    /// <summary>Phát toàn bộ sự kiện chỉ số ra UI.</summary>
    public void NotifyAllStats() => model.NotifyAllStats();

    /// <summary>Cộng Năng lượng và mức giảm chi phí kỹ năng (ủy quyền tới model).</summary>
    /// <param name="amount">Lượng Năng lượng cộng thêm.</param>
    /// <param name="skillDiscount">Mức giảm chi phí kỹ năng kế tiếp.</param>
    public void AddEnergy(int amount, int skillDiscount = 0) => model.AddEnergy(amount, skillDiscount);

    /// <summary>Tính chi phí Năng lượng thực tế sau khi áp dụng giảm giá.</summary>
    /// <param name="baseCost">Chi phí gốc của kỹ năng.</param>
    /// <returns>Chi phí Năng lượng thực tế.</returns>
    public int GetEffectiveSkillCost(int baseCost) => model.GetEffectiveSkillCost(baseCost);

    /// <summary>Thử tiêu hao Năng lượng để thi triển kỹ năng.</summary>
    /// <param name="baseCost">Chi phí gốc của kỹ năng.</param>
    /// <returns>True nếu đủ Năng lượng và đã trừ thành công.</returns>
    public bool TrySpendEnergyForSkill(int baseCost) => model.TrySpendEnergyForSkill(baseCost);

    /// <summary>Đặt lại hiệu ứng giảm giá kỹ năng của lượt hiện tại.</summary>
    public void ResetTurnSkillDiscount() => model.ResetTurnSkillDiscount();

    /// <summary>Tính sát thương đầu ra thực tế (áp dụng BonusAttack và Weak).</summary>
    /// <param name="rawDamage">Sát thương gốc.</param>
    /// <param name="consumeBonusAttack">True để tiêu thụ BonusAttack.</param>
    /// <returns>Sát thương thực tế gây ra.</returns>
    public int CalculateOutgoingDamage(int rawDamage, bool consumeBonusAttack = true) => model.CalculateOutgoingDamage(rawDamage, consumeBonusAttack);

    /// <summary>Cộng Giáp cho thực thể.</summary>
    /// <param name="amount">Lượng giáp cộng thêm.</param>
    /// <param name="retainHalf">Tham số giữ tương thích chữ ký cũ.</param>
    public void AddShield(int amount, bool retainHalf = false) => model.AddShield(amount, retainHalf);

    /// <summary>Cập nhật trạng thái giáp và bộ đếm lượt nhiễm Độc khi bước sang lượt mới.</summary>
    public void ResetShieldForNewTurn() => model.ResetShieldForNewTurn();

    /// <summary>Cộng thêm số tầng Độc.</summary>
    /// <param name="stacks">Số tầng Độc.</param>
    public void AddPoison(int stacks) => model.AddPoison(stacks);

    /// <summary>Cộng thêm số tầng Thiêu đốt.</summary>
    /// <param name="stacks">Số tầng Thiêu đốt.</param>
    public void AddBurn(int stacks) => model.AddBurn(stacks);

    /// <summary>Cộng thêm số tầng Choáng.</summary>
    /// <param name="stacks">Số tầng Choáng (mặc định 1).</param>
    public void AddStun(int stacks = 1) => model.AddStun(stacks);

    /// <summary>Cộng thêm số tầng Suy yếu.</summary>
    /// <param name="stacks">Số tầng Suy yếu.</param>
    public void AddWeak(int stacks) => model.AddWeak(stacks);

    /// <summary>Cộng sát thương cường hóa cho đòn kế tiếp.</summary>
    /// <param name="amount">Lượng sát thương cộng thêm.</param>
    public void AddBonusAttack(int amount) => model.AddBonusAttack(amount);

    /// <summary>Thanh tẩy toàn bộ hiệu ứng bất lợi (Poison, Burn, Weak, Stun).</summary>
    public void Purify() => model.Purify();

    /// <summary>Xóa toàn bộ số tầng Độc và trả về số tầng trước khi xóa.</summary>
    /// <returns>Số tầng Độc đã xóa.</returns>
    public int ClearPoison() => model.ClearPoison();

    /// <summary>Xóa sạch tất cả hiệu ứng trạng thái.</summary>
    public void ClearAllStatuses() => model.ClearAllStatuses();

    /// <summary>Kiểm tra và tiêu thụ 1 tầng Choáng.</summary>
    /// <returns>True nếu thực thể bị Choáng và mất lượt.</returns>
    public bool CheckAndConsumeStun() => model.CheckAndConsumeStun();

    /// <summary>Chụp lại trạng thái hiện tại của thực thể để phục vụ Hoàn tác (Undo).</summary>
    /// <returns>Bản chụp EntityStateSnapshot.</returns>
    public EntityStateSnapshot CaptureSnapshot() => model.CaptureSnapshot();

    /// <summary>
    /// Xử lý toàn bộ hiệu ứng cuối hiệp (Độc, Thiêu đốt, Suy yếu) thông qua callback TakeDirectDamage.
    /// </summary>
    /// <param name="triggerDefeatCallback">True để cho phép gọi fallback kết thúc trận nếu quái chết vì DoT.</param>
    /// <returns>Tổng sát thương theo thời gian đã gây ra.</returns>
    public int ProcessRoundEndStatuses(bool triggerDefeatCallback = true)
    {
        return model.ProcessRoundEndStatuses(damage => TakeDirectDamage(damage, triggerDefeatCallback));
    }

    /// <summary>
    /// Xử lý hiệu ứng cuối hiệp và trả riêng sát thương Độc cùng Thiêu đốt để hiển thị chữ bay.
    /// </summary>
    /// <param name="poisonDmgDealt">Lượng sát thương Độc đã gây ra.</param>
    /// <param name="burnDmgDealt">Lượng sát thương Thiêu đốt đã gây ra.</param>
    /// <param name="triggerDefeatCallback">True để cho phép gọi fallback kết thúc trận.</param>
    /// <returns>Tổng sát thương theo thời gian đã gây ra.</returns>
    public int ProcessRoundEndStatuses(out int poisonDmgDealt, out int burnDmgDealt, bool triggerDefeatCallback = true)
    {
        return model.ProcessRoundEndStatuses(damage => TakeDirectDamage(damage, triggerDefeatCallback), out poisonDmgDealt, out burnDmgDealt);
    }

    /// <summary>
    /// Khôi phục trạng thái thực thể từ bản chụp (Undo), cập nhật lại trạng thái "Finish Him",
    /// đồng bộ HP Hiệp Sĩ về GameManager và phát lại toàn bộ sự kiện UI.
    /// </summary>
    /// <param name="snapshot">Bản chụp trạng thái cần khôi phục.</param>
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

    /// <summary>
    /// Đồng bộ lượng máu hiện tại của Hiệp Sĩ về GameManager để bảo lưu xuyên suốt lượt chơi.
    /// </summary>
    private void SyncPlayerHPToGameManager()
    {
        if (!IsEnemyEntity() && GameManager.Instance != null)
        {
            GameManager.Instance.playerCurrentHP = CurrentHP;
        }
    }

    // Các hàm getter giữ nguyên chữ ký cũ để tương thích 100%
    /// <summary>Kiểm tra thực thể còn sống hay không (CurrentHP &gt; 0).</summary>
    /// <returns>True nếu còn sống.</returns>
    public bool IsAlive() => CurrentHP > 0;

    /// <summary>Lấy máu hiện tại (tương thích chữ ký cũ).</summary>
    /// <returns>Máu hiện tại.</returns>
    public int GetCurrentHP() => CurrentHP;

    /// <summary>Lấy máu tối đa (tương thích chữ ký cũ).</summary>
    /// <returns>Máu tối đa.</returns>
    public int GetMaxHP() => maxHP;

    /// <summary>Lấy lượng giáp hiện tại (tương thích chữ ký cũ).</summary>
    /// <returns>Giáp hiện tại.</returns>
    public int GetCurrentShield() => CurrentShield;
}