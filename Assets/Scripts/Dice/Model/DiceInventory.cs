using UnityEngine; // Cung cấp thuộc tính Tooltip và hàm Debug.Log của Unity
using System.Collections.Generic; // Cung cấp lớp List<T> để lưu trữ danh sách xúc xắc và mặt xúc xắc

/// <summary>
/// Quản lý toàn bộ kho đồ xúc xắc của người chơi: túi 3 viên xúc xắc đang trang bị,
/// kho mặt dự trữ (Pool) dùng trong Lò Rèn, cùng các quy tắc mở khóa ô, gán mặt và cường hóa gộp mặt.
/// </summary>
[System.Serializable]
public sealed class DiceInventory
{
    /// <summary>
    /// Danh sách các viên xúc xắc lục diện (mỗi viên gồm 6 mặt) hiện đang được người chơi trang bị.
    /// </summary>
    [Tooltip("Túi xúc xắc lục diện (mỗi viên 6 mặt) đang trang bị")]
    public List<DiceInstance> playerDiceBag = new List<DiceInstance>();

    /// <summary>
    /// Kho thư viện các mặt xúc xắc dự trữ của người chơi, dùng để gán đè lên viên xúc xắc hoặc gộp cường hóa trong Lò Rèn.
    /// </summary>
    [Tooltip("Túi mặt xúc xắc dự trữ của người chơi (dùng để rèn đè và cường hóa trong Lò Rèn)")]
    public List<DiceFaceData> playerFacePool = new List<DiceFaceData>();

    /// <summary>
    /// Danh sách phẳng chứa toàn bộ mặt xúc xắc đang có trong túi, giữ lại nhằm đảm bảo tương thích ngược với các hệ thống cũ.
    /// </summary>
    [Tooltip("Danh sách mặt xúc xắc (giữ tương thích ngược)")]
    public List<DiceFaceData> currentDiceFaces = new List<DiceFaceData>();

    /// <summary>
    /// Đảm bảo túi xúc xắc đang trang bị và kho mặt dự trữ luôn được khởi tạo bằng bộ khởi đầu chuẩn nếu đang rỗng hoặc null.
    /// </summary>
    public void EnsureDiceBagInitialized()
    {
        // Nếu túi xúc xắc chưa có dữ liệu -> tạo bộ 3 viên khởi đầu và đồng bộ danh sách tương thích cũ
        if (playerDiceBag == null || playerDiceBag.Count == 0)
        {
            playerDiceBag = DiceCatalog.CreateStarterDiceBag();
            SyncLegacyDiceFaceList();
        }

        // Nếu kho mặt dự trữ (Pool) đang rỗng -> khởi tạo kho dự trữ mặc định cho New Game
        if (playerFacePool == null || playerFacePool.Count == 0)
        {
            playerFacePool = DiceCatalog.CreateStarterReservePool();
        }
    }

    /// <summary>
    /// Đồng bộ lại danh sách phẳng <see cref="currentDiceFaces"/> từ tất cả các mặt hiện có trong <see cref="playerDiceBag"/>.
    /// </summary>
    public void SyncLegacyDiceFaceList()
    {
        if (currentDiceFaces == null)
        {
            currentDiceFaces = new List<DiceFaceData>();
        }
        currentDiceFaces.Clear();

        if (playerDiceBag == null) return;

        // Duyệt qua từng viên xúc xắc và từng ô mặt không null để gom vào danh sách phẳng
        for (int i = 0; i < playerDiceBag.Count; i++)
        {
            DiceInstance die = playerDiceBag[i];
            if (die == null || die.faces == null) continue;
            for (int f = 0; f < die.faces.Length; f++)
            {
                if (die.faces[f] != null)
                {
                    currentDiceFaces.Add(die.faces[f]);
                }
            }
        }
    }

