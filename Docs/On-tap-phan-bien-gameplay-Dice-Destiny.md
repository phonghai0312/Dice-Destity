# Dice & Destiny — Hướng dẫn đọc code và ôn phản biện gameplay

**Nguyễn Phong Hải · Thành viên số 1.** Theo bảng phân công Word có tên từng thành viên, phần của Hải là gameplay cốt lõi, điều khiển lượt chiến đấu, hành vi quái và điều phối tiến trình. Nếu chỉ có ba phút, hãy chọn **một hiệp đánh với Armored Orc**. Ví dụ này cho thấy cả ba quyết định do code của em xử lý: khi nào người chơi được ra tay, khi nào quái chọn chiêu và trạng thái nào quyết định sát thương thực tế.

## 1. Toàn bộ game trong một phút

Dice & Destiny là game chiến đấu theo lượt kết hợp xây dựng bộ xúc xắc. Hiệp sĩ đi qua ba ải, lần lượt gặp Goblin, Armored Orc và Minotaur. Mỗi hiệp, người chơi nhìn thấy hành động quái dự định thực hiện, gieo xúc xắc rồi quyết định dùng các mặt đang có. Có mặt gây sát thương, tạo giáp, tích năng lượng hoặc gây và giải hiệu ứng. Người chơi còn có thể gieo lại trong giới hạn của hiệp hoặc tiêu năng lượng dùng kỹ năng nhân vật.

Ví dụ, khi biết quái sắp đánh, người chơi có thể lấy giáp để giữ máu. Nếu Orc sắp kích nổ độc thì giữ giáp ít có ích, vì đòn đó trừ thẳng vào máu. Lúc này mặt Thanh tẩy có giá trị hơn. **Gieo xúc xắc tạo lựa chọn ngẫu nhiên, còn dự báo của quái cho người chơi căn cứ để lựa chọn.**

Một **hiệp** gồm lượt của hai bên. Một **trận** diễn ra ở một ải và gồm nhiều hiệp. Một **lượt chơi** (*run*) có thể kéo dài qua cả ba ải. Sau một ải thường, game giữ máu còn lại, mở ải tiếp và mở thêm một ô mặt trên mỗi viên còn ô khóa. Bản đồ và xưởng rèn là nơi người chơi tiếp tục hành trình và điều chỉnh bộ xúc xắc. Thắng ải cuối kết thúc hành trình.

## 2. Mở file nào trước?

Bắt đầu ngay ở **bước 1**. Trong IDE, dùng chức năng tìm kiếm theo tên hàm ở cột giữa. Khi đọc xong một hàng, thử trả lời câu ở cột cuối trước khi mở file tiếp theo.

| Thứ tự | File và chỗ cần tìm | Đọc đến khi trả lời được |
|---|---|---|
| 1 | [SimpleCombatManager.cs](../Assets/Scripts/Combat/Flow/SimpleCombatManager.cs) · `CombatPhase` → `Start` → `BeginRoundCoroutine` → `ExecuteEnemyAndRoundEndCoroutine` | Ai mở hiệp, nhường lượt và kết thúc hiệp? |
| 2 | [EnemyIntentStep.cs](../Assets/Scripts/Combat/Enemies/EnemyIntentStep.cs) → [EnemyData.cs](../Assets/Scripts/Combat/Enemies/EnemyData.cs) → [EnemyIntentSelector.cs](../Assets/Scripts/Combat/Enemies/EnemyIntentSelector.cs) · `Select` | Một chiêu dự báo chứa gì? Ai chọn chiêu cho hiệp hiện tại? |
| 3 | [BattleEntity.cs](../Assets/Scripts/Combat/Entities/BattleEntity.cs) · `TakeDamage`, `TakeDirectDamage` → [BattleEntityModel.cs](../Assets/Scripts/Combat/Entities/BattleEntityModel.cs) · `AbsorbWithShield`, `ProcessRoundEndStatuses` | Khi bị đánh, máu, giáp và số tầng hiệu ứng thay đổi ở đâu? |
| 4 | [SimpleCombatManager.PlayerActions.cs](../Assets/Scripts/Combat/Actions/SimpleCombatManager.PlayerActions.cs) · `TryUseDiceFromDrag`, `UndoLastDiceAction` → [CombatDiceTray.cs](../Assets/Scripts/Combat/Actions/CombatDiceTray.cs) | Game dùng mặt vừa gieo thế nào và nhớ ô nào đã tiêu bằng cách nào? |
| 5 | [CombatCommandRecord.cs](../Assets/Scripts/Combat/History/CombatCommandRecord.cs) → [EntityStateSnapshot.cs](../Assets/Scripts/Combat/History/EntityStateSnapshot.cs) → [CommandManager.cs](../Assets/Scripts/Combat/History/CommandManager.cs) | Bấm Z thì cần lấy lại những dữ liệu gì? |
| 6 | [GameManager.cs](../Assets/Scripts/Run/GameManager.cs) · `StartNewRun` → [GameManager.Progression.cs](../Assets/Scripts/Run/GameManager.Progression.cs) · `CompleteStage` | Khi trận kết thúc, dữ liệu nào phải sống tiếp sang ải sau? |

