# Prompt — Story Polish: thoại nối tính năng, GLITCH có thoại, phím nhảy phase khi demo

Bạn là agent lập trình làm việc trực tiếp trong repo Unity **IUH Campus Guardian** (thư mục gốc `D:\IUH\CongNgheMoi\CK\IUH_Campus`). Trả lời và ghi tài liệu bằng **tiếng Việt**.

## 0. Đọc trước khi làm (bắt buộc)
- `AGENTS.md`, `.agents/rules/coding-standards.md`, `.agents/rules/unity-standards.md`. Luật dự án luôn ưu tiên hơn mọi thói quen của bạn.
- Code cốt truyện: `Assets/IUH_Campus/Scripts/Guardian/Story/` — đặc biệt `IUHStoryDirector.cs`, `IUHStoryDialogueUI.cs`, `IUHStoryIntroCamera.cs`, `Core/StoryProgress.cs`, `Data/IUHStoryScript.cs`.
- Dữ liệu cốt truyện: `Assets/IUH_Campus/Data/Story/StoryScript_DemGlitch.asset`.
- Test hiện có: `Assets/IUH_Campus/Scripts/Guardian/Story/Tests/Editor/` (`StoryProgressTests.cs`, `StoryScriptSceneTests.cs`) và `Tests/PlayMode/`.

## 1. Bối cảnh
Cốt truyện "Đêm Glitch": Prologue (intro camera + 3 check-in) → Incident (trời chuyển đêm) → 4 chương match-3 (Nhà E → Canteen & Vườn → Sân chính → Boss `MONSTER_04_DEMON_BOSS`) → Ending (trời sáng, pháo hoa) → Completed (Dư chấn lặp lại). Tiến trình lưu trong `PlayerPrefs` khóa `IUH_Story_Progress`, định dạng `v1|Phase|ChapterIndex|CheckInsDone|defeatedIds`. F9 (chỉ Editor/Development build) xóa tiến trình và nạp lại scene.

Vấn đề cần sửa:
1. Thoại không nhắc tới các tính năng phụ đã làm (Cửa hàng nâng cấp, tưới bồn hoa, Linh vật, AR). Một số câu hứa hiệu ứng không có trên scene ("Đèn đã sáng lại", "Hoa nở lại rồi!") — thực tế khi thanh tẩy chỉ tắt khói tím, trời vẫn đêm tới Ending.
2. Chỉ có Core-Bot nói (`Say()` gắn cứng `"Core-Bot"`). Phản diện GLITCH không có câu nào.
3. Demo cho giảng viên mất thời gian: không có cách nhảy thẳng tới một phase. Intro đã có nút "Bỏ qua" và phím Esc nhưng không có gợi ý Esc.

Thông tin điều khiển thật trong game (dùng đúng khi viết thoại):
- Cửa hàng nâng cấp: phím **B** (hoặc I). Thắng mỗi trận match-3 lần đầu được thưởng Vàng.
- Tưới bồn hoa: đến gần bồn hoa, nhấn **E**, +10 Vàng, chờ 90 s mới tưới lại.
- Linh vật IUH: đến gần, nhấn **E** để trò chuyện.
- Tiền tệ hiển thị cho người chơi là **"Vàng"** (không viết "Gold" trong thoại).
- Thoại tự chuyển sau tối đa(4 s, 0,06 s × số ký tự); Space/Enter để qua câu.
- Phím đang bị dùng: F1–F6, F8, F9, B, I, E, X, Tab, 0–6, Esc. **F10 còn trống** — dùng cho mục 3.

## 2. Phạm vi — chỉ làm 3 mục sau

