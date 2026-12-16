# Kế hoạch refactor Dice & Destiny

Mục tiêu là giúp nhóm lần theo một lượt chơi từ Menu qua Combat, Forge và StageMap. Bản chuẩn để đối chiếu là mã đang có trong working tree, gồm các chú thích đang chỉnh dở.

| Bước | Thay đổi cấu trúc | Điều cần đối chiếu |
|---|---|---|
| 1 | Đưa model nhân vật về Entities, snapshot về History, khay và hành động xúc xắc về Combat/Actions. Di chuyển cùng metadata Unity. | GUID của script và tham chiếu scene, prefab. |
| 2 | Tách khâu dựng trận khỏi vòng lặp hiệp, đưa thực thi chiêu về Enemies, phần phản hồi hình ảnh về View. | Thứ tự coroutine, callback trúng đòn, chỉ số, Undo và kết thúc trận. |
| 3 | Gom tiến trình và điểm vào ải ở Run. Dùng cùng tên scene khi chuyển màn và khi công cụ Editor tìm scene. | Giữ cách chọn scene, cả các nhánh mở scene trực tiếp. |
| 4 | Gom thao tác trang bị của Forge và các hàm dựng giao diện của StageMap. | Click và kéo thả giữ thông báo riêng, cùng áp dụng luật trong DiceInventory. |
| 5 | Cập nhật sơ đồ và hướng dẫn học, biên dịch mã runtime và Editor, kiểm tra scene và metadata. | Trong Play Mode, kiểm tra Menu → Combat → Forge → StageMap → Combat, cả khi thắng và thua. |

Audio, Settings và các công cụ dựng scene đang có hành vi riêng. Giữ điểm gọi công khai, đường dẫn asset, các cấu hình Inspector và kết quả của từng lệnh dựng scene.

## Kết quả triển khai

| Khi cần đọc | Điểm vào sau refactor |
|---|---|
| Khởi tạo trận, đăng ký sự kiện và nút | [SimpleCombatManager.Setup.cs](../Assets/Scripts/Combat/Flow/SimpleCombatManager.Setup.cs) |
| Thứ tự một hiệp và thời điểm áp dụng chiêu | [SimpleCombatManager.cs](../Assets/Scripts/Combat/Flow/SimpleCombatManager.cs) → [EnemyIntentExecutor.cs](../Assets/Scripts/Combat/Enemies/EnemyIntentExecutor.cs) |
| Giao diện phản hồi sau khi dùng mặt | [SimpleCombatManager.ActionFeedback.cs](../Assets/Scripts/Combat/View/SimpleCombatManager.ActionFeedback.cs) |
| Hoạt ảnh nhân vật | [CharacterSpriteAnimator.cs](../Assets/Scripts/Combat/Effects/Character/CharacterSpriteAnimator.cs) giữ vòng đời component. Cùng thư mục có Attacks, Reactions, Ultimate và Overlays. |
| Vị trí nhân vật trên bản đồ, vào ải và ghi thắng ải | [GameManager.Progression.cs](../Assets/Scripts/Run/GameManager.Progression.cs) |
| Tạo nút, nhãn và các phần tử bản đồ | [StageMapController.Widgets.cs](../Assets/Scripts/StageMap/View/StageMapController.Widgets.cs) |
| Trang bị từ Forge | [ForgeController.cs](../Assets/Scripts/Forge/ForgeController.cs), tìm EquipPoolFace |
| Tên scene trong game và đường dẫn scene của Editor | [GameScenes.cs](../Assets/Scripts/Run/GameScenes.cs) |

Các cơ chế có thể thay đổi trải nghiệm, như cập nhật số sát thương dự báo sau Thanh tẩy hoặc bổ sung điều kiện vào ải, nằm ngoài đợt sắp xếp này. Các builder có kết quả dựng khác nhau tiếp tục có lệnh riêng.

## Kiểm tra sau refactor

- Biên dịch thành công assembly game và Editor với trình biên dịch của Unity 6000.6.0f1. Một số script Editor còn cảnh báo về API tìm đối tượng cũ.
- Đối chiếu GUID của toàn bộ 64 script gốc. Kiểm tra diff của bảy scene, prefab, dữ liệu ScriptableObject và danh sách scene trong build.
- Play Mode trên bản sao dự án đã đi qua Menu → bắt đầu lượt mới → Combat → kết thúc hiệp → thắng ải 1 → Forge → StageMap → Combat ải 2 → thua trận. Đã gọi cả hai thao tác trang bị tại Forge và đối chiếu HP khi vào ải 2. Kịch bản chủ động gây sát thương kết liễu để kiểm tra các nhánh kết quả.
- Kịch bản chạy headless nên phần nghe âm thanh, quan sát hoạt ảnh và cảm giác kéo thả bằng chuột vẫn cần đánh giá trực quan.