Hai tên dễ nhầm khi mở dự án: `SimpleCombatManager.PlayerActions.cs` dùng từ khóa `partial`, nghĩa là các hàm trong đó thuộc cùng lớp `SimpleCombatManager`. Còn [CombatController.cs](../Assets/Scripts/Combat/Flow/CombatController.cs) là luồng dự phòng khi scene thiếu bộ điều phối chính. Để lần theo trận thông thường, bắt đầu từ `SimpleCombatManager.Start()`.

## 3. Cơ chế quan trọng nhất — Một hiệp chạy như thế nào?

Trong `Start()`, Unity gọi phần chuẩn bị trận. Tìm ba mốc: đăng ký nhận sự kiện từ nhân vật, nạp dữ liệu ải, rồi khởi chạy coroutine mở hiệp. Sau đó theo dõi **một biến** là `currentPhase`. Mỗi lần thấy phép gán cho biến này, hãy tự hỏi “từ giờ ai được hành động?”.

| Pha | Kịch bản trên màn hình và dấu mốc trong code |
|---|---|
| `RoundStart` | `BeginRoundCoroutine` tăng số hiệp, cập nhật trạng thái đầu hiệp của hai bên, làm mới lịch sử Undo và lượt gieo lại. Nó gọi `EnemyIntentSelector.Select` rồi đưa chiêu dự báo lên HUD. |
| `PlayerRoll` | Game gieo các viên. Dòng `yield return StartCoroutine(RollAllDiceCoroutine(false))` buộc luồng mở hiệp chờ gieo xong. Nếu hiệp sĩ đang choáng ở đầu hiệp, game tiêu một tầng choáng và đi thẳng sang lượt quái. |
| `PlayerAction` | Game mở thao tác. Người chơi có thể dùng mặt vừa gieo, gieo lại nếu còn lượt, dùng kỹ năng nếu đủ điều kiện hoặc kết thúc lượt. |
| `EnemyExecution` | Khi bấm kết thúc lượt, `ExecuteEndTurnSequence` giải quyết lần lượt các viên **đã chọn nhưng chưa dùng**. Nếu quái còn sống, game đóng lịch sử Undo và thực hiện chiêu đã báo. Quái đang choáng sẽ tiêu một tầng choáng và bỏ hành động. |
| `RoundEnd` | Game xử lý trạng thái cuối hiệp của quái trước. Nếu trận còn tiếp tục, game xử lý phía người chơi rồi mới mở hiệp kế. |

**Nếu thầy hỏi “sao gọi là 5 pha mà enum có 6 giá trị?”** Năm pha trên tạo thành vòng lặp. `CombatOver` là trạng thái kết thúc khi một bên bị hạ. Ví dụ, người chơi hạ quái bằng viên cuối cùng thì game có thể kết thúc ngay trong pha hành động.