    /// <summary>
    /// Rèn (ghi đè) 1 mặt xúc xắc mới lên vị trí ô mặt chỉ định trên một viên xúc xắc (GDD 3.2: Dice-Crafting).
    /// </summary>
    /// <param name="diceIndex">Chỉ số viên xúc xắc trong <see cref="playerDiceBag"/> (0..2).</param>
    /// <param name="faceSlotIndex">Chỉ số ô mặt trên viên xúc xắc (0..5).</param>
    /// <param name="newFace">Dữ liệu mặt xúc xắc mới cần ghi đè vào ô.</param>
    /// <returns>True nếu thay thế mặt thành công, ngược lại là false.</returns>
    public bool ReplacePlayerDiceFace(int diceIndex, int faceSlotIndex, DiceFaceData newFace)
    {
        EnsureDiceBagInitialized();
        // Kiểm tra tính hợp lệ của mặt mới và chỉ số viên xúc xắc
        if (newFace == null || diceIndex < 0 || diceIndex >= playerDiceBag.Count)
        {
            return false;
        }

        // Thực hiện ghi đè mặt và cập nhật lại danh sách tương thích nếu thành công
        bool replaced = playerDiceBag[diceIndex].ReplaceFace(faceSlotIndex, newFace);
        if (replaced)
        {
            SyncLegacyDiceFaceList();
            Debug.Log($"[GameManager] Rèn thành công: Đè mặt '{newFace.faceName}' ({newFace.valueV}) vào Viên #{diceIndex + 1} - Ô #{faceSlotIndex + 1}");
        }
        return replaced;
    }

    /// <summary>
    /// Mở khóa đồng loạt 1 ô mặt bị khóa đầu tiên trên MỖI viên xúc xắc trong túi (thường gọi sau mỗi màn thắng).
    /// </summary>
    /// <param name="firstUnlockedSlotIndex">Tham số đầu ra trả về chỉ số ô đầu tiên vừa được mở khóa (hoặc -1 nếu không mở được ô nào).</param>
    /// <returns>Tổng số viên xúc xắc vừa được mở thêm mặt mới.</returns>
    public int UnlockOneSlotOnAllDice(out int firstUnlockedSlotIndex)
    {
        firstUnlockedSlotIndex = -1;
        EnsureDiceBagInitialized();

        if (playerDiceBag == null) return 0;

        int unlockedDiceCount = 0;
        // Duyệt từng viên xúc xắc để tìm ô bị khóa đầu tiên và mở khóa
        for (int d = 0; d < playerDiceBag.Count; d++)
        {
            DiceInstance die = playerDiceBag[d];
            if (die == null) continue;

            for (int s = 0; s < DiceInstance.FACES_COUNT; s++)
            {
                if (die.IsSlotLocked(s))
                {
                    die.UnlockSlot(s);
                    // Nếu ô vừa mở chưa có dữ liệu mặt, gán mặc định một mặt Trống (Blank) để tránh null
                    if (die.faces[s] == null)
                    {
                        die.faces[s] = DiceFaceData.CreateRuntimeFace("Trống", DiceFaceType.Special, DiceSkillKind.Blank, 0, DiceFaceRarity.Common, null, null, 1);
                    }
                    // Ghi nhận vị trí ô mở khóa đầu tiên để phục vụ hiển thị thông báo
                    if (firstUnlockedSlotIndex < 0)
                    {
                        firstUnlockedSlotIndex = s;
                    }
                    unlockedDiceCount++;
                    Debug.Log($"[GameManager] Đã mở khóa ô mặt mới: Viên #{d + 1} ({die.diceName}) - Ô #{s + 1}!");
                    break; // Mở khóa đúng 1 mặt trên viên này rồi sang viên kế tiếp
                }
            }
        }

        // Đồng bộ lại danh sách mặt nếu có ít nhất 1 ô được mở khóa
        if (unlockedDiceCount > 0)
        {
            SyncLegacyDiceFaceList();
        }
        return unlockedDiceCount;
    }

