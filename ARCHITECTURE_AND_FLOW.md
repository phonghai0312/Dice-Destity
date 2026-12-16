# KIẾN TRÚC HỆ THỐNG VÀ LUỒNG TƯƠNG TÁC MÃ NGUỒN (ARCHITECTURE & FLOW)
## Dự án: DICE & DESTINY (Unity C#)

Tài liệu này cung cấp sơ đồ cây thư mục, giải thích vai trò của từng file script, mô tả các mẫu thiết kế (Design Patterns) đã áp dụng và giải thích chi tiết luồng hoạt động (Data Flow & Game Loop) tương tác giữa các thành phần trong game.

---

## 1. SƠ ĐỒ CẤU TRÚC THƯ MỤC MÃ NGUỒN (`Assets/Scripts`)

```text
Assets/Scripts/
├── Run/           GameBootstrap, GameManager và tiến trình qua các scene
├── Combat/
│   ├── Flow/      Máy trạng thái theo lượt, khởi tạo và kết thúc trận
│   ├── Entities/  BattleEntity và BattleEntityModel quản lý nhân vật và chỉ số
│   ├── Enemies/   Dữ liệu quái, chiêu dự báo và quy tắc chọn chiêu
│   ├── History/   Snapshot và lịch sử hành động phục vụ Undo
│   ├── Actions/   Khay, luật từng mặt và thao tác trong lượt người chơi
│   ├── Input/     Nhận thao tác kéo và thả
│   ├── View/      Bố cục sàn đấu, HUD, bảng kết quả và phản hồi UI
│   └── Effects/   Hoạt ảnh nhân vật, tia sét và rung camera
├── Dice/          Model/ chứa dữ liệu và túi xúc xắc, View/ hiển thị
├── Forge/         Điều phối xưởng rèn, Input/ kéo thả thẻ, View/ dựng thẻ và bố cục
├── StageMap/      Điều hướng bản đồ, Model/ chứa đường đi, View/ dựng giao diện bản đồ
├── Menus/         MainMenu/, Pause/ và Settings/
├── Audio/         Phát nhạc, tìm clip và tạo âm thanh dự phòng
└── Debug/         GameJuiceTest dùng để thử hiệu ứng
```

### Đường đọc sau refactor

- **Vào ải:** StageMap chọn đích, gọi `GameManager.EnterStage`. [GameManager.Progression.cs](Assets/Scripts/Run/GameManager.Progression.cs) cập nhật tiến trình rồi dùng tên scene trong [GameScenes.cs](Assets/Scripts/Run/GameScenes.cs).
- **Trong trận:** [SimpleCombatManager.Setup.cs](Assets/Scripts/Combat/Flow/SimpleCombatManager.Setup.cs) nối dữ liệu và UI. File chính điều khiển các pha. `EnemyIntentSelector.Select` chọn chiêu, [EnemyIntentExecutor.Execute](Assets/Scripts/Combat/Enemies/EnemyIntentExecutor.cs) áp dụng chiêu khi tới lượt quái.
- **Trang bị tại Forge:** click và kéo thả cùng gọi `ForgeController.EquipPoolFace`, qua GameManager đến `DiceInventory.EquipFaceFromPoolToDie`. StageMap đọc tiến trình và vẽ lại bản đồ khi người chơi quay về.

---

## 2. BẢNG TRA CỨU NHANH TRÁCH NHIỆM CỦA TỪNG FILE CODE