### Mục 1 — Thoại nối tính năng (chỉ sửa `.asset`, không sửa code)
Sửa `StoryScript_DemGlitch.asset`. File YAML đang lưu chuỗi dạng escape `\uXXXX`; bạn được phép ghi chuỗi UTF-8 trực tiếp trong dấu nháy kép `"..."` (Unity đọc được). Nhớ escape `"` và `\` trong chuỗi. Giữ nguyên mọi trường khác, GUID, tên object.

Nội dung (giữ nguyên câu cũ trừ khi ghi "thay"):
- `prologueLines` — **thêm** 2 câu vào cuối:
  - "Trong lúc đi, cậu có thể tưới các bồn hoa quanh sân: đến gần bồn hoa và nhấn E để nhận Vàng."
  - "Vàng dùng để nâng cấp trang bị ở Cửa hàng (nhấn B). Linh vật IUH cũng đang ở quanh sân trường — đến gần nhấn E để trò chuyện."
- Chương `building_e`, `purifiedLines` — **thay** bằng:
  - "Nhà E sạch rồi! Khói dữ liệu đã tan. GLITCH đang chuyển sang Canteen."
  - "Mỗi trận thắng đều cho Vàng. Nhấn B mở Cửa hàng để nâng cấp trước khi đi tiếp."
- Chương `canteen_garden`, `purifiedLines` — **thay** bằng:
  - "Khói quanh vườn đã tan! Hoa vẫn cần được chăm — tưới các bồn hoa (E) để nhận thêm Vàng."
  - "Tín hiệu GLITCH dồn về sân chính."
- Chương `main_plaza`, `purifiedLines` — giữ câu cũ, **thêm**:
  - "Trận cuối sẽ rất khó. Ghé Cửa hàng (B) nâng cấp hết mức có thể rồi hãy vào."
- `endingLines` — giữ 2 câu cũ, **thêm** vào cuối:
  - "Trên bản iPhone, cậu còn có thể dùng camera AR để quét đồ vật quanh trường và tìm mảnh vụn GLITCH."
- `aftershockClearedLine` — **thay** "+30 Gold" bằng "+30 Vàng" (giữ phần còn lại).

Mỗi câu ≤ 140 ký tự để vừa hộp thoại. Không đổi `checkInObjectName`, `encounterObjectNames`, `id`.

### Mục 2 — GLITCH có thoại riêng
Code:
- `IUHStoryScript.cs`:
  - Thêm trường cấp gốc `public string villainName = "GLITCH";` và `public string[] incidentVillainLines;`.
  - Trong class `Chapter` thêm `public string[] villainLines;` (GLITCH nói sau `introLines`) và `public string[] villainDefeatedLines;` (GLITCH nói khi chương xong, trước `purifiedLines`).
  - Không đổi tên/thứ tự trường cũ (asset cũ phải đọc được).
- `IUHStoryDialogueUI.ShowLines`: thêm tham số tùy chọn màu tên người nói (mặc định giữ màu cyan hiện tại `new Color(25f/255, 242f/255, 1)`), ví dụ `ShowLines(string speaker, IReadOnlyList<string> text, Action onFinished, Color? speakerColor = null)`. Không phá các lời gọi cũ.
- `IUHStoryDirector`:
  - `Say(lines)` giữ nguyên hành vi (Core-Bot, cyan). Thêm `SayVillain(lines)` dùng `m_StoryScript.villainName` và màu đỏ tươi `new Color(1f, .25f, .35f)`. Mảng rỗng/null → bỏ qua ngay, không hiện hộp thoại.
  - Incident: sau `Say(incidentLines)` gọi `SayVillain(incidentVillainLines)`, rồi mới `FinishIncident()`.
  - `Chapter()`: sau `Say(chapter.introLines)` gọi `SayVillain(chapter.villainLines)`; sau vòng lặp, sau `zone.Purify()` gọi `SayVillain(chapter.villainDefeatedLines)` rồi `Say(chapter.purifiedLines)`.
  - Không đổi gì khác trong luồng (WorldLock, Aftershocks, Save).

Dữ liệu (thêm vào `.asset`):
- `villainName: GLITCH`
- `incidentVillainLines`:
  - "Cứ thử đi, Guardian. Mỗi thiết bị trong trường này giờ đều nghe lệnh ta."
- `building_e.villainLines`: "Một mình ngươi mà đòi lấy lại cả IUH Core sao? Buồn cười thật."
- `canteen_garden.villainLines`: "Nhà E chỉ là khởi động. Canteen và khu vườn giờ đã là của ta."
- `main_plaza.villainLines`: "Sân chính là trái tim của Ngày hội. Ta sẽ không để ngươi lấy lại nó đâu!"
- `boss.villainLines`:
  - "Cuối cùng cũng đến đây, Guardian. Ta là Đại Ma Vương Hắc Ám — hình dạng cuối cùng của GLITCH."
  - "Đánh bại ta đi... nếu bộ nâng cấp của ngươi đủ mạnh!"
- `boss.villainDefeatedLines`: "Không... thể nào... dữ liệu của ta... đang bị xóa..."
- Các chương khác không có `villainDefeatedLines` (để mảng rỗng `[]`).

### Mục 3 — Phím nhảy phase khi demo + gợi ý Esc
Logic thuần (test được trong EditMode), đặt trong `Core/StoryProgress.cs` hoặc file mới `Core/StoryCheckpoints.cs` cùng assembly `IUHCampus.Guardian.Story.Core`:
- Danh sách mốc theo thứ tự, với script hiện tại (4 chương) là 8 mốc:
  `0 Mở đầu (Prologue mới)`, `1 Biến cố (Incident)`, `2..(1+số chương)` = `Chương i` (các chương trước đã hạ hết quái), `Kết thúc (Ending)`, `Tự do (Completed)`.
- `static StoryProgress CreateAtCheckpoint(int checkpoint, int checkInCount, IReadOnlyList<StoryChapterDef> chapters)` — **chỉ dựng bằng API công khai sẵn có** (`CompleteCheckIn`, `FinishIncident`, `MarkEncounterDefeated`, `FinishEnding`), không sửa định dạng `Serialize()` (`v1`, giữ tương thích file lưu cũ).
- `static int CheckpointOf(StoryProgress p, int chapterCount)` — mốc hiện tại của một tiến trình (mốc Chương i nếu đang ở chương i, kể cả đã hạ một phần quái).
- `static int CheckpointCount(int chapterCount)` và `static string CheckpointLabel(int checkpoint, ...)` trả nhãn tiếng Việt ("Mở đầu", "Biến cố", rồi `title` của chương nếu truyền vào (ví dụ "Chương 1 — Nhà E", "Chương cuối — GLITCH"), không có thì "Chương i", rồi "Kết thúc", "Tự do").
- Checkpoint ngoài khoảng → kẹp về `[0, Count-1]`.

`IUHStoryDirector.Update` (cùng điều kiện F9: chỉ `Application.isEditor || Debug.isDebugBuild`, hỗ trợ cả Input System và Legacy như code F9 hiện có):
- **F10** → mốc kế tiếp (vòng lại 0 sau mốc cuối); **Shift+F10** → mốc trước.
- Thao tác: tính mốc mới từ `CheckpointOf(progress)`, `CreateAtCheckpoint`, ghi `PlayerPrefs` khóa `IUH_Story_Progress`, `Time.timeScale = 1`, nạp lại scene (giống `ResetStory`). Lưu nhãn mốc vào một biến `static string` để sau khi nạp lại, `Start()` gọi `ui.ShowCaption("DEMO: nhảy tới " + nhãn, 3)` rồi xóa biến.
- Không xóa tiến trình vườn, check-in, kho đồ (chỉ đụng khóa `IUH_Story_Progress`).
- Bản build Release (không Development) không phản hồi F10.

Gợi ý Esc: trong `IUHStoryDialogueUI.CreateSkipButton` đổi nhãn "Bỏ qua" thành "Bỏ qua (Esc)".

## 3. Không được làm
- Không sửa scene `.unity`, prefab, material, asset ngoài `StoryScript_DemGlitch.asset` (mục này không cần sửa scene).
- Không sửa code ngoài thư mục `Scripts/Guardian/Story/` (kể cả `IUHCheckInSpot`, Shop, Garden, Match3).
- Không đổi định dạng lưu, không đổi tên khóa `PlayerPrefs`.
- Không chạy builder/automation cũ (`IUH_LEGACY_TOOLS`), không tải asset ngoài, không sửa Starter Assets.
- Không push, không tạo PR, không commit vào `main`, không `git add -A`/`git add .`.
- Không stage `*.csproj`, `*.slnx`, `Logs/`, `ProjectSettings/`, `Packages/` hay file Unity tự ghi khác.

## 4. Git
- Unity phải **đóng** trước khi tạo nhánh. Từ `main` mới nhất: `git fetch origin` → `git switch main` → `git merge --ff-only origin/main` → `git switch -c minhnhat/story-polish`.
- 3 commit riêng, stage chọn lọc từng file (kèm `.meta` nếu tạo file mới):
  1. `feat(story): dialogue points players to shop, flowerbeds and mascot` (mục 1)
  2. `feat(story): GLITCH speaks in its own voice` (mục 2)
  3. `feat(story): F10 demo checkpoints and Esc skip hint` (mục 3)
- Kết thúc mỗi commit bằng dòng `Co-Authored-By` theo quy ước của công cụ bạn (nếu có).

## 5. Test bắt buộc (TDD cho phần logic)
EditMode — thêm test **trước** khi viết code mục 3, trong `Tests/Editor/`:
- `StoryCheckpointTests`:
  - Với 3 check-in và 4 chương: mỗi mốc 0..7 cho đúng `Phase`, `ChapterIndex`, `CheckInsDone`; mốc Chương i có đúng các quái của chương 0..i-1 trong `DefeatedIds`.
  - `CheckpointOf(CreateAtCheckpoint(k)) == k` với mọi k.
  - `StoryProgress.Deserialize(CreateAtCheckpoint(k).Serialize(), ...)` cho lại cùng `Phase`/`ChapterIndex` (không bị reset về mới) với mọi k.
  - Checkpoint âm / quá lớn được kẹp.
  - `CheckpointOf` của tiến trình đang ở giữa chương (đã hạ 1/2 quái) trả mốc của chương đó.
- `StoryScriptSceneTests` — thêm:
  - `villainName` không rỗng; chương `boss` có `villainLines` ≥ 1 và `villainDefeatedLines` ≥ 1; `incidentVillainLines` ≥ 1.
  - Mọi câu thoại trong asset (prologue, check-in, incident, villain, chương, ending, aftershock) dài ≤ 140 ký tự và không chứa chữ "Gold".
  - `prologueLines` có ít nhất 1 câu chứa "Cửa hàng" và 1 câu chứa "bồn hoa".

PlayMode (nếu khả thi, trong `Tests/PlayMode/`): `SayVillain` với mảng rỗng không làm `ui.IsBusy` thành true.

Chạy (Unity **đóng**), đường dẫn Unity: `D:\IUH\Unity Hub\6000.5.8f1\Editor\Unity.exe`:
```
Unity.exe -batchmode -projectPath "D:/IUH/CongNgheMoi/CK/IUH_Campus" -runTests -testPlatform EditMode -testResults <out>/editmode.xml -logFile <out>/editmode.log
Unity.exe -batchmode -projectPath "D:/IUH/CongNgheMoi/CK/IUH_Campus" -runTests -testPlatform PlayMode -testResults <out>/playmode.xml -logFile <out>/playmode.log
```
Mốc trước khi làm: EditMode 150/150, PlayMode 75/75. Lưu ý đã biết: trong `-batchmode`, test `ActualPlayerStableGroundingPlayModeTests.ActualPlayerRunsThreeSecondsJumpsThreeTimesAndIgnoresHighPlanter` fail vì `WaitForEndOfFrame` không chạy ở batchmode — chạy lại riêng test đó **không** có `-batchmode` (thêm `-testFilter <tên class>`) để xác nhận pass. Không được ghi Pass cho test chưa chạy.

Yêu cầu sau cùng: 0 lỗi compile (`grep "error CS"` trong log = 0), toàn bộ test cũ + mới pass.

## 6. Kiểm tra thủ công trong Editor (có ảnh chụp)
Mở scene `Assets/IUH_Campus/Scenes/IUH_SharedCampus_Concept.unity`, Play:
1. F9 → intro hiện nút "Bỏ qua (Esc)"; Esc bỏ qua được. Ảnh `skip-hint.png`.
2. Nghe hết prologue: có 2 câu mới về bồn hoa/Cửa hàng/Linh vật. Ảnh `prologue-shop-line.png`.
3. F10 lần lượt qua đủ 8 mốc; mỗi lần nạp lại có caption "DEMO: nhảy tới …" đúng nhãn; ở mốc Biến cố nghe được thoại GLITCH tên đỏ. Ảnh `f10-incident-glitch.png`.
4. F10 tới "Chương cuối — GLITCH" (boss): thoại GLITCH khiêu khích hiện sau Core-Bot. Ảnh `boss-taunt.png`.
5. Shift+F10 lùi 1 mốc hoạt động.
6. Sau khi thử: Console 0 error, scene `isDirty=false` (không lưu scene). Nhấn F9 để đưa tiến trình về đầu.
Nếu bạn không có cách điều khiển Unity Editor, ghi rõ "chưa kiểm thủ công" trong README, không bịa kết quả.

## 7. Bằng chứng
Tạo `Docs/Evidence/CampusGuardian/STORY-POLISH/README.md` (ngày, nhánh, hash 3 commit, môi trường Windows + Unity 6000.5.8f1), gồm: danh sách thay đổi theo mục, số test EditMode/PlayMode trước–sau (số thật từ xml), ghi chú test batchmode, kết quả kiểm thủ công + ảnh (PNG, mỗi ảnh < 1 MB). README và ảnh commit chung trong commit 3.

## 8. Khi gặp lỗi
- Lỗi do code bạn viết: tự sửa tối đa 3 vòng, sau đó dừng và báo.
- Lỗi ngoài phạm vi hoặc cần quyết định (ví dụ phải sửa scene, sửa file ngoài `Story/`, test cũ fail không liên quan): **dừng và hỏi**, không tự xử lý.

## 9. Báo cáo cuối
Trả lời ngắn bằng tiếng Việt: 3 hash commit, file đã sửa, số test pass/fail thật, những gì chưa kiểm được, rủi ro còn lại. Không push.
