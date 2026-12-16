# Dice & Destiny · Sơ đồ code và phân công 4 người

## Luồng chơi chính

```mermaid
flowchart LR
    M["Menu chính · NV1"] -->|StartNewRun| C["CombatScene · NV2"]
    D["Bộ xúc xắc · NV3"] -->|Mặt và hiệu ứng| C
    C --> K["Giao diện kết quả · NV4"]
    K -->|Thắng| B["StageMap · NV1"]
    K -->|Nhận nâng cấp| F["TheForge · NV3"]
    F --> B
    B -->|Vào ải| C
    B -->|Mở lò rèn| F
    K -->|Chơi lại| C
    K -->|Về menu| M
```

Bắt đầu lượt chơi mới đi thẳng vào CombatScene. GameManager khởi tạo máu, bộ xúc xắc và tiến trình. Trong trận, SimpleCombatManager điều phối lượt chơi. CombatController chỉ tự khởi tạo khi scene không có SimpleCombatManager.

## Ai phụ trách file nào?

NV1–NV4 là vị trí để điền tên thành viên. Các đường dẫn trong bảng tính từ Assets/Scripts. Mỗi thư mục liệt kê bao gồm toàn bộ script bên trong, trừ khi chỉ rõ tên file.

| Người | Phạm vi | File hoặc thư mục chính | Chạy thử để nghiệm thu |
|---|---|---|---|
| NV1 | Tiến trình, bản đồ, menu và âm thanh | Run/GameBootstrap.cs, Run/GameManager.cs, Audio/AudioManager.cs, Menus/, StageMap/ | Bắt đầu lượt mới, qua ải, mở bản đồ, vào ải tiếp theo. Kiểm tra pause và cài đặt âm lượng. |
| NV2 | Luật chiến đấu, lượt đánh và quái | Combat/Flow/SimpleCombatManager.cs, Combat/Flow/CombatController.cs, Combat/Entities/BattleEntity.cs, Combat/Actions/Dice/, Combat/History/CommandManager.cs, Combat/Enemies/EnemyData.cs | Chạy một trận thắng và một trận thua. Đối chiếu máu, giáp và hiệu ứng với kết quả hiển thị. |
| NV3 | Dữ liệu xúc xắc, bộ mặt, nâng cấp và lò rèn | Dice/Model/, Forge/, Dice/View/DiceCodexModalUI.cs, Forge/View/ForgeAnimator.cs | Mở khóa ô, trang bị và ghép mặt trong Forge. Vào trận kế tiếp để kiểm tra bộ xúc xắc đã nâng cấp. |
| NV4 | Thao tác trong trận, HUD và phản hồi hình ảnh | Combat/View/, Dice/View/DiceVisual.cs, Combat/Input/DraggableDice.cs, Combat/Input/DropTarget.cs, Combat/Effects/CameraShake.cs, Combat/Effects/Character/CharacterSpriteAnimator.cs, Debug/GameJuiceTest.cs | Kéo thả xúc xắc, dùng kỹ năng, kiểm tra HUD, hiệu ứng và nút trên màn hình kết quả. |

## Điểm bàn giao dễ đụng code

- **NV1 ↔ NV2.** NV2 báo thắng qua GameManager.OnEnemyDefeated(). NV1 phụ trách cách ghi nhận ải vừa qua, ải mở tiếp và lượt nâng cấp.
- **NV1 ↔ NV3.** GameManager giữ cả playerDiceBag và playerFacePool. NV3 phụ trách quy tắc nghiệp vụ của Forge. Khi cần sửa EquipFaceFromPoolToDie hoặc MergeFacesInPoolAndUpgradeDice trong DiceInventory.cs, NV3 thống nhất thay đổi với NV1.
- **NV2 ↔ NV3.** Với một mặt xúc xắc mới, NV3 định nghĩa dữ liệu và cấp nâng cấp. NV2 triển khai tác dụng lên người chơi hoặc quái trong trận.
- **NV2 ↔ NV4.** SimpleCombatManager có cả logic lượt chơi và xử lý UI. NV4 phụ trách các component hiển thị và thao tác. Nếu cần sửa trực tiếp SimpleCombatManager.cs hoặc cùng chỉnh CombatScene.unity, hai người thống nhất một người thực hiện thay đổi đó.

## Công cụ Unity Editor

Các đường dẫn dưới đây tính từ Assets/Editor. Người sửa công cụ dựng scene phối hợp với người phụ trách scene để kết quả dựng lại khớp với giao diện đang dùng.

| Người | Script phụ trách |
|---|---|
| NV1 | SceneBuilders/MasterRebuild, RebuildAllScenes, RebuildStageMapScene. Trong SceneSetup phụ trách Phase1Setup đến Phase4Setup, FixEventSystem và FixMissingScripts. Phụ trách thêm Assets/Welcome/Welcome2DScript.cs của màn hình giới thiệu dự án. |
| NV2 | SceneSetup/FixCombatScene, FixCombatSceneFull và WireCombatLogic. |
| NV3 | SceneBuilders/RebuildForgeScene. |
| NV4 | AssetTools/FixSpriteImports, VietnameseFontHelper. Trong SceneSetup phụ trách ApplyFigmaDesign và FixCombatUI. |