| Tên File | Không gian tên / Lớp chính | Trách nhiệm chính trong hệ thống |
| :--- | :--- | :--- |
| **`GameManager.cs`** | `public class GameManager` | **Trái tim dữ liệu toàn cục (Singleton, DontDestroyOnLoad):** Lưu trữ lượng máu còn lại của người chơi (`playerCurrentHP`), túi 3 viên xúc xắc lục diện (`playerDiceBag`), chỉ số ải hiện tại (`currentStageIndex`). Chịu trách nhiệm chuyển đổi giữa các Scene (`CombatScene`, `TheForge`, `MainMenu`). |
| **`SimpleCombatManager.cs`** | `public class SimpleCombatManager` | **Bộ não điều khiển trận đấu:** Vận hành máy trạng thái 5 pha (`RoundStart` ➔ `PlayerRoll` ➔ `PlayerAction` ➔ `EnemyExecution` ➔ `RoundEnd`). Quản lý lượt re-roll, kết nối sự kiện máu/giáp với UI, điều phối xúc xắc kéo thả và quái vật. |
| **`BattleEntity.cs`** | `public class BattleEntity` | **Mô hình nhân vật chiến đấu:** Đại diện cho Hiệp sĩ hoặc Kẻ địch. Quản lý Máu tối đa, Máu hiện tại, Giáp vỡ (Shield), và các hiệu ứng trạng thái (`Poison`, `Stun`, `Weak`, `BonusAttack`). Phát ra các Observer Events (`OnHPChanged`, `OnShieldChanged`, `OnDamageTaken`, `OnStatusChanged`). |
| **`DiceInstance.cs`, `DiceCatalog.cs`** | `DiceInstance`, `DiceCatalog` | **Cấu trúc thực thể xúc xắc:** Mỗi viên xúc xắc gồm đúng 6 mặt (`DiceFaceData[6]`). Cung cấp túi xúc xắc khởi đầu tiêu chuẩn gồm 3 viên (Tấn công, Phòng thủ, Cân bằng). |
| **`Combat/Actions/Dice/`** | `interface IDiceAction`, `Strategy Classes` | **Triển khai kỹ năng (Strategy Pattern):** Mỗi hành động triển khai giao diện chung. Các file gom hành động theo tấn công, phòng thủ, trạng thái và năng lượng. |
| **`DraggableDice.cs`** | `public class DraggableDice` | **Thao tác kéo thả xúc xắc:** Kế thừa `IBeginDragHandler`, `IDragHandler`, `IEndDragHandler`, `IPointerEnterHandler`. Cho phép kéo xúc xắc từ khay thả vào nhân vật, hoặc hover để xem Tooltip giải thích kỹ năng. |
| **`DropTarget.cs`** | `public class DropTarget` | **Vùng nhận diện kéo thả:** Gắn trên khung hình Hiệp sĩ (`TargetType.Player`) và Kẻ địch (`TargetType.Enemy`). Khi thả xúc xắc vào, gọi ngược lại `SimpleCombatManager.TryUseDiceFromDrag()`. |
| **`CommandManager.cs`** | `public class CommandManager` | **Cơ chế Hoàn tác (Undo):** Lưu ảnh chụp trạng thái (`EntityStateSnapshot`) trước mỗi hành động kéo thả. Khi bấm Undo, khôi phục lại trạng thái máu, giáp và trả lại xúc xắc về khay. |
| **`EnemyData.cs`** | `public class EnemyData (ScriptableObject)` | **Dữ liệu cấu hình quái:** Lưu máu, giáp khởi đầu, ảnh sprite, và chu kỳ ý định (Deterministic Intent Cycle) báo trước nước đi của quái. |
| **`ForgeController.cs`** | `public class ForgeController` | **Giao diện Lò Rèn:** Lấy túi xúc xắc từ `GameManager`, cho người chơi chọn 1 mặt cũ muốn bỏ và chọn 1 mặt thưởng mới nhận được để ghi đè vào xúc xắc. |
| **`MainMenuController.cs`** | `public class MainMenuController` | **Menu chính:** Bắt sự kiện các nút New Game, Continue, Settings, Exit và tương tác với `GameManager`. |

---

## 3. CÁC MẪU THIẾT KẾ (DESIGN PATTERNS) TRỌNG TÂM

### A. Singleton Pattern (`GameManager.cs`)
- Đảm bảo chỉ có duy nhất một thực thể `GameManager` sống xuyên suốt các lần nạp Scene (`DontDestroyOnLoad`).
- Giúp bảo toàn túi xúc xắc đã rèn và lượng máu của người chơi khi di chuyển từ `CombatScene` sang `TheForge` rồi sang ải kế tiếp.