**Nếu thầy hỏi “đã có pha rồi, sao còn cần coroutine?”** Pha trả lời *được phép làm gì*. Coroutine điều phối *việc nào phải xong trước việc nào*. Khi gieo, game chờ hiệu ứng và kết quả trước khi mở thao tác. Tìm `CanInteractWithDiceSlot` để thấy game còn kiểm tra pha, cờ `isAnimating` và trạng thái ô ngay tại nơi nhận thao tác.

## 4. Cơ chế nên demo — Vì sao Orc có thể đổi cách đánh?

Đọc theo đường đi **dữ liệu quái → chọn chiêu → người chơi phản ứng → thực thi chiêu**.

1. Mở [asset Armored Orc](../Assets/ScriptableObjects/Enemies/Stage2_Orc.asset). Orc có 35 máu và 5 giáp ban đầu. `EnemyData` là kiểu dữ liệu cấu hình quái. `EnemyIntentStep` biểu diễn một bước hành động, gồm loại chiêu và các giá trị để thực thi.
2. Trong `EnemyIntentSelector.Select`, game xét điều kiện nổ độc trước. Nếu không chọn chiêu đặc biệt, game lấy bước từ chu kỳ riêng của quái, nếu có, hoặc dùng chu kỳ mặc định. Công thức `(số hiệp - 1) % độ dài chu kỳ` giúp quay về đầu danh sách. Với chu kỳ ba bước, hiệp 1 và hiệp 4 đều lấy bước đầu.
3. Trong `TryRollPoisonDetonationIntent`, mục tiêu cần đang có **ít nhất 2 tầng độc** và đã **bắt đầu ít nhất 2 hiệp liên tiếp khi còn độc**. Đây là hai biến riêng. Đủ điều kiện mới xét xác suất: 2 tầng là 45%, 3 tầng là 60%, từ 4 tầng là 75%. Đủ ngưỡng vẫn có thể ra chiêu thông thường.
4. Quay về [EnemyIntentExecutor.cs](../Assets/Scripts/Combat/Enemies/EnemyIntentExecutor.cs), hàm `Execute`, tìm `case EnemyIntentType.DetonatePoison`. Khi ra đòn, Orc đọc lại số tầng độc hiện tại. Nếu còn độc, sát thương bằng số lớn hơn giữa 4 và hai lần số tầng. Nếu đã hết độc, sát thương là 2. Đòn đánh xuyên giáp và sau đó xóa độc.

**Tình huống phản biện.** Giả sử đầu hiệp người chơi có 3 tầng độc, đủ số hiệp nhiễm liên tiếp và Orc đã chọn nổ độc. Nếu giữ nguyên, người chơi mất 6 máu do đòn này. Nếu dùng Thanh tẩy trước khi kết thúc lượt, người chơi mất 2 máu. Orc vẫn thực hiện cùng loại chiêu. Thứ thay đổi là dữ liệu mà chiêu đọc lúc ra đòn. Đây là lý do người chơi cần thấy dự báo **trước** khi dùng xúc xắc.

## 5. Máu, giáp và hiệu ứng — Theo dấu một đòn đánh

Giả sử hiệp sĩ có **20 máu, 3 giáp** và bị đánh thường **5 sát thương** sau khi đã tính các bổ trợ của bên đánh. Bắt đầu ở `BattleEntity.TakeDamage`, rồi đi vào `BattleEntityModel.AbsorbWithShield`. Giáp hấp thụ 3, phần còn lại là 2. Kết quả là **18 máu, 0 giáp**. Nếu thay bằng 5 sát thương trực tiếp qua `TakeDirectDamage`, kết quả từ cùng trạng thái ban đầu là **15 máu, 3 giáp**.

