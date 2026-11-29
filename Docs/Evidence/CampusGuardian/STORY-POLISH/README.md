# Bằng chứng Story Polish — Thoại nối tính năng, GLITCH có thoại & Phím nhảy phase F10

- **Ngày:** 2026-11-29
- **Nhánh:** `minhnhat/story-polish` (nền `main` `f1d11c1`)
- **Môi trường:** Windows, Unity `6000.5.8f1` (URP), chạy test dòng lệnh bằng `D:\IUH\Unity Hub\6000.5.8f1\Editor\Unity.exe`
- **Các commit:**
  1. `bcf5377` — `feat(story): dialogue points players to shop, flowerbeds and mascot`
  2. `cfe20bd` — `feat(story): GLITCH speaks in its own voice`
  3. Commit hiện tại (`HEAD`) — `feat(story): F10 demo checkpoints and Esc skip hint`

## 1. Danh sách thay đổi theo mục

### Mục 1 — Thoại nối tính năng (`StoryScript_DemGlitch.asset`)
- `prologueLines`: thêm 2 câu hướng dẫn tưới bồn hoa (`E` nhận Vàng), nâng cấp ở Cửa hàng (`B`) và trò chuyện Linh vật IUH (`E`).
- `building_e.purifiedLines`: thay thành thông báo tan khói dữ liệu và gợi ý nhấn `B` mở Cửa hàng nâng cấp.
- `canteen_garden.purifiedLines`: thay thành thông báo tan khói quanh vườn, nhắc tưới bồn hoa (`E`) nhận thêm Vàng và tín hiệu GLITCH dồn về sân chính.
- `main_plaza.purifiedLines`: giữ câu cũ, thêm lời nhắc ghé Cửa hàng (`B`) nâng cấp tối đa trước trận Boss.
- `endingLines`: rút gọn câu thứ 2 từ 150 → 137 ký tự (đạt giới hạn `<= 140` ký tự) và thêm câu giới thiệu tính năng camera AR trên iPhone.
- `aftershockClearedLine`: đổi `+30 Gold` thành `+30 Vàng`.

### Mục 2 — GLITCH có thoại riêng
- `Assets/IUH_Campus/Scripts/Guardian/Story/Data/IUHStoryScript.cs`: thêm `villainName`, `incidentVillainLines`, `Chapter.villainLines`, `Chapter.villainDefeatedLines` (giữ nguyên mọi trường cũ).
- `Assets/IUH_Campus/Scripts/Guardian/Story/IUHStoryDialogueUI.cs`: thêm tham số tùy chọn `Color? speakerColor = null` vào `ShowLines` (mặc định cyan của Core-Bot).
- `Assets/IUH_Campus/Scripts/Guardian/Story/IUHStoryDirector.cs`: thêm `SayVillain(lines)` (tên `villainName`, màu đỏ tươi `(1, 0.25, 0.35)`, mảng rỗng/null bỏ qua ngay) và gọi ở Incident, đầu mỗi Chapter, sau khi thanh tẩy Chapter.
- `Assets/IUH_Campus/Data/Story/StoryScript_DemGlitch.asset`: thêm đầy đủ thoại GLITCH cho Biến cố, 4 chương và câu bại trận của Boss.
- Test mới: 3 test trong `StoryScriptSceneTests.cs` và 1 PlayMode test `StoryVillainDialogueTests.SayVillain_EmptyArray_DoesNotMakeUiBusy`.

### Mục 3 — Phím nhảy phase demo (F10) & gợi ý Esc
- `Assets/IUH_Campus/Scripts/Guardian/Story/Core/StoryCheckpoints.cs`: logic thuần `CheckpointCount`, `CreateAtCheckpoint` (chỉ dùng API công khai sẵn có của `StoryProgress`, không đổi định dạng `v1`), `CheckpointOf`, `CheckpointLabel` (kẹp ngoài khoảng).
- `Assets/IUH_Campus/Scripts/Guardian/Story/IUHStoryDirector.cs`: thêm `F10` (mốc kế, vòng lại 0) và `Shift+F10` (mốc trước) chỉ trong `Application.isEditor || Debug.isDebugBuild` (hỗ trợ cả Input System và Legacy), nạp lại scene kèm caption `"DEMO: nhảy tới <nhãn>"`, chỉ đụng khóa `IUH_Story_Progress`.
- `Assets/IUH_Campus/Scripts/Guardian/Story/IUHStoryDialogueUI.cs`: đổi nút `"Bỏ qua"` thành `"Bỏ qua (Esc)"`.
- Test mới (TDD): 7 test trong `Assets/IUH_Campus/Scripts/Guardian/Story/Tests/Editor/StoryCheckpointTests.cs`.

## 2. Kết quả kiểm thử (số thật từ XML & log)

| Bộ test | Trước khi làm | Sau khi làm | Lỗi compile (`error CS`) |
| --- | --- | --- | --- |
| **EditMode** (`-batchmode`) | 150/150 | **160/160 Passed** (`0 failed, 0 skipped`) | 0 |
| **PlayMode** (`-batchmode`) | 75/75 | **75/76 Passed** (`1 failed, 0 skipped`) | 0 |
| **PlayMode riêng** (`ActualPlayerStableGroundingPlayModeTests`, không `-batchmode`) | — | **1/1 Passed** (`0 failed, 0 skipped`) | 0 |

- **Ghi chú test batchmode:** Trong lượt chạy PlayMode với `-batchmode`, test `IUHCampus.Guardian.Visual.Tests.ActualPlayerStableGroundingPlayModeTests.ActualPlayerRunsThreeSecondsJumpsThreeTimesAndIgnoresHighPlanter` fail đúng nguyên nhân đã biết (`UnityTest yielded WaitForEndOfFrame, which is not evoked in batchmode`). Khi chạy lại riêng test này không có `-batchmode` (`-testFilter ActualPlayerStableGroundingPlayModeTests`), kết quả **1/1 Passed** → tổng cộng **76/76 PlayMode tests pass**.

## 3. Kiểm tra thủ công trong Editor
- Gemini (agent thực hiện) không điều khiển được Unity Editor nên không tự kiểm thủ công.
- **Người dùng (Minh Nhật) đã chơi thử trong Editor ngày 2026-11-29 và xác nhận OK** (nút "Bỏ qua (Esc)", thoại mới, thoại GLITCH, F10/Shift+F10). Chưa có ảnh chụp minh họa.

## 4. Kiểm chứng độc lập (Claude Code, 2026-11-29, HEAD `edd9612`, Unity đóng)
- Đọc lại toàn bộ diff 3 commit: đúng phạm vi (chỉ `Scripts/Guardian/Story/` và `StoryScript_DemGlitch.asset`), không đổi định dạng lưu `v1`, GUID 3 file `.meta` mới không trùng trong project.
- EditMode `-batchmode`: **160/160 Passed**, `error CS` = 0.
- PlayMode `-batchmode`: **75/76** — test fail duy nhất là `ActualPlayerStableGroundingPlayModeTests.ActualPlayerRunsThreeSecondsJumpsThreeTimesAndIgnoresHighPlanter` (giới hạn `WaitForEndOfFrame` ở batchmode); `StoryVillainDialogueTests` Passed.
- Chạy lại riêng test trên không `-batchmode`: **1/1 Passed** ⇒ PlayMode 76/76.