### B. Strategy Pattern (`Combat/Actions/Dice/` và `IDiceAction`)
- Thay vì dùng câu lệnh `switch (diceType)` dài dòng và dễ lỗi, mỗi mặt xúc xắc là một lớp độc lập thực thi interface `IDiceAction`:
  ```csharp
  public interface IDiceAction
  {
      bool CanExecute(DiceActionContext context, out string failReason);
      void Execute(DiceActionContext context);
  }
  ```
- Khi thêm mặt xúc xắc mới, lập trình viên chỉ cần tạo thêm 1 class kế thừa `IDiceAction` mà không cần chỉnh sửa code cũ.

### C. Observer Pattern (Sự kiện tách biệt Logic và Giao diện)
- `BattleEntity` không trực tiếp gọi đến các thanh trượt hay text hiển thị trên UI.
- `BattleEntity` phát ra các sự kiện:
  - `event Action<int, int> OnHPChanged`
  - `event Action<int> OnShieldChanged`
  - `event Action<int> OnDamageTaken`
  - `event Action OnStatusChanged`
- `SimpleCombatManager` và `HUDController` chỉ việc đăng ký lắng nghe (Subscribe) các sự kiện này để cập nhật thanh máu, nảy số sát thương (`FloatingText`), rung màn hình (`CameraShake`) hoặc chạy hoạt ảnh giật lùi (`CharacterSpriteAnimator`).

### D. Command Pattern (`CommandManager.cs`)
- Mỗi lần người chơi dùng xúc xắc, hệ thống chụp lại một bản sao trạng thái (`EntityStateSnapshot`) của cả Người chơi và Quái vật rồi đưa vào `Stack<CombatCommandRecord>`.
- Nếu người chơi đổi ý trước khi bấm **End Turn**, họ có thể bấm **Undo** để quay lại trạng thái trước đó.

---

## 4. LUỒNG HOẠT ĐỘNG TỔNG THỂ (SYSTEM FLOWCHART)

```mermaid
flowchart TD
    subgraph Meta_Loop["1. VÒNG LẶP META-GAME"]
        MM["MainMenu.unity\n(MainMenuController)"] -->|"Bấm New Game"| GM_Init["GameManager.StartNewRun()\n- Cấp 3 viên xúc xắc lục diện\n- Đặt HP = 70, Stage = 1"]
        GM_Init --> CS["CombatScene.unity\n(SimpleCombatManager)"]
        CS -->|"Hạ gục Quái Ải 1 & 2"| FG["TheForge.unity\n(ForgeController)"]
        FG -->|"Rèn xong mặt xúc xắc mới\nStageIndex++"| CS
        CS -->|"Hạ gục Boss Ải 3 (Minotaur)"| WIN["Victory / Thắng trận"]
        CS -->|"HP người chơi <= 0"| LOSE["Defeat / Thua (Permadeath)"]
        WIN --> MM
        LOSE --> MM
    end
```

---

## 5. LUỒNG MÁY TRẠNG THÁI TRẬN CHIẾN (COMBAT TURN LOOP)

Khi một Scene chiến đấu được nạp, `SimpleCombatManager` sẽ điều phối trận đấu qua chu kỳ 5 pha khép kín:

```mermaid
flowchart TD
    P1["PHA 1: RoundStart\n- Reset Giáp người chơi về 0\n- Quái báo trước Ý định (Intent) lượt này\n- Khôi phục 1 lượt Re-roll"] --> P2
    P2["PHA 2: PlayerRoll\n- Tung ngẫu nhiên 3 viên xúc xắc từ túi\n- Người chơi có thể chọn xúc xắc & bấm Re-roll"] --> P3
    P3["PHA 3: PlayerAction\n- Người chơi Kéo xúc xắc thả vào Hiệp sĩ hoặc Quái\n- Thực thi Strategy (IDiceAction)\n- Lưu Snapshot vào Command Stack (cho phép Undo)\n- Bấm nút END TURN để chốt"] --> P4
    P4["PHA 4: EnemyExecution\n- Kiểm tra Choáng (Stun) -> bỏ lượt nếu bị choáng\n- Nếu không choáng -> Quái thực thi đúng Intent đã báo"] --> P5
    P5["PHA 5: RoundEnd\n- Kích hoạt sát thương Độc (Poison) 2 bên\n- Giảm 1 stack Độc\n- Kiểm tra điều kiện Thắng/Thua"]
    P5 -->|"Cả 2 còn sống"| P1
    P5 -->|"Quái HP = 0"| WinStage["Chuyển sang Xưởng Rèn (The Forge)"]
    P5 -->|"Hiệp sĩ HP = 0"| GameOver["Kết thúc lượt chạy (Game Over)"]
```