- **Giáp qua hiệp.** Dù hàm có tên `ResetShieldForNewTurn`, hãy đọc phần thân: giáp hiện có được giữ lại. Hàm này còn tăng `consecutivePoisonTurns` nếu đầu hiệp nhân vật vẫn mang độc.
- **Độc và thiêu đốt.** Trong `ProcessRoundEndStatuses`, mỗi hiệu ứng gây sát thương trực tiếp bằng số tầng hiện tại rồi số tầng còn lại giảm một. Ví dụ, còn 3 độc khi kết hiệp thì mất 3 máu, sang lần xử lý sau còn 2 tầng nếu chưa có tác động khác.
- **Tại sao thanh máu biết phải đổi?** Mở [SimpleCombatManager.Setup.cs](../Assets/Scripts/Combat/Flow/SimpleCombatManager.Setup.cs), tìm `RegisterEntityEvents` và tìm `OnHPChanged +=`. Đây là chỗ bộ điều phối đăng ký lắng nghe thay đổi HP. Khi chỉ số thay đổi, phần đã đăng ký nhận được giá trị mới để cập nhật giao diện hoặc xử lý nhân vật hết máu. Đó là ví dụ về mẫu **Observer** trong chính dự án.

Cách nhớ khi thầy chỉ vào hai file: `BattleEntity` là component trên nhân vật trong Unity. `BattleEntityModel` giữ chỉ số và thực hiện phép tính. Muốn giải thích tại sao mất đúng 2 máu, hãy mở phép tính trong model.

## 6. Dùng một viên xúc xắc và hoàn tác bằng Z

Trong `TryUseDiceFromDrag`, theo dấu **một viên vừa dùng**, bắt đầu từ `slotIndex`:

1. Kiểm tra có được thao tác với ô ở thời điểm này không, lấy mặt từ khay và chặn mặt trống.
2. Xác định nhân vật chịu tác dụng. Chụp trạng thái của **cả hiệp sĩ và quái** trước khi áp dụng hiệu ứng.
3. [DiceActionRegistry](../Assets/Scripts/Combat/Actions/Dice/DiceActionRegistry.cs) cung cấp cách xử lý ứng với mặt. Bộ điều phối gọi `CanExecute` để kiểm tra điều kiện, rồi gọi `Execute` nếu hợp lệ. Đây là điểm bàn giao giữa luồng chiến đấu và luật riêng của từng mặt.
4. Ghi hai ảnh chụp cùng chỉ số ô chính và ô phụ đã tiêu, nếu có, vào lịch sử. Đánh dấu viên đã dùng và cập nhật khay.
5. Khi bấm Z, `UndoLastDiceAction` lấy bản ghi mới nhất bằng `TryPopLastDiceAction`, phục hồi hai nhân vật, mở lại các ô liên quan và làm mới giao diện.

**Ví dụ để tự kiểm tra.** Dùng viên tạo giáp, rồi dùng viên chém khiến quái mất máu nhưng vẫn sống. Bấm Z một lần: máu và giáp của quái quay về ngay trước nhát chém, viên chém dùng lại được, giáp do viên đầu tạo vẫn còn. Bấm Z lần hai mới quay về trước lúc tạo giáp. Đây là lý do dùng ngăn xếp (*Stack*): hành động sau cùng được lấy ra trước.

**Nếu thầy hỏi sâu:** Bản ghi hành động đóng vai trò của *Command*, còn `EntityStateSnapshot` đóng vai trò của *Memento* (ảnh chụp trạng thái). Chỉ cộng lại HP sẽ bỏ sót giáp, năng lượng, độc hoặc ô phụ đã tiêu. Phạm vi của Z là các lần dùng mặt đã ghi trong pha hành động. Gieo lại không có bản ghi riêng, và khi nhường lượt cho quái, `CommandManager.EndTurn()` xóa lịch sử.

## 7. Trận kết thúc — Ai giữ kết quả để đi sang ải kế?

Từ `SimpleCombatManager.HandleEnemyDefeated`, tìm lời gọi `gm.CompleteStage(clearedStage, remHP, ...)`, rồi mở `GameManager.CompleteStage`. Hai tham số đầu cho thấy điểm bàn giao: bộ điều phối trận biết **vừa thắng ải nào, còn bao nhiêu máu**. GameManager dùng chúng để ghi tiến trình của cả lượt chơi.