    /// <summary>
    /// Hàm giữ tương thích ngược: chuyển tiếp sang mở khóa 1 mặt cho tất cả các viên xúc xắc trong túi.
    /// </summary>
    /// <param name="unlockedDieIndex">Chỉ số viên đại diện được mở khóa (0 nếu có mở khóa, -1 nếu không).</param>
    /// <param name="unlockedSlotIndex">Chỉ số ô mặt đầu tiên vừa được mở khóa.</param>
    /// <returns>True nếu mở khóa được ít nhất 1 ô mặt, ngược lại là false.</returns>
    public bool UnlockNextLockedSlot(out int unlockedDieIndex, out int unlockedSlotIndex)
    {
        int count = UnlockOneSlotOnAllDice(out unlockedSlotIndex);
        unlockedDieIndex = count > 0 ? 0 : -1;
        return count > 0;
    }

    /// <summary>
    /// Thêm 1 mặt xúc xắc mới vào kho mặt dự trữ (<see cref="playerFacePool"/>) của người chơi.
    /// </summary>
    /// <param name="face">Dữ liệu mặt xúc xắc cần thêm vào Pool.</param>
    public void AddFaceToPool(DiceFaceData face)
    {
        if (face == null) return;
        if (playerFacePool == null) playerFacePool = new List<DiceFaceData>();
        playerFacePool.Add(face);
        Debug.Log($"[GameManager] Thêm mặt '{face.faceName}' Lv.{face.level} vào Pool dự trữ (Tổng: {playerFacePool.Count} mặt).");
    }

    /// <summary>
    /// Đếm tổng số mặt thuộc loại kỹ năng <paramref name="kind"/> trên toàn bộ các viên xúc xắc đang trang bị
    /// (chỉ tính các ô đã mở khóa và không phải mặt Trống).
    /// </summary>
    /// <param name="kind">Loại kỹ năng cần đếm.</param>
    /// <returns>Tổng số lượng mặt khớp loại <paramref name="kind"/> trên cả bộ xúc xắc.</returns>
    public int CountTotalFaceKindAcrossAllDice(DiceSkillKind kind)
    {
        if (playerDiceBag == null) return 0;
        int total = 0;
        // Cộng dồn số lượng mặt cùng loại từ từng viên xúc xắc
        for (int d = 0; d < playerDiceBag.Count; d++)
        {
            DiceInstance die = playerDiceBag[d];
            if (die == null) continue;
            total += die.CountFaceKind(kind);
        }
        return total;
    }