---

## 6. CƠ CHẾ KÉO THẢ VÀ THỰC THI XÚC XẮC (DRAG & DROP PIPELINE)

1. **Bắt đầu kéo (`DraggableDice.OnBeginDrag`):**
   - Kiểm tra `combatManager.CanInteractWithDiceSlot(index)`.
   - Đưa icon xúc xắc lên lớp trên cùng của Canvas, làm mờ nhẹ (`alpha = 0.85f`).
   - Tự động bật vòng sáng gợi ý (Target Ring) ở mục tiêu hợp lệ (Hiệp sĩ nếu là mặt Thủ/Hồi máu, Quái nếu là mặt Tấn công/Độc).
2. **Thả vào mục tiêu (`DropTarget.OnDrop`):**
   - `DropTarget` bắt sự kiện và gửi lệnh về `SimpleCombatManager.TryUseDiceFromDrag(slotIndex, targetType)`.
3. **Kiểm tra tính hợp lệ (`IDiceAction.CanExecute`):**
   - Ví dụ: Không thể dùng đòn `Strike` vào Hiệp sĩ, không thể dùng `Regenerate` vào Quái, hoặc `Heavy Slash` yêu cầu phải có sẵn 1 viên xúc xắc Khiên để tiêu thụ.
4. **Thực thi và Cập nhật (`IDiceAction.Execute`):**
   - Ghi nhận `CombatCommandRecord` vào `CommandManager`.
   - Tính toán sát thương/giáp qua `BattleEntity.TakeDamage()` hoặc `BattleEntity.AddShield()`.
   - Đánh dấu xúc xắc đã sử dụng (`tray.Consume(slotIndex)`).
   - Kích hoạt các Observer Events để giao diện UI tự động nhảy số máu và giật hoạt ảnh.

---

## 7. HƯỚNG DẪN MỞ RỘNG (DÀNH CHO LẬP TRÌNH VIÊN)

### A. Thêm một Mặt Xúc Xắc mới:
1. Mở file [IDiceAction.cs](Assets/Scripts/Combat/Actions/Dice/IDiceAction.cs):
   - Tạo một class mới kế thừa `IDiceAction` (ví dụ: `BurnActionStrategy`).
   - Viết logic kiểm tra mục tiêu trong `CanExecute()` và xử lý sát thương/hiệu ứng trong `Execute()`.
   - Đăng ký class mới vào từ điển `DiceActionRegistry`.
2. Mở Unity Editor:
   - Chuột phải vào thư mục `Assets/ScriptableObjects` ➔ Tạo asset `DiceFaceData` mới.
   - Nhập tên, chọn icon và gán loại mặt vừa tạo.

### B. Thêm một Quái Vật / Ải mới:
1. Chuột phải vào thư mục `Assets/ScriptableObjects` ➔ Tạo mới asset `EnemyData`.
2. Điền thông số: Tên quái, Máu tối đa, Giáp ban đầu, Sprite ảnh quái, Sprite hình nền ải.
3. Trong bảng `Intent Cycle`, thêm các bước hành động theo lượt:
   - Turn 1: Tấn công X sát thương.
   - Turn 2: Tự tăng Y giáp.
   - Turn 3: Tấn công kèm hiệu ứng Độc / Choáng.
4. Kéo asset quái mới vào mảng `stageEnemies` của component `GameManager` trong scene.