- **Thắng ải thường:** ghi lại HP, cập nhật ải đã qua, chuẩn bị nâng cấp và mở ải tiếp theo. Mỗi viên còn ô khóa được mở thêm một ô.
- **Thắng ải cuối:** đặt `isRunVictory`, dừng ở ải cuối. Điều kiện `clearedStage <= lastClearedStageIndex` giúp một kết quả đã xử lý không phát thưởng lần hai.
- **Vì sao đổi scene vẫn giữ được máu?** `GameManager.Instance` cho các scene truy cập cùng một đối tượng và `DontDestroyOnLoad` giữ đối tượng đó khi nạp scene. `StartNewRun` khởi tạo lại dữ liệu khi bắt đầu một hành trình mới. Có thể mở [GameBootstrap.cs](../Assets/Scripts/Run/GameBootstrap.cs) để xem phần khởi tạo hệ thống.

## 8. Tự luyện phản biện ngay trong IDE

| Thầy có thể hỏi | Cách chứng minh trên code |
|---|---|
| “Bấm kết thúc lượt khi còn viên trên khay thì sao?” | Mở `ExecuteEndTurnSequence`. Chỉ các viên nằm trong `tray.Selected` và chưa dùng mới được thử kích hoạt tự động. Chỉ vào điều kiện dừng khi quái chết. |
| “AI quái có phải chọn ngẫu nhiên hết không?” | Mở `Select`. Chỉ ra nhánh xác suất của Orc trước, rồi chỉ phép chia lấy dư chọn hành động theo chu kỳ. |
| “Sao đã đủ hai tầng độc mà Orc vẫn không nổ?” | Kiểm tra thêm số hiệp liên tiếp còn độc và kết quả lần xét xác suất. Hai tầng ở một thời điểm chưa đủ để kết luận. |
| “Nếu cả hai bên đều sắp chết vì độc cuối hiệp?” | Mở `ExecuteEnemyAndRoundEndCoroutine`. Trạng thái của quái được xử lý trước. Nếu quái chết, nhánh kiểm tra kết thúc luồng trước bước xử lý độc của người chơi. |
| “Vì sao một lần Undo có thể phải mở hai ô?” | Mở `TryUseDiceFromDrag`, tìm `extraConsumedSlot`. Một mặt như Heavy Slash có thể tiêu thêm viên phòng thủ. Khi Undo phải trả cả tài nguyên phụ đó. |
| “Tại sao chia GameManager và SimpleCombatManager?” | Chỉ vào `currentPhase` và `currentRound` của trận, rồi đối chiếu với `playerCurrentHP` và `highestUnlockedStageIndex` của cả hành trình. |

**Bài demo ngắn nhất để tập nói.** Đặt breakpoint ở `BeginRoundCoroutine` ngay sau khi chọn intent, ở `TryUseDiceFromDrag` ngay trước `strategy.Execute(ctx)`, và ở `EnemyIntentExecutor.Execute`. Chạy một hiệp, đọc tên chiêu quái báo, dùng một viên rồi kết thúc lượt. Tại ba điểm dừng, tự trả lời lần lượt: “quái định làm gì?”, “viên này đổi trạng thái của ai?”, “quái thực sự đọc giá trị nào để ra đòn?”. Có thể dùng Goblin để demo trình tự ổn định và dùng ví dụ Orc ở mục 4 để giải thích trường hợp có xác suất.

**Câu mở đầu khi bảo vệ:** “Phần em phụ trách điều khiển thứ tự một hiệp và hành vi của quái. Em xin minh họa bằng ải Orc. Đầu hiệp game chọn và báo chiêu, sau đó mới cho em dùng xúc xắc. Nếu Orc báo kích nổ độc, quyết định dùng Thanh tẩy ngay trong hiệp sẽ thay đổi lượng máu mất. Em sẽ chỉ hai chỗ trong code: nơi chọn chiêu và nơi thực thi chiêu.”