    /// <summary>
    /// Gán / Ghi đè 1 mặt xúc xắc từ Pool vào ô mặt của một viên xúc xắc theo đúng bộ quy tắc cân bằng:
    /// - Không thể gán vào ô đang khóa.
    /// - Mỗi loại mặt chỉ được xuất hiện tối đa 2 lần trên cùng 1 viên xúc xắc.
    /// - Mỗi loại mặt chỉ được xuất hiện tối đa 4 lần trên toàn bộ 3 viên xúc xắc.
    /// - Mặt trong Pool KHÔNG BỊ BIẾN MẤT (đóng vai trò thư viện để gán bằng bản sao Clone).
    /// </summary>
    /// <param name="poolIndex">Chỉ số mặt nguồn trong <see cref="playerFacePool"/>.</param>
    /// <param name="dieIndex">Chỉ số viên xúc xắc đích trong <see cref="playerDiceBag"/>.</param>
    /// <param name="slotIndex">Chỉ số ô mặt đích trên viên xúc xắc (0..5).</param>
    /// <param name="errorMessage">Thông báo lỗi chi tiết bằng tiếng Việt nếu gán thất bại, hoặc null nếu thành công.</param>
    /// <returns>True nếu gán mặt thành công, ngược lại là false.</returns>
    public bool EquipFaceFromPoolToDie(int poolIndex, int dieIndex, int slotIndex, out string errorMessage)
    {
        errorMessage = null;
        EnsureDiceBagInitialized();

        // Kiểm tra biên chỉ số của mặt trong Pool
        if (playerFacePool == null || poolIndex < 0 || poolIndex >= playerFacePool.Count)
        {
            errorMessage = "Mặt xúc xắc trong túi không tồn tại.";
            return false;
        }

        // Kiểm tra biên chỉ số của viên xúc xắc đích
        if (playerDiceBag == null || dieIndex < 0 || dieIndex >= playerDiceBag.Count)
        {
            errorMessage = "Viên xúc xắc không hợp lệ.";
            return false;
        }

        DiceInstance die = playerDiceBag[dieIndex];
        DiceFaceData faceToEquip = playerFacePool[poolIndex];

        if (die == null || faceToEquip == null)
        {
            errorMessage = "Dữ liệu xúc xắc hoặc mặt xúc xắc không hợp lệ.";
            return false;
        }

        // Kiểm tra biên chỉ số ô mặt (0..5)
        if (slotIndex < 0 || slotIndex >= DiceInstance.FACES_COUNT)
        {
            errorMessage = "Vị trí ô xúc xắc không hợp lệ.";
            return false;
        }

        // Chặn gán nếu ô đích vẫn đang bị khóa
        if (die.IsSlotLocked(slotIndex))
        {
            errorMessage = "Ô này đang bị khóa! Hãy vượt thêm Ải trên Bản Đồ để mở khóa.";
            return false;
        }

        // Xác định loại kỹ năng hiện tại của ô đích và loại kỹ năng của mặt sắp gán
        DiceFaceData currentFace = die.faces[slotIndex];
        DiceSkillKind currentKind = (currentFace != null) ? currentFace.GetResolvedSkillKind() : DiceSkillKind.Blank;
        DiceSkillKind newKind = faceToEquip.GetResolvedSkillKind();

        // Kiểm tra giới hạn số lượng khi mặt mới không phải mặt Trống
        if (newKind != DiceSkillKind.Blank)
        {
            // 1. Kiểm tra Giới hạn tối đa 2 mặt cùng loại trên 1 viên (bỏ qua nếu đang ghi đè đúng cùng loại)
            int countOnThisDie = die.CountFaceKind(newKind);
            if (currentKind != newKind && countOnThisDie >= 2)
            {
                errorMessage = $"Loại mặt '{faceToEquip.faceName}' đã có {countOnThisDie}/2 mặt trên viên này! (Tối đa 2 mặt cùng loại trên 1 viên xúc xắc)";
                return false;
            }

            // 2. Kiểm tra Giới hạn tối đa 4 mặt cùng loại trên cả 3 viên xúc xắc
            int countAcrossAllDice = CountTotalFaceKindAcrossAllDice(newKind);
            if (currentKind != newKind && countAcrossAllDice >= 4)
            {
                errorMessage = $"Loại mặt '{faceToEquip.faceName}' đã có {countAcrossAllDice}/4 mặt trên toàn bộ bộ xúc xắc! (Tối đa 4 mặt cùng loại trên cả 3 viên)";
                return false;
            }
        }

        // Thực hiện gán / ghi đè mặt mới bằng bản Clone (mặt gốc trong pool KHÔNG biến mất)
        if (!die.ReplaceFace(slotIndex, faceToEquip.Clone()))
        {
            errorMessage = "Không thể thay thế mặt xúc xắc tại ô này.";
            return false;
        }
        SyncLegacyDiceFaceList();
        Debug.Log($"[GameManager] Gán thành công mặt '{faceToEquip.faceName}' Lv.{faceToEquip.level} vào {die.diceName} - Ô #{slotIndex + 1} (Mặt trong pool vẫn được giữ nguyên).");
        return true;
    }

    /// <summary>
    /// Cường hóa (kết hợp) 2 mặt giống nhau về loại và cấp độ trong Pool để tạo ra mặt cấp cao hơn,
    /// đồng thời tự động nâng cấp toàn bộ các mặt cũ tương ứng đang gắn trên cả 3 viên xúc xắc.
    /// </summary>
    /// <param name="indexA">Chỉ số mặt thứ nhất trong <see cref="playerFacePool"/>.</param>
    /// <param name="indexB">Chỉ số mặt thứ hai trong <see cref="playerFacePool"/> (phải khác <paramref name="indexA"/>).</param>
    /// <param name="upgradedFace">Tham số đầu ra trả về dữ liệu mặt mới sau khi nâng cấp (hoặc null nếu thất bại).</param>
    /// <param name="autoUpgradedDiceCount">Tham số đầu ra trả về tổng số ô trên các viên xúc xắc đã được tự động nâng cấp theo.</param>
    /// <returns>True nếu gộp cường hóa thành công, ngược lại là false.</returns>
    public bool MergeFacesInPoolAndUpgradeDice(int indexA, int indexB, out DiceFaceData upgradedFace, out int autoUpgradedDiceCount)
    {
        upgradedFace = null;
        autoUpgradedDiceCount = 0;

        // Xác thực danh sách Pool và 2 chỉ số khác nhau nằm trong giới hạn hợp lệ
        if (playerFacePool == null) return false;
        if (indexA < 0 || indexA >= playerFacePool.Count) return false;
        if (indexB < 0 || indexB >= playerFacePool.Count) return false;
        if (indexA == indexB) return false;

        DiceFaceData faceA = playerFacePool[indexA];
        DiceFaceData faceB = playerFacePool[indexB];

        // Kiểm tra điều kiện có thể gộp giữa hai mặt (cùng loại kỹ năng và cùng cấp độ)
        if (faceA == null || faceB == null) return false;
        if (!faceA.CanMergeWith(faceB)) return false;

        // Lưu lại loại và cấp cũ để quét thay thế đồng bộ trên các viên xúc xắc
        DiceSkillKind oldKind = faceA.GetResolvedSkillKind();
        int oldLevel = faceA.level;

        // Tạo mặt xúc xắc cấp mới từ cặp mặt A và B
        upgradedFace = DiceFaceData.CreateUpgradedFace(faceA, faceB);

        // Gộp trong Pool: Thay indexA bằng mặt nâng cấp, loại bỏ indexB
        playerFacePool[indexA] = upgradedFace;
        playerFacePool.RemoveAt(indexB);

        // Tự động thay thế các mặt cũ tương ứng trên cả 3 viên xúc xắc
        if (playerDiceBag != null)
        {
            for (int d = 0; d < playerDiceBag.Count; d++)
            {
                DiceInstance die = playerDiceBag[d];
                if (die == null || die.faces == null) continue;

                for (int s = 0; s < die.faces.Length; s++)
                {
                    if (die.IsSlotLocked(s)) continue;
                    DiceFaceData currentFace = die.faces[s];
                    if (currentFace != null && currentFace.GetResolvedSkillKind() == oldKind && currentFace.level == oldLevel)
                    {
                        die.faces[s] = upgradedFace.Clone();
                        autoUpgradedDiceCount++;
                    }
                }
            }
        }

        SyncLegacyDiceFaceList();
        Debug.Log($"[GameManager] Cường hóa thành công: {faceA.faceName} + {faceB.faceName} -> {upgradedFace.faceName} Lv.{upgradedFace.level}. Tự động nâng cấp {autoUpgradedDiceCount} mặt trên các viên xúc xắc!");
        return true;
    }

    /// <summary>
    /// Hàm bọc (wrapper) giữ tương thích ngược cho <see cref="MergeFacesInPoolAndUpgradeDice"/> khi không cần số lượng mặt đã tự động nâng cấp.
    /// </summary>
    /// <param name="indexA">Chỉ số mặt thứ nhất trong Pool.</param>
    /// <param name="indexB">Chỉ số mặt thứ hai trong Pool.</param>
    /// <param name="upgradedFace">Tham số đầu ra trả về mặt mới sau khi cường hóa.</param>
    /// <returns>True nếu gộp cường hóa thành công, ngược lại là false.</returns>
    public bool MergeFacesInPool(int indexA, int indexB, out DiceFaceData upgradedFace)
    {
        return MergeFacesInPoolAndUpgradeDice(indexA, indexB, out upgradedFace, out _);
    }
}
